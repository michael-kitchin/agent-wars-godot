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
/// <param name="Orders">The orders that passed their checks.</param>
/// <param name="Strategy">The strategy text of the reply.</param>
/// <param name="Propaganda">The broadcast of the reply.</param>
/// <param name="DropReasons">Every reason a part of the reply was left out, in order.</param>
/// <param name="HeldReasons">The moves that were left out because the unit stood where it was sent.</param>
/// <param name="ConvertedToMarch">The units whose move was longer than one turn and became a march.</param>
/// <param name="AttackPicks">The attacks the engine chose for the seat, kept if the plan is stored.</param>
/// <param name="StoredSubscriptions">The event subscriptions the reply stored.</param>
public sealed record ReplyOutcome(
    OrderSet Orders,
    string Strategy,
    string Propaganda,
    ImmutableArray<string> DropReasons,
    ImmutableArray<string> HeldReasons,
    ImmutableArray<UnitId> ConvertedToMarch,
    ImmutableArray<PlannedAttack> AttackPicks,
    int StoredSubscriptions)
{
    /// <summary>The orders of the beat, when the reply belongs to a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's rows name sub-units and tactical cells, which the strategic order set cannot hold.</para>
    /// <para>When to use: Read for a battle consultation, where <see cref="Orders"/> is empty.</para>
    /// <para>Expected outcome: Null for a strategic reply. For a battle, the rows that passed their checks, with the exit flag the reply asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatOrders? BattleOrders { get; init; }
}
