namespace AgentWars.Core.State;

/// <summary>Where a match is in its turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the three phases of the match lifecycle.</para>
/// <para>When to use: In the match state.</para>
/// <para>Expected outcome: One phase at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MatchPhase
{
    /// <summary>Sides plan their orders.</summary>
    /// <remarks>
    /// <para>Purpose: The state between turns.</para>
    /// <para>When to use: After a match starts and after each finished turn.</para>
    /// <para>Expected outcome: Orders may be given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Planning,

    /// <summary>The turn is being worked out.</summary>
    /// <remarks>
    /// <para>Purpose: The state while the host resolves.</para>
    /// <para>When to use: Between the start and the end of resolution.</para>
    /// <para>Expected outcome: No orders are taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Resolving,

    /// <summary>The match is over.</summary>
    /// <remarks>
    /// <para>Purpose: The final state.</para>
    /// <para>When to use: After a result is set.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ended,
}
