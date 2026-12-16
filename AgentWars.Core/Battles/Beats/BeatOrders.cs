using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Battles.Beats;

/// <summary>An order to march a sub-unit toward a cell.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>MovementOrder</c> of a battle.</para>
/// <para>When to use: In <see cref="BeatOrders.Moves"/>.</para>
/// <para>Expected outcome: A value. The unit's stop is decided when the order is checked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The sub-unit.</param>
/// <param name="To">The cell it is ordered to reach.</param>
public readonly record struct BeatMove(SubUnitId Unit, HexCell To);

/// <summary>An order for a sub-unit to fire on a cell.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>RangedAttackOrder</c> of a battle.</para>
/// <para>When to use: In <see cref="BeatOrders.Ranged"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The shooter.</param>
/// <param name="Target">The cell shot at.</param>
public readonly record struct BeatFire(SubUnitId Unit, HexCell Target);

/// <summary>An order for an air sub-unit to strike a cell.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AirStrikeOrder</c> of a battle.</para>
/// <para>When to use: In <see cref="BeatOrders.Strikes"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air sub-unit.</param>
/// <param name="Target">The cell struck.</param>
/// <param name="TargetType">What the strike aims at.</param>
public readonly record struct BeatStrike(SubUnitId Unit, HexCell Target, StrikeTarget TargetType);

/// <summary>An order for an air sub-unit to drop the infantry it carries.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AirDropOrder</c> of a battle.</para>
/// <para>When to use: In <see cref="BeatOrders.Drops"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air sub-unit.</param>
/// <param name="Target">The cell the cargo lands on.</param>
public readonly record struct BeatDrop(SubUnitId Unit, HexCell Target);

/// <summary>An order for an air sub-unit to fly to another airport of the battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>FerryOrder</c> of a battle.</para>
/// <para>When to use: In <see cref="BeatOrders.Ferries"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air sub-unit.</param>
/// <param name="Destination">The cell with the other airport.</param>
public readonly record struct BeatFerry(SubUnitId Unit, HexCell Destination);

/// <summary>An order for a land sub-unit to board a carrier on its own cell.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>EmbarkOrder</c> of a battle.</para>
/// <para>When to use: In <see cref="BeatOrders.Embarks"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The land sub-unit.</param>
/// <param name="Carrier">The ship or air sub-unit to board.</param>
public readonly record struct BeatEmbark(SubUnitId Unit, SubUnitId Carrier);

/// <summary>Everything one side orders in one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: The port's <c>TacticalOpponentPlanPayload</c>. Every seat uses the same type, human or AI.</para>
/// <para>When to use: When a seat's beat is collected, checked and played.</para>
/// <para>Expected outcome: A value, with empty lists for nothing ordered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Moves">The marches.</param>
/// <param name="Ranged">The ranged attacks.</param>
/// <param name="Strikes">The air strikes.</param>
/// <param name="Drops">The air drops.</param>
/// <param name="Ferries">The ferry flights.</param>
/// <param name="Embarks">The boardings.</param>
/// <param name="ExitBattle">Whether the side leaves the battle at the end of the beat.</param>
public sealed record BeatOrders(
    ImmutableArray<BeatMove> Moves,
    ImmutableArray<BeatFire> Ranged,
    ImmutableArray<BeatStrike> Strikes,
    ImmutableArray<BeatDrop> Drops,
    ImmutableArray<BeatFerry> Ferries,
    ImmutableArray<BeatEmbark> Embarks,
    bool ExitBattle)
{
    /// <summary>Gets the orders of a side that orders nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The start of every beat.</para>
    /// <para>When to use: When a side has given no orders.</para>
    /// <para>Expected outcome: Empty lists and no exit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BeatOrders None { get; } = new([], [], [], [], [], [], false);

    /// <summary>Tells whether the side ordered nothing at all.</summary>
    /// <remarks>
    /// <para>Purpose: A beat with no orders from anyone can end a battle that has gone quiet.</para>
    /// <para>When to use: When the quiet beats of a battle are counted.</para>
    /// <para>Expected outcome: True when every list is empty and the side does not exit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => !ExitBattle && Moves.IsEmpty && Ranged.IsEmpty && Strikes.IsEmpty && Drops.IsEmpty && Ferries.IsEmpty && Embarks.IsEmpty;

    /// <summary>Says whether any list holds an order, not counting the flag to leave.</summary>
    /// <remarks>
    /// <para>Purpose: A draft with only the flag to leave has no orders to apply, but it is a stored decision.</para>
    /// <para>When to use: When a buffered draft is checked.</para>
    /// <para>Expected outcome: True when a list is not empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasAnyOrders => !(Moves.IsEmpty && Ranged.IsEmpty && Strikes.IsEmpty && Drops.IsEmpty && Ferries.IsEmpty && Embarks.IsEmpty);

    /// <summary>Says whether a buffered draft already holds the party's decision.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalDraftAlreadyDecided</c>: orders or a flag to leave end the wait for another consultation.</para>
    /// <para>When to use: After a beat, with the plan that came back.</para>
    /// <para>Expected outcome: False for no draft and for an empty one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draft">The draft, if any.</param>
    public static bool IsDecided(BeatOrders? draft) => draft is not null && (draft.HasAnyOrders || draft.ExitBattle);

    /// <summary>Chooses what to keep of the plan that came back after a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nextTacticalOpponentDraftAfterPostBeatPlan</c>: a decided plan is kept, and otherwise the next consultation must start.</para>
    /// <para>When to use: After a beat, with the plan that came back.</para>
    /// <para>Expected outcome: The kept draft and whether to start the next consultation at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">The plan that came back, if any.</param>
    public static (BeatOrders? Draft, bool StartConsultation) NextDraftAfter(BeatOrders? plan) => IsDecided(plan) ? (plan, false) : (null, true);

    /// <summary>Says whether a consumed draft must be cleared from its buffer.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>committedOpponentTacticalDraftFieldAfterConsume</c>: a draft that a beat applied must not be applied again.</para>
    /// <para>When to use: After a beat that took a buffered draft.</para>
    /// <para>Expected outcome: True when the beat was handed a draft.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hadIncomingDraft">Whether the beat was handed a draft.</param>
    public static bool ClearsBufferAfterConsume(bool hadIncomingDraft) => hadIncomingDraft;
}
