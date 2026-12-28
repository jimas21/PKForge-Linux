using PKForge.Domain;
using PKForge.Infrastructure;

namespace PKForge.App;

/// <summary>Scans a desktop folder for Pokémon saves with the shared <see cref="EmulatorSaveScanner"/> rules.</summary>
public sealed class DesktopEmulatorScanner(ISaveEngine engine)
    : EmulatorSaveScanner(engine, new FileScanCacheStore())
{
    /// <summary>
    /// Identifies this build (the app assembly's module id, new with every code change). Not a
    /// file time: Flatpak installs every file with the same zero timestamp.
    /// </summary>
    internal static long BuildEpoch { get; } =
        BitConverter.ToInt64(typeof(DesktopEmulatorScanner).Assembly.ManifestModule.ModuleVersionId.ToByteArray());

    protected override ISaveTree OpenTree(string treeId) => new FileSystemSaveTree(treeId);

    protected override long InstallEpoch => BuildEpoch;
}

/// <summary>The scan cache in a file of its own beside the app's data.</summary>
internal sealed class FileScanCacheStore : IScanCacheStore
{
    private static string FilePath => Path.Combine(FileSystem.AppDataDirectory, "scan-cache.json");

    public string? Load() => File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;

    public void Save(string json)
    {
        try
        {
            var temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, json);
            File.Move(temporary, FilePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Only a cache: the files are read again next time.
        }
    }
}

/// <summary>
/// The members shared code reads from the Android scanner by name, so those files stay
/// exactly as PKForge ships them.
/// </summary>
internal static class AndroidEmulatorScanner
{
    internal static long InstallEpoch => DesktopEmulatorScanner.BuildEpoch;
    internal static void WarmCache() { }
}
