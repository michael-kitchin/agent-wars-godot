using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Consultations;

namespace AgentWars.Core.Commanders;

/// <summary>What one commander's consultation of a battle beat gave.</summary>
/// <remarks>
/// <para>Purpose: Carries the orders of the beat and the memory the consultation wrote, to the host that runs the battle.</para>
/// <para>When to use: Returned by <see cref="IBattleCommander.PlanBeatAsync"/>, once for each consulted seat and beat.</para>
/// <para>Expected outcome: Orders for a finished or out-of-rounds consultation, and none for a failed or canceled one. The planning holds the seat's memory, with the beat's strategy, broadcast and callbacks, and is null when no model was asked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Orders">The beat's orders, or null when the consultation gave none.</param>
/// <param name="Planning">What the consultation changed in the seat's part of the match, or null when no model was asked.</param>
public sealed record BattleModelPlan(BeatOrders? Orders, SeatPlanning? Planning)
{
    /// <summary>How the consultation ended.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host tell a failure from a commander with nothing to order.</para>
    /// <para>When to use: Read by the host after the consultation.</para>
    /// <para>Expected outcome: The outcome of the consultation, or finished when no model was asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultOutcomeKind Outcome { get; init; } = ConsultOutcomeKind.Finished;

    /// <summary>The strategy text the commander wrote for the beat, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The reference forwards the strategy of a battle consultation to the screen with the beat's plan.</para>
    /// <para>When to use: Read by the host when it reports the consultation.</para>
    /// <para>Expected outcome: The strategy of a finished consultation, and null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Strategy { get; init; }

    /// <summary>How many tool calls of each group the consultation made.</summary>
    /// <remarks>
    /// <para>Purpose: The reference forwards the counts with the beat's plan.</para>
    /// <para>When to use: Read by the host when it reports the consultation.</para>
    /// <para>Expected outcome: One count for each tool group, empty when no model was asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public System.Collections.Immutable.ImmutableDictionary<string, int> ToolCounts { get; init; } = System.Collections.Immutable.ImmutableDictionary<string, int>.Empty;

    /// <summary>The reason that no model was asked, or null when one was.</summary>
    /// <remarks>
    /// <para>Purpose: The reference answers a seat with no unit that can act with a success and the absence reason <c>no_units_in_battle</c>.</para>
    /// <para>When to use: Read by the host when it shows the commander's status.</para>
    /// <para>Expected outcome: <c>no_units_in_battle</c>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AbsenceReason { get; init; }

    /// <summary>Whether the seat has units in the battle, and they are all missiles.</summary>
    /// <remarks>
    /// <para>Purpose: The activity log says that only missiles remain, instead of that no units remain.</para>
    /// <para>When to use: Read by the host with <see cref="AbsenceReason"/>.</para>
    /// <para>Expected outcome: True for a seat with missiles only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OnlyMissilesRemain { get; init; }

    /// <summary>The reference's absence reason of a seat with no unit that can act in a battle.</summary>
    public const string NoUnitsInBattle = "no_units_in_battle";

    /// <summary>The activity-log line of a seat that has only missiles in a battle.</summary>
    public const string OnlyMissilesText = "Only missiles remain in this battle; they cannot act.";

    /// <summary>The activity-log line of a seat that has no unit in a battle.</summary>
    public const string NoUnitsText = "No units remain in this battle.";
}
