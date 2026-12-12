namespace AgentWars.Host.Protocol;

/// <summary>Why the host refused a request.</summary>
/// <remarks>
/// <para>Purpose: Gives a client a stable reason to act on, apart from the human-readable detail.</para>
/// <para>When to use: Carried by <see cref="RequestRejected"/>.</para>
/// <para>Expected outcome: One reason for each rejected request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RejectionReason
{
    /// <summary>The claimed seat is not in this match.</summary>
    /// <remarks>
    /// <para>Purpose: Separates a seat this match does not have from one that is taken.</para>
    /// <para>When to use: On a claim for a seat number above the match's seat count.</para>
    /// <para>Expected outcome: Claiming the same seat again fails again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    UnknownSeat,

    /// <summary>The claimed seat is an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps clients from taking over a commander's seat.</para>
    /// <para>When to use: On a claim for an AI seat.</para>
    /// <para>Expected outcome: Claiming the same seat again fails again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatNotHuman,

    /// <summary>Another client holds the claimed seat.</summary>
    /// <remarks>
    /// <para>Purpose: Protects a seat from a second client.</para>
    /// <para>When to use: On a claim while another client holds the seat.</para>
    /// <para>Expected outcome: The claim can succeed later, if that client drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatTaken,

    /// <summary>The client already holds a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each connection to one seat, so a client never receives two seats' views.</para>
    /// <para>When to use: On a second claim from one connection, even for the same seat.</para>
    /// <para>Expected outcome: The client keeps the seat it has.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AlreadySeated,

    /// <summary>The client asked for something before it claimed a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a request that the host cannot tie to a seat.</para>
    /// <para>When to use: On Ready or un-Ready from a connection that holds no seat.</para>
    /// <para>Expected outcome: The client can claim a seat and send the request again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoSeat,

    /// <summary>The request named a turn that is not the current one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps orders for one turn from counting in another.</para>
    /// <para>When to use: On Ready or un-Ready that names another turn, which can happen when the turn resolves while the request is on its way.</para>
    /// <para>Expected outcome: The client can ignore it and plan from its newest view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StaleTurn,

    /// <summary>The orders failed the host's checks.</summary>
    /// <remarks>
    /// <para>Purpose: Reports orders that <see cref="AgentWars.Core.Orders.OrderGuards"/> refused.</para>
    /// <para>When to use: On Ready with any illegal order.</para>
    /// <para>Expected outcome: None of the new orders count, and orders the seat committed earlier still stand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InvalidOrders,
}
