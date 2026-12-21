using System.Collections.Immutable;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;

namespace AgentWars.Core.State;

/// <summary>The plans that the AI sides made for a turn that opened with a battle, as the match file keeps them.</summary>
/// <remarks>
/// <para>Purpose: While a battle that opens a turn is fought, the live state already holds the hires, builds and memory of the sides that planned, but their moves and attacks live only in the session. The file keeps the moves and attacks here, so that a load does not ask those sides again and apply the same hires twice.</para>
/// <para>When to use: Set by the host's keeper just before a write, and read by a load. It is null in a match that is being played.</para>
/// <para>Expected outcome: Null for a turn that opened with no battle. An empty list while the sides still plan, with the state from before they planned.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The open turn. A plan for any other turn is ignored by a load.</param>
/// <param name="Seats">The seats whose plan the written state already holds, in seat order.</param>
public sealed record TurnPlans(int Turn, ImmutableArray<SeatTurnPlan> Seats);

/// <summary>One AI seat's plan for a turn that opened with a battle.</summary>
/// <remarks>
/// <para>Purpose: Brings back what the live state does not hold: the orders that the seat will play when the turn resolves.</para>
/// <para>When to use: As an entry of <see cref="TurnPlans.Seats"/>.</para>
/// <para>Expected outcome: A model-led seat's orders, or null when the model gave none. A built-in commander's orders otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Model">True when a model planned it, false for the built-in commander.</param>
/// <param name="Standing">True when the seat has only its standing orders, because planning was off or stopped, so Start may ask it again.</param>
/// <param name="Orders">The seat's orders, or null when a model gave none and the turn plays standing orders.</param>
public sealed record SeatTurnPlan(SeatId Seat, bool Model, bool Standing, OrderSet? Orders);
