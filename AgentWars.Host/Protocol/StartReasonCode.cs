namespace AgentWars.Host.Protocol;

/// <summary>Why the match cannot start yet.</summary>
/// <remarks>
/// <para>Purpose: Facts that the host sends, so that the client turns each into its own sentence.</para>
/// <para>When to use: In a start reason of the lobby state.</para>
/// <para>Expected outcome: The client shows one line for each reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum StartReasonCode
{
    /// <summary>A human seat has no player.</summary>
    SeatEmpty,

    /// <summary>The player who holds a seat is away.</summary>
    PlayerAway,

    /// <summary>The player who holds a seat has not picked a home.</summary>
    NeedsHome,

    /// <summary>Fewer than two sides would play.</summary>
    NeedsTwoSides,
}
