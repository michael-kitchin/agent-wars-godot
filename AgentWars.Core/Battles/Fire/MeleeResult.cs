using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Fire;

/// <summary>What the melee of one beat did.</summary>
/// <remarks>
/// <para>Purpose: Ports the result of <c>applyTacticalMeleeAfterSupportOrders</c>: the battle without its casualties, the kill edges, the removed rows, the cells that fought and the dice.</para>
/// <para>When to use: Returned by <see cref="BattleMelee.Run"/>.</para>
/// <para>Expected outcome: With no casualty, the battle is the same object and the lists of losses are empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MeleeResult
{
    /// <summary>The match after the parents with no sub-unit left were deleted.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the roster change of the phase.</para>
    /// <para>When to use: Read by the beat that owns the state.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchState State { get; init; }

    /// <summary>The battle after the casualties left it.</summary>
    /// <remarks>
    /// <para>Purpose: The sub-units that survived the melee.</para>
    /// <para>When to use: Read by the beat that owns the battle.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Battle Battle { get; init; }

    /// <summary>The melee kills, with the cargo of a lost air unit last.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the toasts and the playback.</para>
    /// <para>When to use: Read after the phase.</para>
    /// <para>Expected outcome: One row for each unit removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleKill> Kills { get; init; } = [];

    /// <summary>The sub-units that were removed, as they stood before the phase.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the loss lines and the removal marks.</para>
    /// <para>When to use: Read after the phase.</para>
    /// <para>Expected outcome: The units that fought and lost in order, then the cargo that went down with an air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnit> Removed { get; init; } = [];

    /// <summary>The cells where two or more sides met, in footprint order.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the cells of the fight for the playback.</para>
    /// <para>When to use: Read after the phase.</para>
    /// <para>Expected outcome: A subset of the footprint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> CombatCells { get; init; } = [];

    /// <summary>The cells where a unit fell, in the order the casualties came.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the cells of the losses for the playback.</para>
    /// <para>When to use: Read after the phase.</para>
    /// <para>Expected outcome: Each cell once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> CasualtyCells { get; init; } = [];

    /// <summary>Every melee die, in roll order.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the dice chips of the playback.</para>
    /// <para>When to use: Read after the phase.</para>
    /// <para>Expected outcome: Each die anchored on the cell it was rolled on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DieRoll> Dice { get; init; } = [];

    /// <summary>The strategic units that were deleted because their last sub-unit fell.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the loss notes of the battle.</para>
    /// <para>When to use: Read after the phase.</para>
    /// <para>Expected outcome: Each parent followed by the cargo it carried.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> DestroyedParents { get; init; } = [];

    /// <summary>Gets the steps that sub-units lost in the melee and survived.</summary>
    public ImmutableArray<SubUnitDamage> Damaged { get; init; } = [];
}
