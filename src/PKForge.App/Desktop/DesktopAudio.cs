using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using PKForge.App.Services;
using PKForge.Domain;

namespace PKForge.App;

/// <summary>
/// Sound on Linux: one SDL2 output, mixed here from the voices that are sounding, and the system's
/// ffmpeg to read PKForge's files. Without either, everything plays silent.
/// </summary>
internal static partial class DesktopAudio
{
    public const int Rate = 44100;
    private const int ChunkFrames = 512, FrameBytes = 4;
    // About 35 ms ahead: a menu sound answers its press, and a busy moment does not break the music.
    private const uint Ahead = 3 * ChunkFrames * FrameBytes;

    private static readonly object Gate = new();
    private static readonly List<Voice> Voices = [];
    private static readonly AutoResetEvent Wake = new(false);
    private static uint _device;
    private static bool _failed;

    /// <summary>Something that sounds. Silent until <see cref="Start"/>; gone once ended or disposed.</summary>
    public sealed class Voice(IPcmSource source) : IDisposable
    {
        internal IPcmSource Source { get; } = source;
        internal volatile bool Paused = true, Gone;
        public float Volume { get; set; } = 1;
        /// <summary>It ran to its end. Raised on the mixer's thread.</summary>
        public event Action? Ended;
        internal void End() => Ended?.Invoke();

        /// <summary>False when there is no sound output.</summary>
        public bool Start()
        {
            if (Gone || !Open()) return false;
            lock (Gate)
            {
                Paused = false;
                if (!Voices.Contains(this)) Voices.Add(this);
            }
            Wake.Set();
            return true;
        }

        public void Pause() => Paused = true;

        public void Dispose()
        {
            lock (Gate)
            {
                Gone = true;
                Voices.Remove(this);
            }
        }
    }

    /// <summary>Decoded sound, read from its start; a rate above 1 is higher and shorter.</summary>
    public sealed class Samples(short[] stereo, float rate = 1) : IPcmSource
    {
        private double _at;

        public int Read(Span<short> into)
        {
            int frames = 0, length = stereo.Length / 2;
            for (; frames < into.Length / 2 && (int)_at < length; frames++, _at += rate)
            {
                into[frames * 2] = stereo[(int)_at * 2];
                into[frames * 2 + 1] = stereo[(int)_at * 2 + 1];
            }
            return frames;
        }

        public void Dispose() { }
    }

    /// <summary>A sound file as 16-bit stereo at <see cref="Rate"/>; null when it cannot be read.</summary>
    public static short[]? Decode(string path)
    {
        try
        {
            var start = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false };
            foreach (var argument in new[] { "-v", "error", "-nostdin", "-i", path, "-f", "s16le", "-ac", "2", "-ar", Rate.ToString(System.Globalization.CultureInfo.InvariantCulture), "-" })
                start.ArgumentList.Add(argument);
            // Steam starts games with its own libraries and overlay in the way of the system's programs.
            start.Environment.Remove("LD_LIBRARY_PATH");
            start.Environment.Remove("LD_PRELOAD");
            using var ffmpeg = Process.Start(start) ?? throw new IOException("ffmpeg did not start.");
            using var buffer = new MemoryStream();
            ffmpeg.StandardOutput.BaseStream.CopyTo(buffer);
            ffmpeg.WaitForExit();
            if (ffmpeg.ExitCode != 0 || buffer.Length < FrameBytes) throw new IOException($"ffmpeg could not read it ({ffmpeg.ExitCode}).");
            return MemoryMarshal.Cast<byte, short>(buffer.GetBuffer().AsSpan(0, (int)buffer.Length / FrameBytes * FrameBytes)).ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            AppLog.Warn("sound", $"{Path.GetFileName(path)} could not be read: {error.Message}");
            return null;
        }
    }

    private static bool Open()
    {
        lock (Gate)
        {
            if (_device != 0) return true;
            if (_failed) return false;
            try
            {
                // The gamepad's class says where the bundled SDL2 is.
                RuntimeHelpers.RunClassConstructor(typeof(DesktopGamepad).TypeHandle);
                var want = new AudioSpec { Freq = Rate, Format = 0x8010, Channels = 2, Samples = ChunkFrames };
                if (SDL_InitSubSystem(0x10) == 0) _device = SDL_OpenAudioDevice(IntPtr.Zero, 0, ref want, IntPtr.Zero, 0);
                if (_device == 0) throw new InvalidOperationException(Marshal.PtrToStringUTF8(SDL_GetError()));
                SDL_PauseAudioDevice(_device, 0);
                new Thread(Mix) { IsBackground = true, Name = "PKForge sound" }.Start();
                AppLog.Info("sound", "Sound output is open (SDL2)");
                return true;
            }
            catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
            {
                _failed = true;
                AppLog.Warn("sound", $"No sound output: {error.Message}");
                return false;
            }
        }
    }

    private static void Mix()
    {
        var part = new short[ChunkFrames * 2];
        var sum = new int[ChunkFrames * 2];
        var mixed = new short[ChunkFrames * 2];
        while (true)
        {
            Voice[] playing;
            lock (Gate) playing = [.. Voices.Where(v => !v.Paused)];
            if (playing.Length == 0) { Wake.WaitOne(100); continue; }
            if (SDL_GetQueuedAudioSize(_device) >= Ahead) { Thread.Sleep(3); continue; }
            Array.Clear(sum);
            foreach (var voice in playing)
            {
                var frames = 0;
                try { frames = voice.Source.Read(part); }
                catch (Exception error) when (error is IOException or InvalidOperationException) { AppLog.Warn("sound", $"A sound stopped: {error.Message}"); }
                var volume = voice.Volume;
                for (var s = 0; s < frames * 2; s++) sum[s] += (int)(part[s] * volume);
                if (frames == ChunkFrames || voice.Gone) continue;
                voice.Dispose();
                voice.End();
            }
            for (var s = 0; s < mixed.Length; s++) mixed[s] = (short)Math.Clamp(sum[s], short.MinValue, short.MaxValue);
            SDL_QueueAudio(_device, mixed, mixed.Length * sizeof(short));
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioSpec
    {
        public int Freq;
        public ushort Format;
        public byte Channels, Silence;
        public ushort Samples, Padding;
        public uint Size;
        public IntPtr Callback, UserData;
    }

    private const string Sdl = "SDL2-2.0";

    [LibraryImport(Sdl)]
    private static partial int SDL_InitSubSystem(uint flags);

    [LibraryImport(Sdl)]
    private static partial uint SDL_OpenAudioDevice(IntPtr device, int capture, ref AudioSpec desired, IntPtr obtained, int allowedChanges);

    [LibraryImport(Sdl)]
    private static partial void SDL_PauseAudioDevice(uint device, int pause);

    [LibraryImport(Sdl)]
    private static partial int SDL_QueueAudio(uint device, [In] short[] data, int bytes);

    [LibraryImport(Sdl)]
    private static partial uint SDL_GetQueuedAudioSize(uint device);

    [LibraryImport(Sdl)]
    private static partial IntPtr SDL_GetError();
}
