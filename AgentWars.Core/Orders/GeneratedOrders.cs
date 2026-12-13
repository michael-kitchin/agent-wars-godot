using AgentWars.Core.State;

namespace AgentWars.Core.Orders;

/// <summary>The orders that standing orders give for a turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the moves, ranged attacks and air strikes, and the state with the standing orders that followed them.</para>
/// <para>When to use: As the result of <see cref="StandingOrderActions.Generate"/>.</para>
/// <para>Expected outcome: Each list is in text order of unit ID. Only moves, ranged attacks and strikes are ever filled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state with the standing orders changed.</param>
/// <param name="Orders">The generated orders.</param>
public sealed record GeneratedOrders(MatchState State, OrderSet Orders);
