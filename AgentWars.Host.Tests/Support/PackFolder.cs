namespace AgentWars.Host.Tests.Support;

/// <summary>Finds the folder of the generated map packs.</summary>
/// <remarks>
/// <para>Purpose: Lets host tests load a real map, the same way the core tests do, without a path that depends on the machine.</para>
/// <para>When to use: By <see cref="MapFixture"/> and by the one test that loads the global map.</para>
/// <para>Expected outcome: The <c>data/generated</c> folder of the repository.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PackFolder
{
    /// <summary>Walks up from the test assembly to the solution file and returns its pack folder.</summary>
    /// <remarks>
    /// <para>Purpose: Works from any build output folder, on Windows and Linux.</para>
    /// <para>When to use: Before a map is loaded.</para>
    /// <para>Expected outcome: The path of <c>data/generated</c>.</para>
    /// </remarks>
    /// <exception cref="DirectoryNotFoundException">No parent folder holds <c>AgentWars.slnx</c>.</exception>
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
