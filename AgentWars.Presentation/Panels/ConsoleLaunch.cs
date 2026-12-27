namespace AgentWars.Presentation.Panels;

/// <summary>Picks the tab that the console opens on when a match starts.</summary>
/// <remarks>
/// <para>Purpose: A saved match that is played on starts with planning off, so it opens on Command, where Start is, as the reference's console does for a live match.</para>
/// <para>When to use: Once, with the first view of a match.</para>
/// <para>Expected outcome: A tab to open unfolded, or null to leave the console folded.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConsoleLaunch
{
    /// <summary>Gives the tab to open.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>consoleTabIdForLiveMatchLaunch</c>.</para>
    /// <para>When to use: With the first view.</para>
    /// <para>Expected outcome: Command for a loaded, live match with hexes. Null for a new match, a finished one or a map with no hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loaded">Whether the match is a saved one that is played on.</param>
    /// <param name="finished">Whether the match is over.</param>
    /// <param name="hasHexes">Whether the map has any hex.</param>
    public static ConsoleTab? TabFor(bool loaded, bool finished, bool hasHexes) => loaded && !finished && hasHexes ? ConsoleTab.Command : null;
}
