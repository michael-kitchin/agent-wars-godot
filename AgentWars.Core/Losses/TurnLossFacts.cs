using System.Collections.Generic;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>The facts of one turn that explain its losses.</summary>
/// <remarks>
/// <para>Purpose: Collects what the reference passes to its strategic loss note: kills, removed units, air and missile attacks, control changes and the units before and after.</para>
/// <para>When to use: Built once for each turn that a commander's notes are written for.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record TurnLossFacts
{
    /// <summary>Every kill of the turn: ranged first, then melee.</summary>
    /// <remarks>
    /// <para>Purpose: Every kill of the turn: ranged first, then melee.</para>
    /// <para>When to use: All kill edges, so melee losses are found too.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<KillEdge> Kills { get; init; } = [];

    /// <summary>The kills by direct fire.</summary>
    /// <remarks>
    /// <para>Purpose: The kills by direct fire.</para>
    /// <para>When to use: Marks a loss as ranged.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<KillEdge> DirectKills { get; init; } = [];

    /// <summary>The kills by return fire.</summary>
    /// <remarks>
    /// <para>Purpose: The kills by return fire.</para>
    /// <para>When to use: Marks a loss as return fire.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<KillEdge> ReturnKills { get; init; } = [];

    /// <summary>Every unit lost, in the order of the turn, with cargo lost in an air drop added.</summary>
    /// <remarks>
    /// <para>Purpose: Every unit lost, in the order of the turn, with cargo lost in an air drop added.</para>
    /// <para>When to use: The list the notes are built from.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RemovedUnit> Removed { get; init; } = [];

    /// <summary>The units lost to missiles.</summary>
    /// <remarks>
    /// <para>Purpose: The units lost to missiles.</para>
    /// <para>When to use: Marks a loss as a missile strike.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RemovedUnit> MissileRemoved { get; init; } = [];

    /// <summary>The units lost in air strikes, and the carriers lost on a drop.</summary>
    /// <remarks>
    /// <para>Purpose: The units lost in air strikes, and the carriers lost on a drop.</para>
    /// <para>When to use: Marks a loss as an air strike or, for a striker, return fire.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RemovedUnit> AirStrikeRemoved { get; init; } = [];

    /// <summary>The carriers lost on an air drop.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts a carrier that did not return from a drop as an air strike loss.</para>
    /// <para>When to use: By the loss groups, which sort a lost carrier as a flight that did not return.</para>
    /// <para>Expected outcome: The list, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RemovedUnit> DropCarriers { get; init; } = [];

    /// <summary>The air strikes flown.</summary>
    /// <remarks>
    /// <para>Purpose: The air strikes flown.</para>
    /// <para>When to use: Blames strikers for what they hit.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StrikeMove> StrikeMoves { get; init; } = [];

    /// <summary>The air drops flown.</summary>
    /// <remarks>
    /// <para>Purpose: The air drops flown.</para>
    /// <para>When to use: Finds the defenders of a drop hex.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StrikeMove> DropMoves { get; init; } = [];

    /// <summary>The missiles launched.</summary>
    /// <remarks>
    /// <para>Purpose: The missiles launched.</para>
    /// <para>When to use: Blames a missile for air units it destroyed.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<LaunchFact> Launches { get; init; } = [];

    /// <summary>The infrastructure destroyed by air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: The infrastructure destroyed by air strikes.</para>
    /// <para>When to use: Tells that an airport was bombed.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<InfrastructureEvent> StrikeInfrastructure { get; init; } = [];

    /// <summary>The infrastructure destroyed by missiles.</summary>
    /// <remarks>
    /// <para>Purpose: The infrastructure destroyed by missiles.</para>
    /// <para>When to use: Tells that an airport was hit by a missile.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<InfrastructureEvent> MissileInfrastructure { get; init; } = [];

    /// <summary>The hexes that changed controller.</summary>
    /// <remarks>
    /// <para>Purpose: The hexes that changed controller.</para>
    /// <para>When to use: Blames the new controller for a lost air base.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ControlTransition> Transitions { get; init; } = [];

    /// <summary>All units when the turn began.</summary>
    /// <remarks>
    /// <para>Purpose: All units when the turn began.</para>
    /// <para>When to use: The owners and types of units, and who stood on a hex.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> UnitsBefore { get; init; } = [];

    /// <summary>All units after movement.</summary>
    /// <remarks>
    /// <para>Purpose: All units after movement.</para>
    /// <para>When to use: The owners and types of units that moved.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> UnitsAfter { get; init; } = [];

    /// <summary>The air units lost because their base was gone.</summary>
    /// <remarks>
    /// <para>Purpose: The air units lost because their base was gone.</para>
    /// <para>When to use: Gives their loss a cause.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<UnitId> BaseLoss { get; init; } = ImmutableHashSet<UnitId>.Empty;

    /// <summary>The controller of each hex before control was settled, for the hexes that air units attacked.</summary>
    /// <remarks>
    /// <para>Purpose: The controller of each hex before control was settled, for the hexes that air units attacked.</para>
    /// <para>When to use: Names the defender of a hex nobody stood on.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<HexCell, Owner> ControllerBefore { get; init; } = System.Collections.Frozen.FrozenDictionary<HexCell, Owner>.Empty;

    /// <summary>The carrier of each unit that was lost with its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The carrier of each unit that was lost with its carrier.</para>
    /// <para>When to use: Blames a carrier's killers for its cargo.</para>
    /// <para>Expected outcome: The list or map, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<UnitId, UnitId> CarrierByCargo { get; init; } = System.Collections.Frozen.FrozenDictionary<UnitId, UnitId>.Empty;

    /// <summary>The labels of the units that took part in a kill.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names these units by their display order, and every other unit by the number in its ID.</para>
    /// <para>When to use: By the loss groups, to name a lost unit.</para>
    /// <para>Expected outcome: A label for each victim and killer of a kill edge, empty when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<UnitId, string> Labels { get; init; } = System.Collections.Frozen.FrozenDictionary<UnitId, string>.Empty;
}
