using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Air;

/// <summary>Infrastructure that a strike or a shot destroyed in a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>InfrastructureDestroyedEvent</c>. The beat's playback and report read it.</para>
/// <para>When to use: Whenever a cell is rubbled or an airport's air units are lost.</para>
/// <para>Expected outcome: Written only when something changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The enclosing strategic hex.</param>
/// <param name="Type">The kind of infrastructure that was hit.</param>
/// <param name="ChangedRubbleCount">The number of cells that turned to rubble.</param>
/// <param name="DestroyedAirUnits">The number of air units that were based at the hex and lost with their airport.</param>
public sealed record InfrastructureEvent(HexCell Hex, StrikeTarget Type, int ChangedRubbleCount, int DestroyedAirUnits);

/// <summary>What a destruction did to the match state.</summary>
/// <remarks>
/// <para>Purpose: The reference's result of <c>applyInfrastructureDestructionEffects</c> and of the ranged rubble.</para>
/// <para>When to use: After a hit on infrastructure.</para>
/// <para>Expected outcome: The state with its rubble, fortifications, units and build queues changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match state after the hit.</param>
/// <param name="Rubbled">The number of cells that turned to rubble.</param>
/// <param name="Stripped">The number of fortifications that were stripped instead.</param>
/// <param name="AirUnits">The air units at the hex that were destroyed, in unit order.</param>
public sealed record DestructionOutcome(MatchState State, int Rubbled, int Stripped, ImmutableArray<MatchUnit> AirUnits);
