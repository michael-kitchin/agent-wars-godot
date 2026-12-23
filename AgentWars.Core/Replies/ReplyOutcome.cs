using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>What a final reply came to: the orders and everything the next consultation and the log say about them.</summary>
/// <remarks>
/// <para>Purpose: Ports the success result of <c>applyParsedRequestOrders</c>. It never changes.</para>
/// <para>When to use: Returned by <see cref="ReplyOrders.Build"/>.</para>
/// <para>Expected outcome: The orders that passed, in the order the host plays them, and the reasons for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplyOutcome
{
    /// <summary>The orders that passed their checks.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the orders that passed their checks.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OrderSet Orders { get; init; }

    /// <summary>The strategy text of the reply.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the strategy text of the reply.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Strategy { get; init; }

    /// <summary>The broadcast of the reply.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the broadcast of the reply.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Propaganda { get; init; }

    /// <summary>Every reason a part of the reply was left out, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies every reason a part of the reply was left out, in order.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> DropReasons { get; init; }

    /// <summary>The moves that were left out because the unit stood where it was sent.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the moves that were left out because the unit stood where it was sent.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> HeldReasons { get; init; }

    /// <summary>The units whose move was longer than one turn and became a march.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the units whose move was longer than one turn and became a march.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> ConvertedToMarch { get; init; }

    /// <summary>The attacks the engine chose for the seat, kept if the plan is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the attacks the engine chose for the seat, kept if the plan is stored.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<PlannedAttack> AttackPicks { get; init; }

    /// <summary>The event subscriptions the reply stored.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the event subscriptions the reply stored.</para>
    /// <para>When to use: Set it when a <see cref="ReplyOutcome"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StoredSubscriptions { get; init; }

    /// <summary>The orders of the beat, when the reply belongs to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's rows name sub-units and tactical cells, which the strategic order set cannot hold.</para>
    /// <para>When to use: Read for a battle consultation, where <see cref="Orders"/> is empty.</para>
    /// <para>Expected outcome: Null for a strategic reply. For a battle, the rows that passed their checks, with the exit flag the reply asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatOrders? BattleOrders { get; init; }
}
