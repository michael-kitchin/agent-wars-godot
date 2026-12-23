using System.Text.RegularExpressions;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Protocol;

/// <summary>Checks that the version that a sign-in compares is the version of the game.</summary>
/// <remarks>
/// <para>Purpose: A sign-in compares the version of the host project, and the title screen, the About tab and the client's log header show the version of the client's own project. A player who sees one version and is told that the versions differ, or a download that says "Development build", would be wrong. The three must agree.</para>
/// <para>When to use: Runs with the guardrail tests. Raise the three numbers together.</para>
/// <para>Expected outcome: The version in the host project file and in the client project file equals <c>config/version</c> in the Godot project.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class GameVersionTests
{
    /// <summary>Finds a version in a project file.</summary>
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

    /// <summary>The host's version and the client's are the text of <c>config/version</c>.</summary>
    [Theory]
    [InlineData("AgentWars.Host", "AgentWars.Host.csproj")]
    [InlineData("AgentWars.Godot", "AgentWars.Godot.csproj")]
    public void TheProjectVersionEqualsTheGodotVersion(string folder, string projectFile)
    {
        string root = RepositoryFiles.Root();
        string project = File.ReadAllText(Path.Combine(root, folder, projectFile));
        string godot = File.ReadAllText(Path.Combine(root, "AgentWars.Godot", "project.godot"));

        Match projectMatch = ProjectVersion().Match(project);
        Match godotMatch = GodotVersion().Match(godot);

        Assert.True(projectMatch.Success, $"{projectFile} sets no Version.");
        Assert.True(godotMatch.Success, "The Godot project sets no config/version.");
        Assert.Equal(godotMatch.Groups[1].Value, projectMatch.Groups[1].Value);
    }
}
