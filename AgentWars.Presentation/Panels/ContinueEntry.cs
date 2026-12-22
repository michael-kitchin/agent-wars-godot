namespace AgentWars.Presentation.Panels;

/// <summary>Describes the match that the title screen's Continue opens.</summary>
/// <remarks>
/// <para>Purpose: The input of the Continue caption. The client fills it from the newest unfinished saved match.</para>
/// <para>When to use: Each time the title screen shows.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapName">The name of the map the match is played on.</param>
/// <param name="Turn">The turn the match has reached.</param>
/// <param name="SavedAt">When the file was last written.</param>
public sealed record ContinueEntry(string MapName, int Turn, DateTimeOffset SavedAt);
