namespace AgentWars.Guardrails.Tests.Support;

/// <summary>Finds the repository and lists its C# source files.</summary>
/// <remarks>
/// <para>Purpose: Lets the guardrail checks read the real code of the port, whatever folder the tests run from.</para>
/// <para>When to use: In the repository checks. The unit tests of a rule use small source texts instead.</para>
/// <para>Expected outcome: Files of the <c>AgentWars.*</c> folders, without build output and Godot's cache.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RepositoryFiles
{
    /// <summary>The folder names that never hold source.</summary>
    /// <remarks>
    /// <para>Purpose: Build output and the Godot cache hold generated code.</para>
    /// <para>When to use: By <see cref="SourceFiles"/>.</para>
    /// <para>Expected outcome: Three names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] SkippedFolders = ["bin", "obj", ".godot"];

    /// <summary>Finds the repository root.</summary>
    /// <remarks>
    /// <para>Purpose: Walks up from the test assembly to the folder that holds <c>AgentWars.slnx</c>.</para>
    /// <para>When to use: When a check needs a path in the repository.</para>
    /// <para>Expected outcome: The absolute path of the root.</para>
    /// </remarks>
    /// <exception cref="DirectoryNotFoundException">No folder above the assembly holds the solution file.</exception>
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

    /// <summary>Lists the C# files of the <c>AgentWars.*</c> folders.</summary>
    /// <remarks>
    /// <para>Purpose: The files that the naming and geometry checks read.</para>
    /// <para>When to use: In the repository checks.</para>
    /// <para>Expected outcome: Pairs of the path relative to the root, with forward slashes, and the absolute path, in ordinal order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<(string Relative, string Absolute)> SourceFiles()
    {
        string root = Root();
        return [.. Directory.EnumerateDirectories(root, "AgentWars.*")
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Select(path => (Relative: Path.GetRelativePath(root, path).Replace('\\', '/'), Absolute: path))
            .Where(file => !file.Relative.Split('/').Any(segment => SkippedFolders.Contains(segment, StringComparer.Ordinal)))
            .OrderBy(file => file.Relative, StringComparer.Ordinal)];
    }
}
