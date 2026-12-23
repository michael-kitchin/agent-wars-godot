using System.Collections.Immutable;
using AgentWars.Core.Logging;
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

    /// <summary>The heading of the map data credits.</summary>
    /// <remarks>
    /// <para>Purpose: The About tab groups the credits of the datasets behind the shipped map packs under it.</para>
    /// <para>When to use: By the About page.</para>
    /// <para>Expected outcome: A heading in capitals, as the other groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MapDataGroup = "MAP DATA";

    /// <summary>The credit that the title screen's footer ends with.</summary>
    /// <remarks>
    /// <para>Purpose: Board 1 points the player to the credits in Settings, About.</para>
    /// <para>When to use: By the title screen's footer.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FooterPointer = "Map data credits in Settings › About";

    /// <summary>The credit line of each dataset behind the shipped map packs and flags.</summary>
    /// <remarks>
    /// <para>Purpose: Each line is taken word for word from the matching section of <c>THIRD-PARTY-NOTICES.md</c>. A test in the guardrail checks that every data section of that file has a line here.</para>
    /// <para>When to use: By the About page.</para>
    /// <para>Expected outcome: One entry for each dataset, in the order of the notices file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<MapDataCredit> MapDataCredits { get; } =
    [
        new("GMTED2010", "Elevation: GMTED2010 courtesy of the U.S. Geological Survey."),
        new("Natural Earth", "Made with Natural Earth."),
        new("EarthEnv Consensus Land Cover", "EarthEnv Global 1-km Consensus Land Cover Version 1 by Tuanmu & Jetz is licensed under a Creative Commons Attribution-NonCommercial 4.0 International License."),
        new("EarthEnv Topography", "Amatulli, G., Domisch, S., Tuanmu, M.-N., Parmentier, B., Ranipeta, A., Malczyk, J., and Jetz, W. (2018) A suite of global, cross-scale topographic variables for environmental and biodiversity modeling. Scientific Data 5: 180040."),
        new("CHELSA", "CHELSA V2.1 is published under Creative Commons Zero 1.0 (CC0 1.0)."),
        new("country-flags", "Country flags are taken from hampusborgos/country-flags, which states that flags are in the public domain."),
        new("iso3166-flags", "Subdivision flags are drawn from the flag SVGs of iso3166-flags."),
    ];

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
