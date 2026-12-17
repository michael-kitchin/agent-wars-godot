using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions;

/// <summary>Shows what each commander is doing on the status board.</summary>
/// <remarks>
/// <para>Purpose: Keeps the board's state, lead and model in one call wherever a seat's planning changes.</para>
/// <para>When to use: On the session loop, by <see cref="AiConsultations"/>.</para>
/// <para>Expected outcome: The board shows the state, or nothing happens when the roster has no board.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="roster">The seats' commanders and the board.</param>
internal sealed class CommanderMarks(CommanderRoster roster)
{
    /// <summary>Shows a seat's commander state on the status board, with the model that leads it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board's state, lead and model in one call wherever a seat's planning changes.</para>
    /// <para>When to use: On the session loop, whenever a seat starts planning, stops or settles.</para>
    /// <para>Expected outcome: The board shows the state, or nothing happens when the roster has no board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="state">The state to show.</param>
    public void Mark(SeatId seat, CommanderState state) => roster.Board?.Set(seat, state, roster.SeatOf(seat) is not null, model: roster.SeatOf(seat)?.Commander.ModelId);

    /// <summary>Shows on the status board how an accepted plan ended.</summary>
    /// <remarks>
    /// <para>Purpose: Tells standing orders, a plan cut short by the wall clock and a ready plan apart.</para>
    /// <para>When to use: By <see cref="AiConsultations"/>, once the answer is the seat's current one.</para>
    /// <para>Expected outcome: The seat shows Standing orders, Timed out with the turn and the wait, or Ready. A plan from the built-in commander changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The accepted answer.</param>
    /// <param name="standing">The seats that play standing orders this turn.</param>
    public void MarkSettled(ConsultationSettled settled, ISet<SeatId> standing)
    {
        if (settled.Model is not { } plan)
        {
            return;
        }

        if (standing.Contains(settled.Seat))
        {
            Mark(settled.Seat, CommanderState.StandingOrders);
        }
        else if (plan.Outcome == ConsultOutcomeKind.WallClock && roster.Board is { } board)
        {
            board.Set(settled.Seat, CommanderState.TimedOut, true, (settled.TurnNumber, board.WaitedBy(settled.Seat)), roster.SeatOf(settled.Seat)?.Commander.ModelId);
        }
        else
        {
            Mark(settled.Seat, CommanderState.Ready);
        }
    }
}
