namespace AgentWars.Core.Outcomes;

/// <summary>Why a match ended.</summary>
/// <remarks>
/// <para>Purpose: Holds the four reasons of the reference.</para>
/// <para>When to use: In the match result.</para>
/// <para>Expected outcome: One reason for each ended match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GameEndReason
{
    /// <summary>One side was left.</summary>
    /// <remarks>
    /// <para>Purpose: The deathmatch ending.</para>
    /// <para>When to use: When all other sides are knocked out.</para>
    /// <para>Expected outcome: A winner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    LastSideStanding,

    /// <summary>The turn limit was reached.</summary>
    /// <remarks>
    /// <para>Purpose: The limit ending.</para>
    /// <para>When to use: Under the turn limit rule.</para>
    /// <para>Expected outcome: The seat with the most city hexes wins, or nobody on a tie.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TurnLimit,

    /// <summary>Every active side qualified for a knockout on one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody is knocked out and the sides are ranked.</para>
    /// <para>When to use: When all sides fall at once.</para>
    /// <para>Expected outcome: Usually no winner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MutualElimination,

    /// <summary>A host ended the match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference calls this ended by human, although the host seat ends it.</para>
    /// <para>When to use: When the host stops a match.</para>
    /// <para>Expected outcome: The active seats ranked by city hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    EndedByHuman,
}
