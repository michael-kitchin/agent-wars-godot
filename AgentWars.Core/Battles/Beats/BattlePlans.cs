using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The beat plans that the commanders of open battles have buffered.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalDraftStore</c>: a battle consultation must not write strategic pending orders, so the orders of a commander wait here until a beat commit takes them. In a battle between computer-led sides this is where both sides' orders come from.</para>
/// <para>When to use: The host's battle runner holds one value for the match, stores each plan a consultation gave, takes the plans at the commit of a beat and lists them for a recording. Nothing about it is static, because several matches can share a process.</para>
/// <para>Expected outcome: An immutable value. A plan is kept for one seat and one battle, and taking removes it while listing never does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattlePlans
{
    /// <summary>The plans, by battle and seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's map keyed by seat and battle.</para>
    /// <para>When to use: Read by the members of this type.</para>
    /// <para>Expected outcome: At most one plan for each pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableSortedDictionary<(string Battle, int Seat), BeatOrders> Plans { get; init; } = ImmutableSortedDictionary<(string Battle, int Seat), BeatOrders>.Empty;

    /// <summary>A store that holds no plan.</summary>
    /// <remarks>
    /// <para>Purpose: The start of every match.</para>
    /// <para>When to use: When a battle runner is made.</para>
    /// <para>Expected outcome: A value that lists nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BattlePlans Empty { get; } = new();

    /// <summary>Whether the store holds no plan at all.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller check that a battle's end left nothing behind.</para>
    /// <para>When to use: After a battle ends.</para>
    /// <para>Expected outcome: True for <see cref="Empty"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Plans.IsEmpty;

    /// <summary>Keeps a plan for one seat in one battle, replacing the one it had.</summary>
    /// <remarks>
    /// <para>Purpose: The commander pool's write.</para>
    /// <para>When to use: When a consultation of the seat gave its plan.</para>
    /// <para>Expected outcome: A store that holds the plan for the pair.</para>
    /// <para>Exceptions: An argument null exception when the plan is missing.</para>
    /// </remarks>
    /// <param name="battle">The battle the plan is for.</param>
    /// <param name="seat">The seat that made it.</param>
    /// <param name="plan">The plan.</param>
    public BattlePlans Store(BattleId battle, SeatId seat, BeatOrders plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return this with { Plans = Plans.SetItem(KeyOf(battle, seat), plan) };
    }

    /// <summary>Removes and returns the plan of one seat in one battle.</summary>
    /// <remarks>
    /// <para>Purpose: A beat's Ready consumes the buffered plan once.</para>
    /// <para>When to use: When a beat commit has no draft of its own.</para>
    /// <para>Expected outcome: The plan and the store without it, or null and the same store when the pair has none. A second take finds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="seat">The seat.</param>
    public (BeatOrders? Plan, BattlePlans Remaining) Take(BattleId battle, SeatId seat) =>
        Plans.TryGetValue(KeyOf(battle, seat), out BeatOrders? plan) ? (plan, this with { Plans = Plans.Remove(KeyOf(battle, seat)) }) : (null, this);

    /// <summary>Lists the plans of one battle without removing them.</summary>
    /// <remarks>
    /// <para>Purpose: A recording needs the commanders' orders as they stood before the commit consumed them.</para>
    /// <para>When to use: Before a beat commit, in a full-detail recording.</para>
    /// <para>Expected outcome: One entry for each seat that has a plan for this battle, in seat order. Another battle's plans are not listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    public ImmutableArray<(SeatId Seat, BeatOrders Plan)> List(BattleId battle) =>
        [.. Plans.Where(pair => string.Equals(pair.Key.Battle, battle.Value, StringComparison.Ordinal)).Select(pair => (new SeatId(pair.Key.Seat), pair.Value))];

    /// <summary>Makes the key of a plan.</summary>
    /// <remarks>
    /// <para>Purpose: One plan is kept for each seat and battle.</para>
    /// <para>When to use: By the members of this type.</para>
    /// <para>Expected outcome: A key that sorts by battle text and then by seat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="seat">The seat.</param>
    private static (string Battle, int Seat) KeyOf(BattleId battle, SeatId seat) => (battle.Value, seat.Number);
}
