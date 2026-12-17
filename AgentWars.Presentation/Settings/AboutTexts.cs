using AgentWars.Presentation.Diagnostics;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Settings;

/// <summary>What the About tab of Settings says.</summary>
/// <remarks>
/// <para>Purpose: The tab's words, so that tests can read them. It shows no path, because the log folder's path holds the player's user name.</para>
/// <para>When to use: The Settings dialog builds the About tab from them.</para>
/// <para>Expected outcome: Fixed words, and a version that is honest about a build with no version.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AboutTexts
{
    /// <summary>The tab's caption.</summary>
    public const string Tab = "About";

    /// <summary>The title of the group.</summary>
    public const string Group = "ABOUT";

    /// <summary>The label of the version row.</summary>
    public const string VersionLabel = "Version";

    /// <summary>The label of the engine row.</summary>
    public const string GodotLabel = "Godot";

    /// <summary>The label of the row with the log button.</summary>
    public const string LogLabel = "Log files";

    /// <summary>How to send the log.</summary>
    public const string LogSentence = "When you report a problem, attach godot.log from the log folder to an issue or an email. Keys and messages are never written to it.";

    /// <summary>Writes the version row's value.</summary>
    /// <remarks>
    /// <para>Purpose: The version without the build metadata, or "Development build" for a build with none.</para>
    /// <para>When to use: When the tab is built.</para>
    /// <para>Expected outcome: For example <c>0.1.0-preview.1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="informationalVersion">The assembly's informational version, or null.</param>
    /// <returns>The text.</returns>
    public static string Version(string? informationalVersion) => BuildVersion.Of(informationalVersion) ?? TitleModel.DevelopmentBuild;
}
