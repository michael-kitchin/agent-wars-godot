using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>The host's switch for waiting for one seat's player.</summary>
/// <remarks>
/// <para>Purpose: Lets the person in control decide before or after a drop that the match waits for this player, under either option for what a drop does.</para>
/// <para>When to use: By the person in control, for the switch of a seat on the Players tab.</para>
/// <para>Expected outcome: On, the match pauses while the seat's player is away. Off, the seat plays its standing orders while its player is away. The switch stays until it is changed, also when the player returns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The human seat.</param>
/// <param name="Wait">Whether to wait for the player.</param>
public sealed record WaitForPlayerRequest(SeatId Seat, bool Wait) : ClientMessage;
