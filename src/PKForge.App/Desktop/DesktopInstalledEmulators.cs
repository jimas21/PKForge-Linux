using PKForge.Domain;
using PKForge.Infrastructure;
using SkiaSharp;

namespace PKForge.App.Services;

/// <summary>An emulator PKForge reads on Linux: its name, the consoles it is for, and the folder to choose for it.</summary>
/// <param name="Kind">Null when it is linked by one file.</param>
internal sealed record EmulatorEntry(string Name, string Consoles, EmulatorKind? Kind, string? Folder, params string[] Packages)
{
    /// <summary>What to choose for it, said by the setup's voice.</summary>
    public string Hint => Folder is { } folder ? $"For {Name}, pick {folder}." : "Pick a save file of any game.";
}

/// <summary>Desktop version of Services/InstalledEmulators.cs: the emulators that exist on Linux, those found on this machine first.</summary>
internal static class InstalledEmulators
{
    public static readonly EmulatorEntry File = new("One save file", "Any game", null, null);

    private static readonly EmulatorEntry[] Known =
    [
        new("RetroArch", "GB, GBC, GBA, DS", EmulatorKind.RetroArch, "its saves folder"),
        new("melonDS", "DS", EmulatorKind.MelonDS, "your .sav folder"),
        new("mGBA", "GB, GBC, GBA", EmulatorKind.PokeDaisy, "its saves folder"),
        new("Azahar", "3DS", EmulatorKind.Azahar, "its user folder"),
        new("Dolphin", "GameCube, Wii", EmulatorKind.Dolphin, "the folder with GC and Wii"),
        new("Eden or Citron", "Switch", EmulatorKind.Eden, "its data folder"),
    ];

    public static IReadOnlyList<(EmulatorEntry Entry, SKImage? Icon)> Read()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var here = LinuxEmulatorLocations.Find(home, []).Select(folder => folder.Kind).ToHashSet();
        return [.. Known.OrderBy(entry => entry.Kind is { } kind && here.Contains(kind) ? 0 : 1).Append(File).Select(entry => (entry, (SKImage?)null))];
    }

    public static IReadOnlyList<(EmulatorEntry Entry, SKImage? Icon)> Unasked => [.. Known.Append(File).Select(entry => (entry, (SKImage?)null))];
}
