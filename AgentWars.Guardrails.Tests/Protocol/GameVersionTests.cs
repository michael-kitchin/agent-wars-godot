using System.Text.RegularExpressions;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Protocol;

/// <summary>Checks that the version that a sign-in compares is the version of the game.</summary>
/// <remarks>
/// <para>Purpose: The host program and the Godot client both read their version from the host project, and a player who sees another version in the Godot project would be told that the versions differ. The two must be written once and agree.</para>
/// <para>When to use: Runs with the guardrail tests. Raise both numbers together.</para>
/// <para>Expected outcome: The version in the host project file equals <c>config/version</c> in the Godot project.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class GameVersionTests
{
    /// <summary>Finds a version in the host project file.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the number without loading the project.</para>
    /// <para>When to use: By the test below.</para>
    /// <para>Expected outcome: Matches a <c>Version</c> element.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("<Version>([^<]+)</Version>")]
    private static partial Regex ProjectVersion();

    /// <summary>Finds the version in the Godot project file.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the number without loading the engine.</para>
    /// <para>When to use: By the test below.</para>
    /// <para>Expected outcome: Matches a <c>config/version</c> line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^config/version=\"([^\"]+)\"", RegexOptions.Multiline)]
    private static partial Regex GodotVersion();

    /// <summary>The two versions are the same text.</summary>
    [Fact]
    public void TheHostVersionEqualsTheGodotVersion()
    {
        string root = RepositoryFiles.Root();
        string host = File.ReadAllText(Path.Combine(root, "AgentWars.Host", "AgentWars.Host.csproj"));
        string godot = File.ReadAllText(Path.Combine(root, "AgentWars.Godot", "project.godot"));

        Match hostMatch = ProjectVersion().Match(host);
        Match godotMatch = GodotVersion().Match(godot);

        Assert.True(hostMatch.Success, "The host project sets no Version.");
        Assert.True(godotMatch.Success, "The Godot project sets no config/version.");
        Assert.Equal(godotMatch.Groups[1].Value, hostMatch.Groups[1].Value);
    }
}
