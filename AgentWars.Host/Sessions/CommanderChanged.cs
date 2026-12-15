using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions;

/// <summary>A seat's model, key, effort or provider changed.</summary>
/// <remarks>
/// <para>Purpose: Ends the seat's consultation and starts it again with the new setup, when planning is on.</para>
/// <para>When to use: Posted by the controls of the commanders.</para>
/// <para>Expected outcome: Ignored for a seat that is out, a human seat, or a change that is the same as the setup the seat has.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The AI seat.</param>
/// <param name="Setup">Its new setup.</param>
internal sealed record CommanderChanged(SeatId Seat, CommanderSetup Setup) : CommanderCommand;
