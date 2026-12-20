namespace AgentWars.Presentation.Network;

/// <summary>Tells whether a view that arrives belongs to a match other than the one that is on screen.</summary>
/// <remarks>
/// <para>Purpose: A guest who was away while the host played New match and started the next one gets that match's views over the connection of the old one. The screen must hand them back to the lobby flow instead of drawing them on the old map.</para>
/// <para>When to use: By the match screen of a joined match, for each view before it is queued. Never for a match of this process or a replay, where turns may go back.</para>
/// <para>Expected outcome: True for another map, for a plain view after the match's end, and for a turn before the newest one that arrived.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AnotherMatchRule
{
    /// <summary>Decides for one view.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: For each view of a joined match.</para>
    /// <para>Expected outcome: True when the view starts another match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shownMapId">The map that is on screen.</param>
    /// <param name="newestTurn">The newest turn that arrived, or 0 when none has.</param>
    /// <param name="ended">Whether the match on screen has ended.</param>
    /// <param name="viewMapId">The map of the arriving view.</param>
    /// <param name="viewTurn">The turn of the arriving view.</param>
    /// <param name="isFinal">Whether the arriving view is the end of a match.</param>
    public static bool Starts(string shownMapId, int newestTurn, bool ended, string viewMapId, int viewTurn, bool isFinal) =>
        !string.Equals(shownMapId, viewMapId, StringComparison.Ordinal) || viewTurn < newestTurn || (ended && !isFinal);
}
