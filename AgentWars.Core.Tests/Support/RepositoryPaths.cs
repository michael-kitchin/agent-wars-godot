namespace AgentWars.Core.Tests.Support;

/// <summary>Finds the repository and paths inside it.</summary>
/// <remarks>
/// <para>Purpose: Gives every test project one way to find the repository root, so that no test walks up the folders by itself.</para>
/// <para>When to use: When a test reads a file of the repository, such as a pack or a source file.</para>
/// <para>Expected outcome: Absolute paths that work from any build output folder, on Windows and Linux.</para>
/// <para>Exceptions: <see cref="DirectoryNotFoundException"/> when no folder above the test assembly holds the solution file.</para>
/// </remarks>
public static class RepositoryPaths
{
    /// <summary>Walks up from the test assembly to the folder that holds <c>AgentWars.slnx</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Locates the repository without a configured path.</para>
    /// <para>When to use: At the start of a test that needs a repository file.</para>
    /// <para>Expected outcome: The absolute path of the repository root.</para>
    /// </remarks>
    /// <exception cref="DirectoryNotFoundException">No solution file was found above the test assembly.</exception>
    public static string Root()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "AgentWars.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new DirectoryNotFoundException("AgentWars.slnx was not found above the test assembly.");
    }

    /// <summary>Returns the folder of the generated map packs.</summary>
    /// <remarks>
    /// <para>Purpose: Names the committed packs.</para>
    /// <para>When to use: When a test loads a real map.</para>
    /// <para>Expected outcome: The absolute path of <c>data/generated</c>.</para>
    /// </remarks>
    /// <exception cref="DirectoryNotFoundException">No solution file was found above the test assembly.</exception>
    public static string Generated() => Of("data", "generated");

    /// <summary>Returns a path under the repository root.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a repository path with the right separators.</para>
    /// <para>When to use: When a test needs a file or folder by its path from the root.</para>
    /// <para>Expected outcome: The root joined with the parts.</para>
    /// </remarks>
    /// <param name="parts">The folder and file names below the root.</param>
    /// <exception cref="DirectoryNotFoundException">No solution file was found above the test assembly.</exception>
    public static string Of(params string[] parts) => Path.Combine([Root(), .. parts]);
}
