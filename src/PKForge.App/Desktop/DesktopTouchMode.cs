namespace PKForge.App.Services;

/// <summary>How PKForge is played: with a pad, its keys shown on screen, or with the fingers alone.</summary>
public enum PlayStyle { Handheld, Touch }

/// <summary>Desktop version of Services/TouchMode.cs: a Deck is a handheld until the player says otherwise.</summary>
public static class TouchMode
{
    private const string Key = "play_style";
    private static PlayStyle? _chosen =
        Enum.TryParse<PlayStyle>(Preferences.Default.Get(Key, ""), out var style) ? style : null;

    public static bool On => _chosen == PlayStyle.Touch;

    public static bool Asked => _chosen is not null;

    public static event Action? Changed;

    public static void Choose(PlayStyle style)
    {
        var was = On;
        _chosen = style;
        Preferences.Default.Set(Key, style.ToString());
        if (On != was) Changed?.Invoke();
    }

    public static PlayStyle Guess() => PlayStyle.Handheld;
}
