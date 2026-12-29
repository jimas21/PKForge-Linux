using Xunit;
using PKForge.Domain;

namespace PKForge.Domain.Tests;

public sealed class DirectoryTreeAccessTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("pkforge-tree").FullName;
    private readonly DirectoryTreeAccess _tree = new();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Writes_lists_reads_and_deletes_by_relative_path()
    {
        await _tree.WriteAsync(_root, "Bank/01 - Box 1/001.pk1", new byte[] { 1, 2 });
        await _tree.WriteAsync(_root, "Bank/01 - Box 1/001.pk1", new byte[] { 3 });
        Assert.Equal("Bank/01 - Box 1/001.pk1", Assert.Single(await _tree.ListTreeAsync(_root)).Path);
        Assert.Equal(new byte[] { 3 }, await _tree.ReadAsync(_root, "Bank/01 - Box 1/001.pk1"));
        Assert.True(await _tree.DeleteAsync(_root, "Bank/01 - Box 1/001.pk1"));
        Assert.False(await _tree.DeleteAsync(_root, "Bank/01 - Box 1/001.pk1"));
    }

    [Fact]
    public async Task Hidden_files_and_folders_are_left_alone()
    {
        Directory.CreateDirectory(Path.Combine(_root, ".stversions"));
        File.WriteAllText(Path.Combine(_root, ".stversions", "old.pk1"), "x");
        File.WriteAllText(Path.Combine(_root, ".syncthing.new.pk1.tmp"), "x");
        Assert.Empty(await _tree.ListTreeAsync(_root));
    }

    [Fact]
    public async Task A_missing_folder_is_never_an_empty_one_and_paths_stay_inside()
    {
        await Assert.ThrowsAsync<MirrorNotReadyException>(async () => await _tree.ListTreeAsync(Path.Combine(_root, "gone")));
        await Assert.ThrowsAsync<IOException>(async () => await _tree.WriteAsync(_root, "../out.pk1", new byte[] { 1 }));
    }
}
