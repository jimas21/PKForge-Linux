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

    /// <summary>
    /// skip-saves.txt beside the app's data: one file name per line, * and ? allowed, # for a
    /// comment. For saves of a ROM hack PKForge takes for the original game, where an edit would
    /// ruin the save.
    /// </summary>
    protected override bool IsKeptAway(string fileName)
    {
        try
        {
            var list = Path.Combine(FileSystem.AppDataDirectory, "skip-saves.txt");
            return File.Exists(list) && File.ReadLines(list).Select(line => line.Trim())
                .Any(line => line.Length > 0 && line[0] != '#' && System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(line, fileName));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The list exists and cannot be read: nothing is offered rather than the wrong save.
            Services.AppLog.Warn("scan", $"skip-saves.txt could not be read, no save is linked: {error.Message}");
            return true;
        }
    }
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
