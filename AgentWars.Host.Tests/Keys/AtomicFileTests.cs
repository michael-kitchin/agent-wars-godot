using AgentWars.Host.Keys;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Keys;

/// <summary>Checks the write that the key file and the list of recent games share.</summary>
/// <remarks>
/// <para>Purpose: A file that holds a secret is replaced in one step, so a reader sees either the old bytes or the new ones, and a failed write leaves the old file alone.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AtomicFileTests : IDisposable
{
    /// <summary>A folder of its own.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>Removes the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The folder is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _folder.Dispose();

    /// <summary>The parts are joined in order, the folder is made and no temporary file is left.</summary>
    [Fact]
    public void ThePartsAreJoinedAndNoTemporaryFileIsLeft()
    {
        string path = Path.Combine(_folder.Path, "deeper", "file.bin");

        AtomicFile.Write(path, new byte[] { 1, 2 }, new byte[] { 3 });

        Assert.Equal([1, 2, 3], File.ReadAllBytes(path));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp"));
    }

    /// <summary>A second write replaces the first.</summary>
    [Fact]
    public void ASecondWriteReplacesTheFirst()
    {
        string path = Path.Combine(_folder.Path, "file.bin");
        AtomicFile.Write(path, new byte[] { 1, 2, 3, 4 });

        AtomicFile.Write(path, new byte[] { 9 });

        Assert.Equal([9], File.ReadAllBytes(path));
    }

    /// <summary>A write that cannot be moved into place removes the temporary file and tells the caller.</summary>
    [Fact]
    public void AFailedMoveLeavesNoTemporaryFile()
    {
        string path = Path.Combine(_folder.Path, "file.bin");
        Directory.CreateDirectory(path);

        Assert.ThrowsAny<Exception>(() => AtomicFile.Write(path, new byte[] { 7 }));

        Assert.Empty(Directory.GetFiles(_folder.Path, "*.tmp"));
        Assert.True(Directory.Exists(path));
    }

    /// <summary>Deleting removes the file and a leftover, and a missing file is no error.</summary>
    [Fact]
    public void DeletingRemovesTheFileAndALeftover()
    {
        string path = Path.Combine(_folder.Path, "file.bin");
        File.WriteAllBytes(path, [1]);
        File.WriteAllBytes(path + AtomicFile.TemporarySuffix, [2]);

        AtomicFile.Delete(path);
        AtomicFile.Delete(path);

        Assert.Empty(Directory.GetFiles(_folder.Path));
    }
}
