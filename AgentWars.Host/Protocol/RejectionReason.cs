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
    UnknownSeat,

    /// <summary>The claimed seat is an AI seat.</summary>
    SeatNotHuman,

    /// <summary>Another client holds the claimed seat.</summary>
    SeatTaken,

    /// <summary>The client already holds a seat.</summary>
    AlreadySeated,

    /// <summary>The client asked for something before it claimed a seat.</summary>
    NoSeat,

    /// <summary>The request named a turn that is not the current one.</summary>
    StaleTurn,

    /// <summary>The orders failed the host's checks.</summary>
    InvalidOrders,
}
