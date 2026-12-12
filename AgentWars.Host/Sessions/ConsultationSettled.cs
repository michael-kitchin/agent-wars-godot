using AgentWars.Core.Commanders;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>An AI seat's consultation finished.</summary>
/// <remarks>
/// <para>Purpose: Brings the commander's plan, or an empty one after a timeout or failure, into the loop.</para>
/// <para>When to use: Posted when a consultation settles.</para>
/// <para>Expected outcome: The seat's plan is applied for the turn it was asked for, if that turn is still open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The AI seat.</param>
/// <param name="TurnNumber">The turn the seat was consulted for.</param>
/// <param name="Plan">The plan, possibly empty.</param>
internal sealed record ConsultationSettled(SeatId Seat, int TurnNumber, CommanderPlan Plan) : SessionEvent;
