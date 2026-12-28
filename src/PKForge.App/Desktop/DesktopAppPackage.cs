using PKForge.Infrastructure;

namespace PKForge.App.Services;

/// <summary>Desktop version of Services/AppPackage.cs: the bundled fonts and sounds that Skia opens by path.</summary>
internal static class AppPackage
{
    private static readonly Lazy<PackageFiles> Files = new(() => new PackageFiles(FileSystem.CacheDirectory,
        DesktopEmulatorScanner.BuildEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture),
        "NDS12.ttf", "MPLUSRounded1c-Regular.ttf", "menu-sounds", "gym-badge.m4a", "evolution.m4a"));

    public static string PathOf(string asset, bool again = false) =>
        Files.Value.Get(Path.GetFileName(asset), () => FileSystem.OpenAppPackageFileAsync(asset).GetAwaiter().GetResult(), again);
}
