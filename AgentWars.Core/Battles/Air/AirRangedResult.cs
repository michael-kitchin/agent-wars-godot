using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>The orders of one air and ranged phase.</summary>
/// <remarks>
/// <para>Purpose: Groups the three lists the reference passes to <c>applyTacticalAirStrikeThenRangedPhaseOnBattle</c>.</para>
/// <para>When to use: When a beat or a projection runs the phase.</para>
/// <para>Expected outcome: Lists in the order the sides gave them, the first side's orders first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Strikes">The air strikes.</param>
/// <param name="Ranged">The ranged attacks.</param>
/// <param name="Drops">The air drops.</param>
public sealed record AirRangedOrders(ImmutableArray<BeatStrike> Strikes, ImmutableArray<BeatFire> Ranged, ImmutableArray<BeatDrop> Drops)
{
    /// <summary>Gets orders with nothing in them.</summary>
    /// <remarks>
    /// <para>Purpose: A phase with no orders still runs the sweep of fortification reports and parent syncing.</para>
    /// <para>When to use: When a side gave no air or ranged orders.</para>
    /// <para>Expected outcome: Three empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static AirRangedOrders None { get; } = new([], [], []);
}

/// <summary>One air strike as the playback draws it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AirStrikeAnimationMove</c>.</para>
/// <para>When to use: In <see cref="AirRangedResult.StrikeMoves"/>.</para>
/// <para>Expected outcome: One row for each strike that was tried.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The striking sub-unit.</param>
/// <param name="Owner">The side of the striker.</param>
/// <param name="Type">The type of the striker.</param>
/// <param name="From">Where the striker took off.</param>
/// <param name="Target">The cell it struck.</param>
/// <param name="ReturnsToBase">Whether the striker is still alive to fly home.</param>
public sealed record AirStrikeMove(SubUnitId Unit, Owner Owner, UnitType Type, HexCell From, HexCell Target, bool ReturnsToBase);

/// <summary>What the air and ranged phase of a beat did.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalAirRangedPhaseAccum</c> with the state that the reference keeps in its database.</para>
/// <para>When to use: As the result of <see cref="AirRangedPhase.Run"/>.</para>
/// <para>Expected outcome: The state and the battle after the phase, and the ledgers the toast, the notes and the playback read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record AirRangedResult
{
    /// <summary>The match state after the phase.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble, fortifications, based aircraft and the roster live here.</para>
    /// <para>When to use: Carried into the rest of the beat.</para>
    /// <para>Expected outcome: The state with eliminated parents already removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchState State { get; init; }

    /// <summary>The battle after the phase.</summary>
    /// <remarks>
    /// <para>Purpose: The sub-units that survived, and the terrain flags when the phase changed them.</para>
    /// <para>When to use: Carried into the rest of the beat.</para>
    /// <para>Expected outcome: The fortification owners are as before the phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Battle Battle { get; init; }

    /// <summary>The kills of direct fire.</summary>
    /// <remarks>
    /// <para>Purpose: Attributes ranged casualties.</para>
    /// <para>When to use: By the toast and the playback.</para>
    /// <para>Expected outcome: In the order of the engagements, cargo kills after each engagement's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleKill> KillsByDirectFire { get; init; } = [];

    /// <summary>The kills of air strikes and of infrastructure counter-fire.</summary>
    /// <remarks>
    /// <para>Purpose: Attributes air casualties.</para>
    /// <para>When to use: By the toast and the playback.</para>
    /// <para>Expected outcome: A counter-fire kill has no killer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleKill> KillsByAirStrike { get; init; } = [];

    /// <summary>The kills of return fire and anti-air.</summary>
    /// <remarks>
    /// <para>Purpose: Attributes the losses of strikers, droppers and attackers.</para>
    /// <para>When to use: By the toast and the playback.</para>
    /// <para>Expected outcome: Anti-air kills first, then drop kills, then return fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleKill> KillsByReturnFire { get; init; } = [];

    /// <summary>Every sub-unit lost in the phase.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the loss lines.</para>
    /// <para>When to use: By the toast and the playback.</para>
    /// <para>Expected outcome: Air-phase losses first, then ranged losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnit> Removed { get; init; } = [];

    /// <summary>The sub-units lost before the ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: The playback shows air losses before the ranged exchange.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: The first rows of <see cref="Removed"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnit> AirPhaseRemoved { get; init; } = [];

    /// <summary>The infrastructure that was destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the toast and the notes.</para>
    /// <para>When to use: By the report of the beat.</para>
    /// <para>Expected outcome: One row for each destruction that changed the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<InfrastructureEvent> Infrastructure { get; init; } = [];

    /// <summary>The cells where a fortification soaked a hit.</summary>
    /// <remarks>
    /// <para>Purpose: The report of the beat names them.</para>
    /// <para>When to use: Copy onto the outcome of a beat.</para>
    /// <para>Expected outcome: One report for each cell, in cell order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<FortificationReport> Fortifications { get; init; } = [];

    /// <summary>How many air strikes were tried.</summary>
    /// <remarks>
    /// <para>Purpose: The beat's activity count.</para>
    /// <para>When to use: By the quiet-beat check and the toast.</para>
    /// <para>Expected outcome: Strikes on units and on infrastructure by an air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int AirStrikeAttempts { get; init; }

    /// <summary>The strikes as the playback draws them.</summary>
    /// <remarks>
    /// <para>Purpose: Outbound and return glides.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: One row for each recorded strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirStrikeMove> StrikeMoves { get; init; } = [];

    /// <summary>The drops as the playback draws them.</summary>
    /// <remarks>
    /// <para>Purpose: The air unit flies out and back, the infantry only out.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: One row for each drop that resolved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirDropMove> DropMoves { get; init; } = [];

    /// <summary>The cells the strikes aimed at.</summary>
    /// <remarks>
    /// <para>Purpose: Air lightning in the playback.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: Each cell once, in the order of first strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> StrikeCells { get; init; } = [];

    /// <summary>The cells where the air phase lost a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Casualty pulses in the playback.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: Each cell once, in the order of first loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> AirCasualtyCells { get; init; } = [];

    /// <summary>The connectors of the ranged exchange.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged lightning in the playback.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: One line for each pair of cells, covering every submitted order and the return fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ShotLine> ShotLines { get; init; } = [];

    /// <summary>The dice of strikes, anti-air and counter-fire.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips in the playback.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: In roll order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DieRoll> AirDice { get; init; } = [];

    /// <summary>The dice of ranged fire, return fire and shots at infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Dice chips in the playback.</para>
    /// <para>When to use: By the playback.</para>
    /// <para>Expected outcome: In roll order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DieRoll> RangedDice { get; init; } = [];

    /// <summary>The strategic units deleted because no sub-unit of theirs was left.</summary>
    /// <remarks>
    /// <para>Purpose: The loss notes of the battle name them.</para>
    /// <para>When to use: By the end of the battle and the notes.</para>
    /// <para>Expected outcome: Each parent followed by the cargo it carried.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> DestroyedParents { get; init; } = [];

    /// <summary>Gets the steps that sub-units lost to strikes, drops and ranged fire and survived.</summary>
    public ImmutableArray<SubUnitDamage> Damaged { get; init; } = [];
}
