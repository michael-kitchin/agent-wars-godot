using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Applies the commands that change how the commanders plan.</summary>
/// <remarks>
/// <para>Purpose: Start, Stop and a change of a commander all change who plans and what the turn waits for, so they run on the session loop, one at a time, like every other change.</para>
/// <para>When to use: By <see cref="HostSession"/>, for each <see cref="CommanderCommand"/>.</para>
/// <para>Expected outcome: The roster, the consultations and the match agree afterwards, and the commitments of the turn follow.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="roster">The setup of each seat.</param>
/// <param name="consultations">The consultations of the turn.</param>
/// <param name="match">The match.</param>
/// <param name="requests">Commits the plans of the seats.</param>
/// <param name="keeper">The keeper that is told of a new name or doctrine.</param>
internal sealed class CommanderEvents(CommanderRoster roster, AiConsultations consultations, HostedMatch match, SeatRequests requests, SessionKeeper keeper)
{
    /// <summary>Applies one command.</summary>
    /// <remarks>
    /// <para>Purpose: Sends each kind of command to its rule.</para>
    /// <para>When to use: On the session loop.</para>
    /// <para>Expected outcome: True when something a client can see may have changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="command">The command.</param>
    /// <param name="commitments">The commitments of the turn in progress.</param>
    public bool Handle(CommanderCommand command, TurnCommitments commitments)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(commitments);
        switch (command)
        {
            case PlanningStopped:
                GameLog.Info("Planning was stopped");
                AiConsultationsStopping stopped = consultations.Stop();
                foreach (ConsultationSettled standing in stopped.StandingPlans)
                {
                    requests.CommitPlan(standing, commitments);
                }

                if (stopped.EndedACall)
                {
                    roster.Board?.Stopped(StopSentences.StopTurnedOff);
                }

                return true;
            case PlanningStarted:
                if (!roster.AnyCanPlan(match.IsActive))
                {
                    GameLog.Info("Planning was not started: no active side has a model and a key");
                    return false;
                }

                GameLog.Info("Planning was started");
                consultations.Resume(commitments);
                return true;
            case CommanderChanged changed:
                return Change(changed, commitments);
            case ToolsChanged tools:
                GameLog.Info("The tool groups changed, with events {0}", tools.Events);
                roster.ChangeTools(tools.Groups, tools.Events);
                return false;
            case CommanderDescribed described when IsAiAndActive(described.Seat):
                match.Describe(described.Seat, described.Doctrine, described.Nickname);
                keeper.Changed("description", state => HostedMatch.DescribeIn(state, described.Seat, described.Doctrine, described.Nickname));
                return true;
            default:
                return false;
        }
    }

    /// <summary>Applies a change of one commander's setup.</summary>
    /// <remarks>
    /// <para>Purpose: A change counts at once while the seat still plans or holds standing orders, and from the next turn once its own plan has settled. Planning turns off when no active side can plan any more.</para>
    /// <para>When to use: By <see cref="Handle"/>, for a <see cref="CommanderChanged"/>.</para>
    /// <para>Expected outcome: False when the seat is not an active AI seat or the change restarts nothing. Otherwise true, with the seat's commitment withdrawn and its consultation restarted when the change counts now, and the stop sentence posted when a running call was ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="changed">The change.</param>
    /// <param name="commitments">The commitments of the turn in progress.</param>
    private bool Change(CommanderChanged changed, TurnCommitments commitments)
    {
        if (!IsAiAndActive(changed.Seat) || !roster.Want(changed.Seat, changed.Setup))
        {
            return false;
        }

        bool ended = false;
        if (consultations.HasOwnPlan(changed.Seat))
        {
            GameLog.Info("The change of {0} counts from the next turn", changed.Seat);
        }
        else
        {
            commitments.Withdraw(changed.Seat);
            roster.Apply(changed.Seat);
            ended = consultations.Restart(changed.Seat);
        }

        if (!roster.AnyCanPlan(match.IsActive))
        {
            GameLog.Info("Planning stopped: no active side has a model and a key");
            roster.SetPlanning(false);
            if (ended)
            {
                roster.Board?.Stopped(StopSentences.StopTurnedOff);
            }
        }
        else if (ended)
        {
            roster.Board?.Stopped(StopSentences.ModelChanged);
        }

        return true;
    }

    /// <summary>Tells whether a seat is an AI seat that is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Commands for a human seat or a side that is out are ignored.</para>
    /// <para>When to use: Before a change or a description of a commander is applied.</para>
    /// <para>Expected outcome: True only for an active seat of the AI kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private bool IsAiAndActive(SeatId seat) => match.IsActive(seat) && match.State.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai);
}
