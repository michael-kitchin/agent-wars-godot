namespace AgentWars.Host.Tests.Support;

/// <summary>A new folder under the system temporary folder that deletes itself.</summary>
/// <remarks>
/// <para>Purpose: Gives a test a place to write files without touching the repository.</para>
/// <para>When to use: In a <c>using</c> in any test that writes files.</para>
/// <para>Expected outcome: The folder exists until disposal, and then it and its contents are gone.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TemporaryFolder : IDisposable
{
    /// <summary>Creates the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Names a folder that no other test shares.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: An empty folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TemporaryFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "agent-wars-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    /// <summary>Gets the path of the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the test where to write.</para>
    /// <para>When to use: When a test builds a path.</para>
    /// <para>Expected outcome: An absolute path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Path { get; }

    /// <summary>Deletes the folder with everything in it.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: The folder is gone. A file that stays locked is left, and the test does not fail for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // A file still held by another handle is left for the system's temporary folder cleanup.
        }
    }
}
