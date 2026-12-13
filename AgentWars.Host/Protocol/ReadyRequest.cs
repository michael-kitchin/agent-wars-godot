using System.Collections.Immutable;
using AgentWars.Core.Orders;

namespace AgentWars.Host.Protocol;

/// <summary>Marks the seat Ready and sends its explicit orders in the same message.</summary>
/// <remarks>
/// <para>Purpose: Commits the seat's orders for the turn. Sending it again replaces them. Edits to orders, queues and hires are sent earlier as <see cref="EditRequest"/> messages.</para>
/// <para>When to use: When the player is done planning the named turn.</para>
/// <para>Expected outcome: A new view showing the seat as Ready, or a rejection that names the first bad order and leaves everything as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the orders are for.</param>
/// <param name="Orders">The explicit orders, at most one of a kind for each unit, possibly none.</param>
public sealed record ReadyRequest(int TurnNumber, OrderSet Orders) : ClientMessage;
