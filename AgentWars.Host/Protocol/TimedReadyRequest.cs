using AgentWars.Core.Orders;

namespace AgentWars.Host.Protocol;

/// <summary>Sends the draft orders of a seat after the host asked for them because time ran out.</summary>
/// <remarks>
/// <para>Purpose: Commits the seat's orders for the turn without the player pressing Ready. The host keeps the legal orders and drops the others.</para>
/// <para>When to use: Only as the answer to a <see cref="SendNow"/> for a turn.</para>
/// <para>Expected outcome: The seat is Ready with the legal part of the orders, and an <see cref="OrdersDropped"/> names what was dropped. A message that was not asked for, or that comes for another turn, is rejected as stale.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn that the orders are for.</param>
/// <param name="Orders">The draft orders.</param>
public sealed record TimedReadyRequest(int TurnNumber, OrderSet Orders) : ClientMessage;
