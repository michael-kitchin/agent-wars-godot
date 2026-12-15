using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>Asks the session to stop one commander's consultation.</summary>
/// <remarks>
/// <para>Purpose: Cancelling changes what the match waits for, so it goes through the session loop like every other change.</para>
/// <para>When to use: By the client's Stop of one commander, through <see cref="HostSession.CancelCommanderAsync"/>.</para>
/// <para>Expected outcome: The seat's running attempt ends and its standing orders run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat whose commander stops.</param>
internal sealed record CommanderCancelRequested(SeatId Seat) : SessionEvent;
