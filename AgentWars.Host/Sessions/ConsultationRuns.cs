using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Sessions;

/// <summary>Runs single consultations and posts their answers to the session.</summary>
/// <remarks>
/// <para>Purpose: Holds the part of a consultation that waits for a commander, so that <see cref="AiConsultations"/> only decides who is consulted and which answers count.</para>
/// <para>When to use: One for each session, made by <see cref="AiConsultations"/>.</para>
/// <para>Expected outcome: Each run posts one <see cref="ConsultationSettled"/>, unless its attempt was cancelled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="commanders">The commander pool.</param>
/// <param name="match">The match, which gives each seat its workspace and the map.</param>
/// <param name="post">Posts an event to the session's queue.</param>
/// <param name="time">The clock of the models' deadlines.</param>
internal sealed class ConsultationRuns(CommanderPool commanders, HostedMatch match, Func<SessionEvent, Task> post, TimeProvider time)
{
    /// <summary>Consults one commander and posts its answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a commander.</para>
    /// <para>When to use: Started by <see cref="AiConsultations"/>.</para>
    /// <para>Expected outcome: One settled event for the turn.</para>
    /// </remarks>
    /// <param name="seat">The AI seat.</param>
    /// <param name="turnNumber">The turn it is consulted for.</param>
    /// <param name="view">The AI seat's view.</param>
    /// <param name="round">The round of consultations it belongs to.</param>
    /// <param name="stop">Cancels the consultation.</param>
    /// <exception cref="OperationCanceledException">The match ended first, which the session ignores.</exception>
    public async Task ConsultAsync(SeatId seat, int turnNumber, MatchView view, int round, CancellationToken stop)
    {
        CommanderPlan plan = await commanders.ConsultAsync(view, match.Map, stop).ConfigureAwait(false);
        await post(new ConsultationSettled(seat, turnNumber, plan) { Round = round }).ConfigureAwait(false);
    }

    /// <summary>Opens one model's consultation and lets it run.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the workspace from the live state now, on the loop's thread. Only the model's thinking runs apart from it.</para>
    /// <para>When to use: Started by <see cref="AiConsultations"/> for each seat that a model leads.</para>
    /// <para>Expected outcome: One settled event for the turn. A seat that is not consulted, or whose consultation cannot be opened, settles at once with no orders, so it plays its standing orders and the match goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="waiting">The seat, its commander, its decision and its attempt, whose token cancels the consultation.</param>
    /// <param name="deadline">How long the model has.</param>
    /// <param name="stop">Cancelled when the match ends.</param>
    public Task ConsultModelAsync(WaitingConsultation waiting, TimeSpan deadline, CancellationToken stop)
    {
        int turnNumber = match.State.TurnNumber;
        try
        {
            ConsultOpened opened = match.BeginConsultation(waiting.Seat, waiting.Led, waiting.Decision);
            return opened.Workspace is { } workspace
                ? SettleModelAsync(waiting, turnNumber, new ConsultRequest(workspace, opened.Decision), deadline, stop)
                : PostModelAsync(waiting.Seat, turnNumber, new ModelPlan(null, opened.Planning), waiting.Attempt);
        }
#pragma warning disable CA1031 // One seat's fault must not stop the match for the others, whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The consultation of {0} on turn {1} could not be opened", waiting.Seat, turnNumber);
            return PostModelAsync(waiting.Seat, turnNumber, new ModelPlan(null, SeatPlanning.Of(match.State, match.State, waiting.Seat)), waiting.Attempt);
        }
    }

    /// <summary>Waits for one model's plan and posts it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the loop from waiting on a model.</para>
    /// <para>When to use: By <see cref="ConsultModelAsync"/>, for a seat that is consulted.</para>
    /// <para>Expected outcome: One settled event for the turn. A consultation that failed or ran out of time settles with no orders.</para>
    /// <para>Exceptions: Only the one below.</para>
    /// </remarks>
    /// <param name="waiting">The seat, its commander, its decision and its attempt, whose token cancels the consultation.</param>
    /// <param name="turnNumber">The turn it is consulted for.</param>
    /// <param name="request">The seat's workspace and the reasons it is consulted.</param>
    /// <param name="deadline">How long the model has.</param>
    /// <param name="stop">Cancelled when the match ends.</param>
    /// <exception cref="OperationCanceledException">The match ended first, which the session ignores.</exception>
    private async Task SettleModelAsync(WaitingConsultation waiting, int turnNumber, ConsultRequest request, TimeSpan deadline, CancellationToken stop)
    {
        ModelPlan plan;
        try
        {
            plan = await CommanderPool.ConsultModelAsync(waiting.Led.Commander, request, deadline, waiting.Token, time).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            // The seat's own attempt was cancelled. Its stand-in plan was committed when it was cancelled.
            GameLog.Debug("The consultation of {0} on turn {1} was cancelled", waiting.Seat, turnNumber);
            request.Workspace.Close();
            return;
        }

        await PostModelAsync(waiting.Seat, turnNumber, plan, waiting.Attempt).ConfigureAwait(false);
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
    /// <param name="attempt">The seat's attempt that the plan answers.</param>
    public Task PostModelAsync(SeatId seat, int turnNumber, ModelPlan plan, int attempt) =>
        post(new ConsultationSettled(seat, turnNumber, CommanderPlan.Empty) { Model = plan, Attempt = attempt });
}
