using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions;

/// <summary>The stopping, cancelling and resuming of the consultations, and the restoring of plans after a load.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="AiConsultations"/> under the file size limit. The members are one class.</para>
/// <para>When to use: Through <see cref="AiConsultations"/>.</para>
/// <para>Expected outcome: As described on each member.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class AiConsultations
{
    /// <summary>How many talks of the turn's round have not ended, for tests.</summary>
    /// <remarks>
    /// <para>Purpose: A stop keeps only the talks that had ended, so a test of that must know which had.</para>
    /// <para>When to use: In tests only, from any thread.</para>
    /// <para>Expected outcome: Zero when every talk has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StillTalking => _rounds.StillTalking;

    /// <summary>Asks the session to stop one seat's consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Cancelling changes what the match waits for, so it is posted to the session loop.</para>
    /// <para>When to use: By <see cref="HostSession.CancelCommanderAsync"/>.</para>
    /// <para>Expected outcome: The request is queued, or dropped when the session has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat whose commander stops.</param>
    public Task CancelAsync(SeatId seat) => post(new CommanderCancelRequested(seat));

    /// <summary>Stops one seat's consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The Stop of one commander. The seat's attempt ends and its standing orders run, and no other seat is touched.</para>
    /// <para>When to use: By <see cref="Take"/>, for a <see cref="CommanderCancelRequested"/>.</para>
    /// <para>Expected outcome: While the seat's orders run, the stand-in plan to commit at once. While the round of talks is open, null: the seat leaves the wait, its talk ends, and its plan is committed when the round has settled, so the turn cannot resolve before the talks that finished are stored. Null too when the seat has nothing running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat whose commander stops.</param>
    private ConsultationSettled? CancelOne(SeatId seat)
    {
        _endedCalls = 0;
        ConsultationSettled? standing = Cancel(seat);
        if (_endedCalls > 0)
        {
            roster.Board?.Stopped(StopSentences.Cancelled);
        }

        return standing;
    }

    /// <summary>Ends one seat's running attempt and gives it its standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: The shared step of Stop and of cancelling one seat. A seat still waiting for the round of talks is taken off the waiting list and settles with the round; any other seat gets an empty plan with its standing orders at once.</para>
    /// <para>When to use: On the session loop, by <see cref="CancelOne"/> and <see cref="Stop"/>, with <see cref="_endedCalls"/> reset by the caller.</para>
    /// <para>Expected outcome: The settled standing orders to commit, or null when the seat had nothing running or waits for the talks. Counts each ended call in <see cref="_endedCalls"/> and marks the seat on the status board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to stop.</param>
    private ConsultationSettled? Cancel(SeatId seat)
    {
        if (!_attempts.Cancel(seat))
        {
            GameLog.Debug("Nothing to cancel for {0}", seat);
            return null;
        }

        GameLog.Info("The commander of {0} was stopped", seat);
        if (_waiting.Any(waiting => waiting.Seat == seat))
        {
            _waiting = [.. _waiting.Where(waiting => waiting.Seat != seat)];
            _cancelledTalking = _cancelledTalking.Add(seat);
            _marks.Mark(seat, CommanderState.StandingOrders);
            _endedCalls++;
            return null;
        }

        _standing.Add(seat);
        Pending.Remove(seat);
        _marks.Mark(seat, CommanderState.StandingOrders);
        _endedCalls++;
        return new ConsultationSettled(seat, match.State.TurnNumber, CommanderPlan.Empty)
        {
            Model = new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)),
        };
    }

    /// <summary>Tells whether a seat holds only the standing orders that Stop or a failed restart gave it.</summary>
    /// <remarks>
    /// <para>Purpose: The match file marks such a seat, so that Start may ask it again after a load.</para>
    /// <para>When to use: By the keeper, when it lists the plans.</para>
    /// <para>Expected outcome: True for a seat with standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsStanding(SeatId seat) => _standing.Contains(seat);

    /// <summary>Marks a seat whose plan a load brought back.</summary>
    /// <remarks>
    /// <para>Purpose: As <see cref="Accept"/> does for an answer: the seat has its own plan or its standing orders, and is not pending.</para>
    /// <para>When to use: By a load, after <see cref="Start"/>.</para>
    /// <para>Expected outcome: The status board shows the seat as ready, or as holding standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="standing">Whether the seat holds only standing orders.</param>
    public void Restore(SeatId seat, bool standing)
    {
        Pending.Remove(seat);
        if (standing)
        {
            _standing.Add(seat);
        }
        else
        {
            _own.Add(seat);
        }

        _marks.Mark(seat, standing ? CommanderState.StandingOrders : roster.SeatOf(seat) is null ? CommanderState.BuiltIn : CommanderState.Ready);
    }

    /// <summary>Tells whether a seat's own commander has settled its plan this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Once it has, a change of the seat counts only from the next turn.</para>
    /// <para>When to use: On the session loop, before a change is applied.</para>
    /// <para>Expected outcome: False for a seat that still plans, or holds only the standing orders that Stop gave it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool HasOwnPlan(SeatId seat) => _own.Contains(seat);

    /// <summary>Stops planning and gives every seat that was still planning its standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: Stop. It ends every running consultation, and the seats that a model leads play their standing orders.</para>
    /// <para>When to use: On the session loop.</para>
    /// <para>Expected outcome: The plans to commit at once, and whether a call was ended. A seat in the open round of talks commits when the round has settled. A seat whose own plan is committed keeps it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AiConsultationsStopping Stop()
    {
        roster.SetPlanning(false);
        _endedCalls = 0;
        ImmutableArray<ConsultationSettled> standing = [.. roster.LedSeats.Where(match.IsActive).Select(Cancel).OfType<ConsultationSettled>()];
        return new AiConsultationsStopping(standing, _endedCalls > 0);
    }

    /// <summary>Lets the seats plan again in the turn in progress.</summary>
    /// <remarks>
    /// <para>Purpose: Start. A seat that got standing orders from Stop in this turn takes that plan back and consults.</para>
    /// <para>When to use: On the session loop, when some active AI side has a model and a key.</para>
    /// <para>Expected outcome: Planning is on, and each such seat has no commitment and a new attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commitments">The commitments of the turn.</param>
    public void Resume(TurnCommitments commitments)
    {
        ArgumentNullException.ThrowIfNull(commitments);
        roster.SetPlanning(true);
        foreach (SeatId seat in roster.LedSeats.Where(seat => match.IsActive(seat) && !_own.Contains(seat) && (_standing.Contains(seat) || _cancelledTalking.Contains(seat) || _restartAfterRound.Contains(seat))).ToList())
        {
            commitments.Withdraw(seat);
            Restart(seat);
        }
    }
}

/// <summary>What stopping the consultations gave.</summary>
/// <remarks>
/// <para>Purpose: Carries the plans to commit at once and whether a call was ended, out of <see cref="AiConsultations.Stop"/>.</para>
/// <para>When to use: Returned by <see cref="AiConsultations.Stop"/>.</para>
/// <para>Expected outcome: A value that the caller reads once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StandingPlans">The plans to commit at once.</param>
/// <param name="EndedACall">Whether Stop ended a consultation or a talk, which is when the reference writes its sentence.</param>
internal readonly record struct AiConsultationsStopping(ImmutableArray<ConsultationSettled> StandingPlans, bool EndedACall);
