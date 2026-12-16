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
}
