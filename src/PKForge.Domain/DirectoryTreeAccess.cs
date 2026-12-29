namespace PKForge.Domain;

/// <summary>
/// The PKForge folder on a plain filesystem (the folder id is its path). Hidden files and folders are
/// not listed: they are Syncthing's markers, old versions and half-arrived files.
/// </summary>
public sealed class DirectoryTreeAccess : IFolderTreeAccess
{
    public ValueTask<IReadOnlyList<FolderEntry>> ListTreeAsync(string treeId, CancellationToken cancellationToken = default)
    {
        var root = Root(treeId);
        var found = new List<FolderEntry>();
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(root));
        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var child in pending.Pop().EnumerateFileSystemInfos())
            {
                if (child.Name.StartsWith('.') || child.Name.EndsWith(".pkforge-tmp", StringComparison.Ordinal)) continue;
                if (child is DirectoryInfo folder) pending.Push(folder);
                else if (child is FileInfo file)
                    found.Add(new FolderEntry(Path.GetRelativePath(root, file.FullName).Replace('\\', '/'), file.Length, file.LastWriteTimeUtc));
            }
        }
        return ValueTask.FromResult<IReadOnlyList<FolderEntry>>(found);
    }

    public async ValueTask<byte[]> ReadAsync(string treeId, string path, CancellationToken cancellationToken = default) =>
        await File.ReadAllBytesAsync(Resolve(treeId, path), cancellationToken).ConfigureAwait(false);

    public async ValueTask WriteAsync(string treeId, string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default)
    {
        var target = Resolve(treeId, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        // Hidden while it is written, so neither Syncthing's other side nor a sync takes half a file.
        var temporary = Path.Combine(Path.GetDirectoryName(target)!, "." + Path.GetFileName(target) + ".pkforge-tmp");
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes.ToArray(), cancellationToken).ConfigureAwait(false);
            File.Move(temporary, target, overwrite: true);
        }
        catch
        {
            try { File.Delete(temporary); } catch (IOException) { }
            throw;
        }
    }

    public ValueTask<bool> DeleteAsync(string treeId, string path, CancellationToken cancellationToken = default)
    {
        var target = Resolve(treeId, path);
        if (!File.Exists(target)) return ValueTask.FromResult(false);
        File.Delete(target);
        return ValueTask.FromResult(true);
    }

    // A missing folder must never read as an empty one: everything would look deleted.
    private static string Root(string treeId) => Directory.Exists(treeId)
        ? Path.GetFullPath(treeId)
        : throw new MirrorNotReadyException($"The PKForge folder {treeId} is not there right now.");

    private static string Resolve(string treeId, string path)
    {
        var root = Root(treeId);
        var full = Path.GetFullPath(Path.Combine(root, path));
        return full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? full
            : throw new IOException($"{path} is outside the PKForge folder.");
    }
}
