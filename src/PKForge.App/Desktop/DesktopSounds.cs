using PKForge.Domain;

namespace PKForge.App.Services;

// Desktop versions of Services/MenuSounds.cs and Services/GameSound.cs, playing through DesktopAudio.

/// <summary>The short sounds of the menus.</summary>
public enum MenuSound { Cursor, Open, Close, Cancel, Error, Warning, OpenGame, Talk }

/// <summary>A window that does not open or close with the usual sound: null for silence.</summary>
public interface IPadSounds
{
    MenuSound? Opens { get; }
    MenuSound? Closes { get; }
}

public static class MenuSounds
{
    private const string Key = "menu_sounds";
    private const float Gain = 0.8f;
    private const int CloseAfterMs = 150, ReturnMs = 150, TogetherMs = 60, ErrorEveryMs = 200, AtOnce = 5;

    private static readonly (MenuSound Sound, string File)[] Files =
    [
        (MenuSound.Cursor, "menu-cursor.flac"), (MenuSound.Open, "menu-open.flac"), (MenuSound.Close, "menu-close.flac"),
        (MenuSound.Cancel, "menu-cancel.flac"), (MenuSound.Error, "menu-error.flac"), (MenuSound.Warning, "menu-warning.flac"),
        (MenuSound.OpenGame, "open-game.flac"), (MenuSound.Talk, "talk.flac"),
    ];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<MenuSound, short[]> Ready = new();
    private static readonly Queue<DesktopAudio.Voice> Sounding = new();
    private static int _loadStarted, _closing;
    private static long _wentBack, _refused;
    private static bool _back;
    private static volatile bool _away;

    public static bool IsOn
    {
        get => Preferences.Default.Get(Key, true);
        set
        {
            Preferences.Default.Set(Key, value);
            if (value) Load();
        }
    }

    public static void Load()
    {
        if (!IsOn || Interlocked.Exchange(ref _loadStarted, 1) != 0) return;
        _ = Task.Run(() =>
        {
            foreach (var (sound, file) in Files)
                try
                {
                    if (DesktopAudio.Decode(AppPackage.PathOf("sounds/" + file)) is { } samples) Ready[sound] = samples;
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    AppLog.Warn("sound", $"{file} could not be read: {error.Message}");
                }
            AppLog.Info("sound", $"{Ready.Count} menu sounds ready");
        });
    }

    public static void PauseForBackground()
    {
        _away = true;
        Interlocked.Increment(ref _closing);
        lock (Sounding)
            while (Sounding.TryDequeue(out var voice)) voice.Dispose();
    }

    public static void ResumeFromBackground() => _away = false;

    public static void Play(MenuSound sound)
    {
        var now = Environment.TickCount64;
        if (sound == MenuSound.Error)
        {
            if (now - _refused < ErrorEveryMs) return;
            _refused = now;
        }
        if (sound == MenuSound.Open && now - _wentBack < ReturnMs) return;
        if (sound == MenuSound.Cancel) _wentBack = now;
        if (sound != MenuSound.Cursor) Interlocked.Increment(ref _closing);
        Start(sound);
    }

    public static void Opened(object window)
    {
        if ((window is IPadSounds own ? own.Opens : MenuSound.Open) is { } sound) Play(sound);
    }

    public static void Pressed(PadButton? button) => _back = button == PadButton.B;

    public static void Closed(object window)
    {
        if ((window is IPadSounds own ? own.Closes : MenuSound.Close) is not { } sound || !IsOn) return;
        if (sound != MenuSound.Close) { Play(sound); return; }
        if (_back)
        {
            var now = Environment.TickCount64;
            if (now - _wentBack < TogetherMs) return;
            _wentBack = now;
            Play(sound);
            return;
        }
        var turn = Interlocked.Increment(ref _closing);
        _ = Task.Delay(CloseAfterMs).ContinueWith(_ =>
        {
            if (Volatile.Read(ref _closing) == turn) Start(sound);
        }, TaskScheduler.Default);
    }

    public static void Say(Talk line, int shown)
    {
        if (line.At(shown, Environment.TickCount64) is { } beat) Start(MenuSound.Talk, beat.Rate, beat.Volume);
    }

    public static TalkVoice VoiceOf(int species, string? emotion = null) =>
        TalkVoice.Of(species, Engine.SpeciesSize.Of(species)?.Metres, emotion);

    private static void Start(MenuSound sound, float rate = 1, float volume = 1)
    {
        if (_away || !IsOn || !Ready.TryGetValue(sound, out var samples)) return;
        var voice = new DesktopAudio.Voice(new DesktopAudio.Samples(samples, rate)) { Volume = Gain * volume };
        lock (Sounding)
        {
            Sounding.Enqueue(voice);
            while (Sounding.Count > AtOnce) Sounding.Dequeue().Dispose();
        }
        voice.Start();
    }
}

/// <summary>A sound of Pokémon Crystal the app plays once; the music steps back while it plays.</summary>
public sealed class GameSound
{
    public static GameSound Achievement { get; } = new("achievement_sound", "gym-badge.m4a", TimeSpan.FromSeconds(5));
    public static GameSound Evolution { get; } = new("evolution_sound", "evolution.m4a", TimeSpan.FromSeconds(7));

    private const float Gain = 0.64f;
    private static readonly object Gate = new();
    private static (GameSound Sound, DesktopAudio.Voice Voice, TaskCompletionSource Ended)? _playing;
    private static bool _away;

    private readonly string _key, _file;
    private readonly TimeSpan _longest;

    private GameSound(string key, string file, TimeSpan longest) => (_key, _file, _longest) = (key, file, longest);

    public bool IsOn
    {
        get => Preferences.Default.Get(_key, true);
        set
        {
            Preferences.Default.Set(_key, value);
            if (!value) Stop();
        }
    }

    public async Task PlayAsync()
    {
        if (await StartAsync() is { } ended) await ended;
    }

    public async Task<Task?> StartAsync()
    {
        if (!IsOn || _away) return null;
        return await Task.Run<Task?>(Open) is { } ended ? Task.WhenAny(ended, Task.Delay(_longest)) : null;
    }

    public void Stop()
    {
        bool mine;
        lock (Gate) mine = _playing?.Sound == this;
        if (mine) StopAny();
    }

    public static void PauseForBackground()
    {
        _away = true;
        StopAny();
    }

    public static void ResumeFromBackground() => _away = false;

    private static Platforms.Android.MusicPlayer? Music =>
        IPlatformApplication.Current?.Services.GetService<IMusicPlayer>() as Platforms.Android.MusicPlayer;

    private Task? Open()
    {
        if (DesktopAudio.Decode(AppPackage.PathOf("sounds/" + _file)) is not { } samples) return null;
        StopAny();
        var voice = new DesktopAudio.Voice(new DesktopAudio.Samples(samples)) { Volume = Gain };
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        voice.Ended += () => End(voice);
        lock (Gate)
        {
            if (_away || !IsOn) return null;
            _playing = (this, voice, ended);
            if (!voice.Start()) { _playing = null; return null; }
        }
        BalanceMusic();
        AppLog.Info("sound", $"Playing {_file}");
        return ended.Task;
    }

    private static void StopAny()
    {
        DesktopAudio.Voice? voice;
        lock (Gate) voice = _playing?.Voice;
        if (voice is not null) End(voice);
    }

    private static void End(DesktopAudio.Voice voice)
    {
        TaskCompletionSource ended;
        lock (Gate)
        {
            if (_playing is not { } held || held.Voice != voice) return;
            ended = held.Ended;
            _playing = null;
        }
        voice.Dispose();
        BalanceMusic();
        ended.TrySetResult();
    }

    private static void BalanceMusic() => MainThread.BeginInvokeOnMainThread(() =>
    {
        bool sounding;
        lock (Gate) sounding = _playing is not null;
        Music?.StepBack(sounding);
    });
}
