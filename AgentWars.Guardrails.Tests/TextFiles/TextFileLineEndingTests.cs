using System.Diagnostics;
using System.Text;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.TextFiles;

/// <summary>Keeps every tracked text file stored with line feeds only.</summary>
/// <remarks>
/// <para>Purpose: An editor on Windows can write <c>\r\r\n</c> line ends, and git then stores the file as binary, so every later diff of it shows the whole file and GitHub shows no text change at all. Two documents were committed that way once.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: Every tracked file of a text kind is stored in the index with line feeds and no carriage return. The vendored notices under <c>licenses/</c> keep their own bytes, and the generated data under <c>data/</c> is not read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TextFileLineEndingTests
{
    /// <summary>The file endings that name a text file.</summary>
    /// <remarks>
    /// <para>Purpose: Binary files such as packs, pictures and fonts are not judged.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: Lower-case endings with the dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] TextEndings =
    [
        ".cs", ".md", ".mdc", ".py", ".json", ".tscn", ".tres", ".gd", ".yml", ".yaml", ".txt", ".csproj",
        ".slnx", ".props", ".targets", ".cfg", ".tsv", ".cjs", ".js", ".sql", ".shader", ".gdshader", ".godot", ".sh",
    ];

    /// <summary>The folders whose files keep their own bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The vendored notices are copied byte for byte (see <c>.gitattributes</c>), and the generated data is checked by its own sums.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: Prefixes with a trailing slash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] SkippedFolders = ["licenses/", "data/"];

    /// <summary>Tells whether an index line-ending state is acceptable.</summary>
    /// <remarks>
    /// <para>Purpose: <c>i/lf</c> is a text file with line feeds and <c>i/none</c> one with no line end at all. <c>i/crlf</c>, <c>i/mixed</c> and <c>i/-text</c> (which a lone carriage return causes) are refused.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: True for the two good states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="indexState">The first field of <c>git ls-files --eol</c>, such as <c>i/lf</c>.</param>
    private static bool IsLineFeedOnly(string indexState) =>
        string.Equals(indexState, "i/lf", StringComparison.Ordinal) || string.Equals(indexState, "i/none", StringComparison.Ordinal);

    /// <summary>Checks that the states that the fault leaves are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the rule sees the fault that the check exists for.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: Line feeds and an empty file pass, and the other states fail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyLineFeedStatesPass()
    {
        Assert.True(IsLineFeedOnly("i/lf"));
        Assert.True(IsLineFeedOnly("i/none"));
        Assert.False(IsLineFeedOnly("i/crlf"));
        Assert.False(IsLineFeedOnly("i/mixed"));
        Assert.False(IsLineFeedOnly("i/-text"));
    }

    /// <summary>Checks every tracked text file in the index.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what git stores, not the checkout, which <c>core.autocrlf</c> may change. Names each file, so the fix is to save it with line feeds and stage it again.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: No file is named. The check is skipped when the folder is not a checkout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTrackedTextFileIsStoredWithLineFeeds()
    {
        string root = RepositoryFiles.Root();
        if (!Directory.Exists(Path.Combine(root, ".git")) && !File.Exists(Path.Combine(root, ".git")))
        {
            return;
        }

        List<string> bad = [.. IndexStates(root)
            .Where(entry => TextEndings.Contains(Path.GetExtension(entry.Path).ToLowerInvariant(), StringComparer.Ordinal))
            .Where(entry => !SkippedFolders.Any(folder => entry.Path.StartsWith(folder, StringComparison.Ordinal)))
            .Where(entry => !IsLineFeedOnly(entry.State))
            .Select(entry => $"{entry.Path} ({entry.State})")
            .Order(StringComparer.Ordinal)];

        Assert.True(bad.Count == 0, "Not stored with line feeds only: " + string.Join(", ", bad));
    }

    /// <summary>Lists each tracked file with the line-ending state of its index copy.</summary>
    /// <remarks>
    /// <para>Purpose: Asks git, whose <c>--eol</c> output starts each entry with the index state and ends its fields with a tab before the path.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: Paths relative to the root, with forward slashes, and states such as <c>i/lf</c>.</para>
    /// </remarks>
    /// <param name="root">The repository root.</param>
    /// <exception cref="InvalidOperationException">Git did not start or failed.</exception>
    private static List<(string Path, string State)> IndexStates(string root)
    {
        var start = new ProcessStartInfo("git", ["-C", root, "ls-files", "--eol", "-z"])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            StandardOutputEncoding = new UTF8Encoding(false),
        };
        using var git = Process.Start(start) ?? throw new InvalidOperationException("git did not start.");
        string output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        if (git.ExitCode != 0)
        {
            throw new InvalidOperationException("git ls-files --eol failed.");
        }

        return [.. output
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split('\t', 2))
            .Where(parts => parts.Length == 2)
            .Select(parts => (parts[1], parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries)[0]))];
    }
}
