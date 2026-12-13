namespace AgentWars.Core.Tests.Support;

/// <summary>Finds the committed map packs.</summary>
/// <remarks>
/// <para>Purpose: The packs are close to 1 GB, so tests read them in place instead of copying them to the test output.</para>
/// <para>When to use: Call <see cref="Root"/> when a test loads a real map.</para>
/// <para>Expected outcome: The <c>data/generated</c> folder of the repository.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PackFolder
{
    /// <summary>Walks up from the test assembly to the folder with <c>AgentWars.slnx</c> and returns its pack folder.</summary>
    /// <remarks>
    /// <para>Purpose: Locates the packs without a configured path.</para>
    /// <para>When to use: At the start of a test that loads a map.</para>
    /// <para>Expected outcome: The absolute path of <c>data/generated</c>.</para>
    /// </remarks>
    /// <exception cref="DirectoryNotFoundException">No solution file was found above the test assembly.</exception>
    public static string Root()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "AgentWars.slnx")))
            {
                return Path.Combine(folder.FullName, "data", "generated");
            }
        }

        throw new DirectoryNotFoundException("AgentWars.slnx was not found above the test assembly.");
    }
}
