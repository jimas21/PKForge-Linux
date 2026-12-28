using PKForge.Domain;
using PKForge.Infrastructure;
using Xunit;

namespace PKForge.Domain.Tests;

public sealed class LinuxEmulatorLocationsTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("pkforge-home-").FullName;

    private readonly string _media = Directory.CreateTempSubdirectory("pkforge-media-").FullName;

    public void Dispose()
    {
        Directory.Delete(_home, recursive: true);
        Directory.Delete(_media, recursive: true);
    }

    private string OnCard(string relative) => Directory.CreateDirectory(Path.Combine(_media, relative)).FullName;

    private string Folder(string relative) => Directory.CreateDirectory(Path.Combine(_home, relative)).FullName;

    [Fact]
    public void FindsOnlyFoldersThatExist()
    {
        Folder(".var/app/org.libretro.RetroArch/config/retroarch");
        Folder(".local/share/dolphin-emu");

        var found = LinuxEmulatorLocations.Find(_home, [], _media);

        Assert.Equal([EmulatorKind.RetroArch, EmulatorKind.Dolphin], found.Select(f => f.Kind));
        Assert.Equal("RetroArch (Flatpak)", found[0].DisplayName);
    }

    [Fact]
    public void EmuDeckLinkIntoAnEmulatorFolderIsNotListedTwice()
    {
        if (!OperatingSystem.IsLinux()) return; // symlinks need no privilege only on Linux
        var flatpakSaves = Folder(".var/app/org.libretro.RetroArch/config/retroarch/saves");
        Folder("Emulation/saves");
        Directory.CreateSymbolicLink(Path.Combine(_home, "Emulation/saves/retroarch"), flatpakSaves);

        var found = LinuxEmulatorLocations.Find(_home, [], _media);

        var only = Assert.Single(found);
        Assert.Equal("RetroArch (Flatpak)", only.DisplayName);
    }

    [Fact]
    public void FolderInsideOneAlreadyLinkedIsSkippedButOtherEmulatorsAreNot()
    {
        Folder(".config/retroarch");
        Folder(".local/share/azahar-emu");

        var found = LinuxEmulatorLocations.Find(_home, [(EmulatorKind.RetroArch, _home)], _media);

        Assert.Equal([EmulatorKind.Azahar], found.Select(f => f.Kind));
    }

    [Theory]
    [InlineData("deck/0a1b2c3d")] // SteamOS 3.5 and later
    [InlineData("mmcblk0p1")]     // earlier
    public void FindsEmuDeckOnAnSdCard(string card)
    {
        var azahar = OnCard(card + "/Emulation/storage/azahar");
        var melon = OnCard(card + "/Emulation/saves/melonds");
        OnCard("deck/holiday-photos/DCIM");

        var found = LinuxEmulatorLocations.Find(_home, [], _media);

        Assert.Equal([melon, azahar], found.Select(f => f.Path).OrderBy(path => path.Contains("azahar")));
        Assert.All(found, f => Assert.EndsWith(", SD card", f.DisplayName));
    }

    [Fact]
    public void HomeFoldersOfAnotherSystemOnTheCardAreNotSearched()
    {
        OnCard("deck/0a1b2c3d/Emulation");
        OnCard("deck/0a1b2c3d/.config/retroarch");

        Assert.Empty(LinuxEmulatorLocations.Find(_home, [], _media));
    }

    [Fact]
    public void CitronAndYuzuAreRead()
    {
        Folder(".local/share/citron");
        Folder(".local/share/yuzu");

        Assert.Equal(["Citron", "yuzu"], LinuxEmulatorLocations.Find(_home, [], _media).Select(f => f.DisplayName));
    }

    [Fact]
    public void EmuDeckFolderOfLinksIsListedOnlyWhenItLeadsSomewhereNew()
    {
        if (!OperatingSystem.IsLinux()) return; // symlinks need no privilege only on Linux
        var storage = OnCard("deck/0a1b2c3d/Emulation/storage/azahar/sdmc");
        var oldCitra = Folder("old-citra/sdmc");
        Directory.CreateSymbolicLink(Path.Combine(OnCard("deck/0a1b2c3d/Emulation/saves/azahar"), "saves"), storage);
        Directory.CreateSymbolicLink(Path.Combine(OnCard("deck/0a1b2c3d/Emulation/saves/citra"), "saves"), oldCitra);

        var found = LinuxEmulatorLocations.Find(_home, [], _media);

        Assert.Equal(["Azahar (EmuDeck storage), SD card", "Citra (EmuDeck), SD card"], found.Select(f => f.DisplayName));
    }
}
