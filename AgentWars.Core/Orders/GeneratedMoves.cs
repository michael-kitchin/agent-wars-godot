using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>The moves that standing orders give for a turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the moves and the state with the orders that followed them.</para>
/// <para>When to use: As the result of StandingOrderMoves.Generate.</para>
/// <para>Expected outcome: The moves in text order of unit ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state with the orders changed.</param>
/// <param name="Moves">The moves, one for each unit that moves.</param>
public sealed record GeneratedMoves(MatchState State, ImmutableArray<UnitMove> Moves);
