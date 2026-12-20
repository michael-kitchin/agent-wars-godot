using System.Diagnostics;
using System.Text;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.TextFiles;

/// <summary>Keeps every tracked text file valid UTF-8.</summary>
/// <remarks>
/// <para>Purpose: The compiler on Windows reads a file with a single Windows-1252 byte (such as 0x85 for an ellipsis) through the Windows code page, and the compiler on Linux does not, so the same file fails the pull request check there.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: Every tracked file of a text kind decodes as strict UTF-8.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TextFileEncodingTests
{
    /// <summary>The file endings that name a text file.</summary>
    /// <remarks>
    /// <para>Purpose: Binary files such as packs, pictures and fonts are not read.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: Lower-case endings with the dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] TextEndings =
    [
        ".cs", ".md", ".mdc", ".py", ".json", ".tscn", ".tres", ".gd", ".yml", ".yaml", ".txt", ".csproj",
        ".slnx", ".props", ".targets", ".cfg", ".tsv", ".cjs", ".js", ".sql", ".shader", ".gdshader", ".godot",
    ];

    /// <summary>Tells whether the bytes are valid UTF-8.</summary>
    /// <remarks>
    /// <para>Purpose: Decodes strictly, so a stray single byte above 0x7F is caught, and a leading byte-order mark is fine.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: True when the bytes decode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool IsValidUtf8(byte[] bytes)
    {
        try
        {
            _ = new UTF8Encoding(false, true).GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>Lists the tracked files with git.</summary>
    /// <remarks>
    /// <para>Purpose: Reads only what is committed, so build output and a developer's scratch files never count.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: Paths relative to the root, with forward slashes.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">Git did not start or failed.</exception>
    private static string[] TrackedFiles()
    {
        var start = new ProcessStartInfo("git", ["ls-files", "-z"])
        {
            WorkingDirectory = RepositoryFiles.Root(),
            RedirectStandardOutput = true,
            UseShellExecute = false,
            StandardOutputEncoding = new UTF8Encoding(false),
        };
        using var git = Process.Start(start) ?? throw new InvalidOperationException("git did not start.");
        string output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        return git.ExitCode == 0
            ? output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            : throw new InvalidOperationException("git ls-files failed.");
    }

    /// <summary>Checks that a lone Windows-1252 byte is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the rule sees the fault that the check exists for.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: 0x85 alone fails, and the UTF-8 ellipsis passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoneWindows1252ByteIsRefused()
    {
        Assert.False(IsValidUtf8([0x61, 0x85, 0x62]));
        Assert.True(IsValidUtf8(Utf8Bytes("aâ€¦b")));
        Assert.True(IsValidUtf8(Utf8Bytes("aÂ·b")));
    }

    /// <summary>Encodes a text as UTF-8 bytes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the test lines short.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The UTF-8 bytes without a byte-order mark.</para>
    /// </remarks>
    private static byte[] Utf8Bytes(string text) => new UTF8Encoding(false).GetBytes(text);

    /// <summary>Checks every tracked text file.</summary>
    /// <remarks>
    /// <para>Purpose: Names each file that is not valid UTF-8, so the fix is to re-save it as UTF-8.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: No file is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTrackedTextFileIsValidUtf8()
    {
        string root = RepositoryFiles.Root();
        var bad = TrackedFiles()
            .Where(path => TextEndings.Contains(Path.GetExtension(path).ToLowerInvariant(), StringComparer.Ordinal))
            .Where(path => !path.StartsWith("licenses/", StringComparison.Ordinal))
            .Where(path => File.Exists(Path.Combine(root, path)))
            .Where(path => !IsValidUtf8(File.ReadAllBytes(Path.Combine(root, path))))
            .ToList();
        Assert.True(bad.Count == 0, "Not valid UTF-8: " + string.Join(", ", bad));
    }
}
