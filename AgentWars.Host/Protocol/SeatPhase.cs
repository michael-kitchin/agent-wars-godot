namespace AgentWars.Host.Protocol;

/// <summary>What a seat is doing in the current turn, public to every seat.</summary>
/// <remarks>
/// <para>Purpose: Lets each client show who is still planning, without revealing orders.</para>
/// <para>When to use: Sent in every <see cref="SeatStatus"/>.</para>
/// <para>Expected outcome: Exactly one phase for each seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SeatPhase
{
    /// <summary>A human seat with no client attached.</summary>
    Vacant,

    /// <summary>A seat that has not committed its orders yet.</summary>
    Planning,

    /// <summary>A seat that has committed its orders for this turn.</summary>
    Ready,
}
