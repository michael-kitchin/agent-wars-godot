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
    /// <remarks>
    /// <para>Purpose: Tells the other players that nobody is at the seat.</para>
    /// <para>When to use: Before the seat is first claimed and after its client drops, even when its orders are already committed.</para>
    /// <para>Expected outcome: The seat does not hold up the turn, except that the first turn waits for every human seat to be claimed once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Vacant,

    /// <summary>A seat that has not committed its orders yet.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who the turn is waiting for.</para>
    /// <para>When to use: From the start of a turn, and again after Ready is taken back.</para>
    /// <para>Expected outcome: The turn cannot resolve while any seat is in this phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Planning,

    /// <summary>A seat that has committed its orders for this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the seat no longer holds up the turn.</para>
    /// <para>When to use: After a Ready request is accepted or a consultation settles.</para>
    /// <para>Expected outcome: A human seat can go back to <see cref="Planning"/> until the turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ready,

    /// <summary>A seat whose side is a party to the battle in progress.</summary>
    /// <remarks>
    /// <para>Purpose: The sides of a battle are public, so every client shows who fights.</para>
    /// <para>When to use: While a battle is in progress, for each party seat that is not vacant.</para>
    /// <para>Expected outcome: Never sent when no battle is fought, so a client that knows only the older phases sees none of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InBattle,

    /// <summary>A seat that waits for the battle in progress to end.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who is held up by the battle without saying where it is.</para>
    /// <para>When to use: While a battle is in progress, for each seat that is not vacant and not a party.</para>
    /// <para>Expected outcome: Its orders are kept, and it may plan again when the battle ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Waiting,
}
