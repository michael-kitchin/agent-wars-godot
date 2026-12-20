using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Saving;

/// <summary>Reads the AI sides' plans of the open turn from the places that hold them, and puts them back after a load.</summary>
/// <remarks>
/// <para>Purpose: The plans live in three places: the commitments (a built-in seat's orders), the hosted match (a led seat's orders) and the consultations (which seat holds only standing orders). The match file keeps them while a battle opens the turn.</para>
/// <para>When to use: One for each session. The keeper asks it when it writes, and the turn cycle asks it when a load begins the consultations.</para>
/// <para>Expected outcome: A seat is listed exactly when the state that is written already holds that seat's plan.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="opening">The opening of the turn.</param>
/// <param name="consultations">The AI consultations.</param>
/// <param name="commitments">Gives the commitments of the turn, which a new turn replaces.</param>
internal sealed class TurnPlansSource(HostedMatch match, TurnOpening opening, AiConsultations consultations, Func<TurnCommitments> commitments)
{
    /// <summary>Gets whether the turn opened with a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Only such a turn writes the key.</para>
    /// <para>When to use: By the keeper.</para>
    /// <para>Expected outcome: True from the resolution of such a turn until the next one or a battle from planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OpenedWithBattle => opening.OpenedWithBattle;

    /// <summary>Gets whether an AI side that was asked has not answered yet.</summary>
    /// <remarks>
    /// <para>Purpose: Until every side has answered, the file holds the state from before the plans, also when a player has left the battle meanwhile.</para>
    /// <para>When to use: By the keeper.</para>
    /// <para>Expected outcome: True while an active seat's answer is awaited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AwaitsAnswers => opening.AwaitsAnswers;

    /// <summary>Lists every AI seat whose plan the live state holds.</summary>
    /// <remarks>
    /// <para>Purpose: Gives what a load needs beside the state: each such seat's orders.</para>
    /// <para>When to use: When the live state is written during a turn that opened with a battle.</para>
    /// <para>Expected outcome: The seats that have committed, in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlans Listed()
    {
        if (opening.Restored is { } waiting)
        {
            // A load has not put the plans back yet, and a write before that must not lose them.
            return waiting;
        }

        TurnCommitments committed = commitments();
        return new TurnPlans(match.State.TurnNumber, [.. match.State.Seats
            .Where(seat => seat.Kind == SeatKind.Ai && seat.IsActive && committed.HasCommitted(seat.Id))
            .OrderBy(seat => seat.Id.Number)
            .Select(seat => match.IsLed(seat.Id)
                ? new SeatTurnPlan(seat.Id, true, consultations.IsStanding(seat.Id), match.ModelOrdersOf(seat.Id))
                : new SeatTurnPlan(seat.Id, false, false, committed.Orders[seat.Id]))]);
    }

    /// <summary>Puts the plans of a load back.</summary>
    /// <remarks>
    /// <para>Purpose: The seats are committed and marked as having their plan, so nobody asks them again. A seat that is led keeps its orders in the match, and any other in the commitments. The state already holds the plans' hires and builds.</para>
    /// <para>When to use: Once, when a load begins the consultations, after they started.</para>
    /// <para>Expected outcome: Every listed active seat has its plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plans">The plans.</param>
    public void Put(TurnPlans plans)
    {
        ArgumentNullException.ThrowIfNull(plans);
        foreach (SeatTurnPlan entry in plans.Seats.Where(entry => match.IsActive(entry.Seat)))
        {
            if (match.IsLed(entry.Seat))
            {
                commitments().Commit(entry.Seat, OrderSet.Empty);
                match.RestoreModelOrders(entry.Seat, entry.Orders);
            }
            else
            {
                // A plan that a model made, for a seat that no model leads now, can only be played as the orders it holds.
                commitments().Commit(entry.Seat, entry.Orders ?? OrderSet.Empty);
            }

            consultations.Restore(entry.Seat, entry.Standing);
        }
    }

    /// <summary>Tells which AI seats a load does not ask when it begins the consultations.</summary>
    /// <remarks>
    /// <para>Purpose: A listed seat is not asked. When a beat has been played the others are not asked either, because a call for the turn could meet a call for a beat, and planning opening asks them.</para>
    /// <para>When to use: When a load begins the consultations.</para>
    /// <para>Expected outcome: The listed seats, or every AI seat after a beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plans">The plans.</param>
    /// <param name="seats">The seats of the match.</param>
    public IReadOnlySet<SeatId> LeaveOut(TurnPlans plans, SeatList seats)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(seats);
        bool beatPlayed = match.State.Battle is { Beat: > 1 };
        return beatPlayed
            ? seats.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => seat.Id).ToHashSet()
            : plans.Seats.Select(entry => entry.Seat).ToHashSet();
    }
}
