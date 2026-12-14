using AgentWars.Core.Consultations;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Commanders;

/// <summary>What a model-led commander gives back.</summary>
/// <remarks>
/// <para>Purpose: Separates the orders from the seat's own changes. The orders are the complete set of the reply, or null when the seat was not consulted or the consultation failed, so the turn plays its standing orders and automatic attacks.</para>
/// <para>When to use: Returned by <see cref="IModelCommander"/> and by the pool.</para>
/// <para>Expected outcome: An immutable record. What a tool changed survives a failure.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Orders">The orders, or null when there are none.</param>
/// <param name="Planning">The seat's own part of the consultation's state.</param>
public sealed record ModelPlan(OrderSet? Orders, SeatPlanning Planning);
