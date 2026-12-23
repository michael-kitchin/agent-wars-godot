using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Projects;

/// <summary>Keeps a <c>.uid</c> file beside every C# script of the Godot project.</summary>
/// <remarks>
/// <para>Purpose: Godot writes a <c>.cs.uid</c> file for each script the first time it imports the project, and the repository commits them. A script committed without its file leaves a new untracked file after every checkout's first import, and a scene that points at the script by its id can break between machines.</para>
/// <para>When to use: Runs with the guardrail tests, on a checkout that has been imported or exported once.</para>
/// <para>Expected outcome: Every <c>.cs</c> file under <c>AgentWars.Godot</c> that is tracked has a <c>.cs.uid</c> file beside it that is also tracked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GodotScriptUidTests
{
    /// <summary>Compares the scripts with the files in the git index.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the index, so that an import that wrote a file on this machine but left it untracked still fails.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: No script without a tracked <c>.uid</c> file.</para>
    /// <para>Exceptions: The check is skipped when git is not available or the folder is not a checkout.</para>
    /// </remarks>
    [Fact]
    public void EveryTrackedGodotScriptHasATrackedUidFile()
    {
        string root = RepositoryFiles.Root();
        if (!Directory.Exists(Path.Combine(root, ".git")) && !File.Exists(Path.Combine(root, ".git")))
        {
            return;
        }

        string[] tracked = TrackedFiles(root);
        HashSet<string> trackedSet = new(tracked, StringComparer.Ordinal);
        List<string> missing = [.. tracked
            .Where(path => path.StartsWith("AgentWars.Godot/", StringComparison.Ordinal) && path.EndsWith(".cs", StringComparison.Ordinal))
            .Where(path => !trackedSet.Contains(path + ".uid"))
            .Order(StringComparer.Ordinal)];

        Assert.True(missing.Count == 0, "Scripts without a tracked .uid file: " + string.Join(", ", missing));
    }

    /// <summary>Lists the files that git tracks.</summary>
    /// <remarks>
    /// <para>Purpose: Asks git for the index, with forward slashes.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The paths relative to the root.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when git fails.</para>
    /// </remarks>
    /// <param name="root">The repository root.</param>
    private static string[] TrackedFiles(string root)
    {
        System.Diagnostics.ProcessStartInfo start = new("git", ["-C", root, "ls-files", "-z", "AgentWars.Godot"])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start)
            ?? throw new InvalidOperationException("git did not start.");
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0
            ? output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            : throw new InvalidOperationException("git ls-files failed.");
    }
}
