using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Turns the rows of a final reply into the orders a seat plays.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic part of <c>applyParsedRequestOrders</c>: the standing orders' own moves and attacks, the last of two rows for a unit, the checks that give each refusal its reason, the long moves that become marches, the defend posts that move with their unit, and the marks that say the commander was consulted.</para>
/// <para>When to use: Once for each final reply of a strategic consultation, after <see cref="ReplyApplication.ApplyRows"/> and <see cref="ReplyApplication.ApplyChoices"/>. A reply in a battle is handed to <c>BattleReplyOrders</c>.</para>
/// <para>Expected outcome: A <see cref="ReplyOutcome"/>. The workspace holds every change the reply made to the seat's own part of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplyOrders
{
    /// <summary>Builds the outcome of a final reply.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the steps in the reference's order, because a reason can depend on an earlier step and the reasons are listed in the order they arose.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: The orders that passed and the reasons for the rest.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing, and an invalid operation exception when the gates say a battle and the workspace holds none.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="reply">The final reply as read.</param>
    /// <param name="effects">What applying its rows gave.</param>
    /// <param name="choices">What applying its choices gave.</param>
    /// <param name="gates">Which parts the consultation may apply.</param>
    public static ReplyOutcome Build(ConsultWorkspace workspace, ParsedReply reply, ReplyRowEffects effects, ReplyChoices choices, ReplyGates gates)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(reply);
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(gates);
        if (gates.Tactical)
        {
            return BattleReplyOrders.Build(workspace, reply, effects, choices, gates);
        }

        var run = new ReplyOrderRun(workspace, reply, effects, gates);
        List<string> reasons = [.. choices.DropReasons];
        run.GenerateStanding();
        run.Missiles(reasons);
        run.Duplicates(reasons);
        run.Merge();
        run.CheckMoves(reasons);
        run.AfterMoves();
        run.CheckRanged(reasons);
        run.Ferries(reasons);
        reasons.AddRange(ReplyApplication.ApplyMemoryAndTarget(workspace, reply, gates));
        ReplyApplication.MarkDone(workspace, reply, gates.SeenMessageIds);
        run.AirDrops(reasons);
        return run.Outcome(reasons, choices.StoredSubscriptions);
    }

    /// <summary>Keeps the attacks the engine chose for the seat, once its plan is stored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>storeConsultedPlan</c> and <c>commitPlanAttackPicks</c>. The picks say which attacks are the engine's, so a change of spared sides can find them later.</para>
    /// <para>When to use: After a consultation that succeeded and whose plan the host kept.</para>
    /// <para>Expected outcome: The seat's planned attacks in the workspace are the outcome's picks.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="outcome">The outcome of the reply.</param>
    public static void StoreConsultedPlan(ConsultWorkspace workspace, ReplyOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(outcome);
        workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { PlannedAttacks = outcome.AttackPicks } }));
    }
}
