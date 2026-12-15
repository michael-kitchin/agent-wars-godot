using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions;

/// <summary>A seat's doctrine or nickname changed.</summary>
/// <remarks>
/// <para>Purpose: Both live in the match state, so they change on the session loop. Neither ends a consultation, and a doctrine counts from the next one.</para>
/// <para>When to use: Posted by the controls of the commanders.</para>
/// <para>Expected outcome: Ignored for a human seat or a seat that is out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The AI seat.</param>
/// <param name="Doctrine">The doctrine, or null to keep the seat's own.</param>
/// <param name="Nickname">The nickname as typed. The same cleaning as at the start applies.</param>
internal sealed record CommanderDescribed(SeatId Seat, SeatDoctrine? Doctrine, string? Nickname) : CommanderCommand;
