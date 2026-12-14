using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Sessions;

/// <summary>Consults the commanders of the AI seats that are still in the match.</summary>
/// <remarks>
/// <para>Purpose: Starts one consultation for each such seat at the start of a turn, so AI seats plan at the same time as each other and as the humans, and lets the end of the match wait for those that are still running.</para>
/// <para>When to use: One for each session. Only the session's loop calls it.</para>
/// <para>Expected outcome: Each consultation posts a settled event later.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="commanders">The commander pool.</param>
/// <param name="match">The match, which gives each seat its view and the map.</param>
/// <param name="post">Posts an event to the session's queue.</param>
/// <param name="modelSeats">The seats that a model leads. The pool's scripted commander leads every other AI seat.</param>
internal sealed class AiConsultations(CommanderPool commanders, HostedMatch match, Func<SessionEvent, Task> post, IReadOnlyDictionary<SeatId, ModelSeat> modelSeats)
{
    /// <summary>The running consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the end of the match wait for consultations that are still running.</para>
    /// <para>When to use: From the loop only. Finished ones are removed when a turn starts new ones.</para>
    /// <para>Expected outcome: This turn's consultations, and any of an earlier turn that had not quite finished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Task> _running = [];

    /// <summary>Starts one consultation for each AI seat that is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out is never consulted.</para>
    /// <para>When to use: At the start of each turn, including the first.</para>
    /// <para>Expected outcome: Each consultation posts its answer later. The tasks are kept so the end of the match can wait for them.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match, whose kinds decide who is consulted.</param>
    /// <param name="stop">Cancels the consultations.</param>
    public void Start(SeatList seats, CancellationToken stop)
    {
        GameLog.Debug("Starting the consultations of turn {0}", match.State.TurnNumber);
        _running.RemoveAll(task => task.IsCompleted);
        _running.AddRange(seats.Seats.Where(seat => seat.Kind == SeatKind.Ai && match.IsActive(seat.Id))
            .Select(seat => modelSeats.TryGetValue(seat.Id, out ModelSeat? led) ? ConsultModelAsync(seat.Id, led, stop) : ConsultAsync(seat.Id, match.State.TurnNumber, match.ViewFor(seat.Id), stop)));
    }

    /// <summary>Waits for every consultation to settle.</summary>
    /// <remarks>
    /// <para>Purpose: No consultation of the session is left running when it ends. A consultation that failed or was cancelled is not rethrown.</para>
    /// <para>When to use: Once, when the session closes.</para>
    /// <para>Expected outcome: All tasks have settled.</para>
    /// </remarks>
    public async Task WhenAllAsync()
    {
        GameLog.Debug("Waiting for {0} consultations", _running.Count);
        await Task.WhenAll(_running).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>Consults one commander and posts its answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a commander.</para>
    /// <para>When to use: Started by <see cref="Start"/>.</para>
    /// <para>Expected outcome: One settled event for the turn.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="turnNumber">The turn it is consulted for.</param>
    /// <param name="view">The AI seat's view.</param>
    /// <param name="stop">Cancels the consultation.</param>
    /// <exception cref="OperationCanceledException">The match ended first, which the session ignores.</exception>
    private async Task ConsultAsync(SeatId seat, int turnNumber, MatchView view, CancellationToken stop)
    {
        CommanderPlan plan = await commanders.ConsultAsync(view, match.Map, stop).ConfigureAwait(false);
        await post(new ConsultationSettled(seat, turnNumber, plan)).ConfigureAwait(false);
    }

    /// <summary>Opens one model's consultation and lets it run.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the decision and the workspace from the live state now, on the loop's thread. Only the model's thinking runs apart from it.</para>
    /// <para>When to use: Started by <see cref="Start"/> for each seat that a model leads.</para>
    /// <para>Expected outcome: One settled event for the turn. A seat that is not consulted, or whose consultation cannot be opened, settles at once with no orders, so it plays its standing orders and the match goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="led">The commander that leads it, and how often it is consulted.</param>
    /// <param name="stop">Cancels the consultation.</param>
    private Task ConsultModelAsync(SeatId seat, ModelSeat led, CancellationToken stop)
    {
        int turnNumber = match.State.TurnNumber;
        try
        {
            ConsultOpened opened = match.OpenConsultation(seat, led);
            return opened.Workspace is { } workspace
                ? SettleModelAsync(seat, turnNumber, led, new ConsultRequest(workspace, opened.Decision), stop)
                : PostModelAsync(seat, turnNumber, new ModelPlan(null, opened.Planning));
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} on turn {1} could not be opened", seat, turnNumber);
            return PostModelAsync(seat, turnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat)));
        }
    }

    /// <summary>Waits for one model's plan and posts it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a model.</para>
    /// <para>When to use: By <see cref="ConsultModelAsync"/>, for a seat that is consulted.</para>
    /// <para>Expected outcome: One settled event for the turn. A consultation that failed or ran out of time settles with no orders.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="turnNumber">The turn it is consulted for.</param>
    /// <param name="led">The commander that leads the seat.</param>
    /// <param name="request">The seat's workspace and the reasons it is consulted.</param>
    /// <param name="stop">Cancels the consultation.</param>
    /// <exception cref="OperationCanceledException">The match ended first, which the session ignores.</exception>
    private async Task SettleModelAsync(SeatId seat, int turnNumber, ModelSeat led, ConsultRequest request, CancellationToken stop)
    {
        ModelPlan plan = await CommanderPool.ConsultModelAsync(led.Commander, request, CommanderPool.ModelDeadline, stop).ConfigureAwait(false);
        await PostModelAsync(seat, turnNumber, plan).ConfigureAwait(false);
    }

    /// <summary>Posts the plan of a seat that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: One shape for the event, whether the model was consulted or not.</para>
    /// <para>When to use: Once for each led seat and turn.</para>
    /// <para>Expected outcome: The event is in the session's queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="turnNumber">The turn the plan is for.</param>
    /// <param name="plan">The orders, or none, and the seat's own part of the state.</param>
    private Task PostModelAsync(SeatId seat, int turnNumber, ModelPlan plan) =>
        post(new ConsultationSettled(seat, turnNumber, CommanderPlan.Empty) { Model = plan });
}
