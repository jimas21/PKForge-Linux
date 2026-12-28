using PKForge.Domain;

namespace PKForge.App.Services;

// Desktop versions of Services/MenuSounds.cs and Services/GameSound.cs. There is no audio on
// Linux yet: the settings are kept and every scene plays silent, as it does on Android when a
// sound cannot be read.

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

    public static bool IsOn
    {
        get => Preferences.Default.Get(Key, true);
        set => Preferences.Default.Set(Key, value);
    }

    public static void Load() { }
    public static void PauseForBackground() { }
    public static void ResumeFromBackground() { }
    public static void Play(MenuSound sound) { }
    public static void Opened(object window) { }
    public static void Pressed(PadButton? button) { }
    public static void Closed(object window) { }
    public static void Say(Talk line, int shown) { }

    public static TalkVoice VoiceOf(int species, string? emotion = null) =>
        TalkVoice.Of(species, Engine.SpeciesSize.Of(species)?.Metres, emotion);
}

public sealed class GameSound
{
    public static GameSound Achievement { get; } = new("achievement_sound");
    public static GameSound Evolution { get; } = new("evolution_sound");

    private readonly string _key;

    private GameSound(string key) => _key = key;

    public bool IsOn
    {
        get => Preferences.Default.Get(_key, true);
        set => Preferences.Default.Set(_key, value);
    }

    public Task PlayAsync() => Task.CompletedTask;
    public Task<Task?> StartAsync() => Task.FromResult<Task?>(null);
    public void Stop() { }
    public static void PauseForBackground() { }
    public static void ResumeFromBackground() { }
}
