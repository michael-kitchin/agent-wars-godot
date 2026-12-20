using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>Consults a commander against a deadline.</summary>
/// <remarks>
/// <para>Purpose: Settles every consultation, even when the commander ignores its token, so one faulty commander cannot stall a match.</para>
/// <para>When to use: Once for each AI seat each turn.</para>
/// <para>Expected outcome: The commander's plan, or an empty plan on a timeout or a failure.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="commander">The commander to consult.</param>
/// <param name="deadline">How long to wait for an answer.</param>
public sealed class CommanderPool(ICommander commander, TimeSpan deadline)
{
    /// <summary>Asks the commander for a plan and waits at most the deadline.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the commander off the caller's thread, links its token to the caller's, and cancels it afterward. A timeout or failure is logged as an error and gives an empty plan.</para>
    /// <para>When to use: At the start of each turn for each AI seat.</para>
    /// <para>Expected outcome: The commander's plan, or an empty one.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="cancellationToken">The caller's own cancellation, which is thrown and not turned into an empty plan.</param>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    public async Task<CommanderPlan> ConsultAsync(MatchView view, GameMap map, CancellationToken cancellationToken)
    {
        GameLog.Debug("Consulting the commander of {0} for turn {1}", view.Seat, view.TurnNumber);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            // Read the token now, because a late start must not touch a disposed source.
            CancellationToken token = limit.Token;
            // Task.Run keeps a commander that blocks before its first await off the caller's thread.
            Task<CommanderPlan> planning = Task.Run(() => commander.PlanAsync(view, map, token), token);
            return await planning.WaitAsync(deadline, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Error(exception, "Consultation for {0} on turn {1} gave no plan", view.Seat, view.TurnNumber);
            return CommanderPlan.Empty;
        }
        finally
        {
            await limit.CancelAsync().ConfigureAwait(false);
        }
    }

    /// <summary>The time a model-led consultation may take.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sum of 600,000 ms for a consultation and 75,000 ms for the talk round, which it adds even with messages off. Its longer wait of 1,395,000 ms never fires first.</para>
    /// <para>When to use: Passed to <see cref="ConsultModelAsync"/> for a model-led seat.</para>
    /// <para>Expected outcome: 675 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan ModelDeadline = TimeSpan.FromMilliseconds(600_000 + 75_000);

    /// <summary>Consults a model-led commander and enforces a deadline.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a model-led seat the same guard that a scripted seat has. At the deadline, or when the commander throws, the pool closes the workspace and returns the seat's changes so far without orders, because what a tool changed survives a failure.</para>
    /// <para>When to use: Once for each consulted seat and each turn.</para>
    /// <para>Expected outcome: The commander's plan, or the plan so far with no orders.</para>
    /// <para>Exceptions: An operation canceled exception when the caller's token is canceled.</para>
    /// </remarks>
    /// <param name="commander">The model-led commander.</param>
    /// <param name="request">The workspace and the decision.</param>
    /// <param name="deadline">How long the commander may take.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    /// <param name="time">The clock of the deadline, or null for the system clock.</param>
    public static async Task<ModelPlan> ConsultModelAsync(IModelCommander commander, ConsultRequest request, TimeSpan deadline, CancellationToken cancellationToken, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(commander);
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("Consulting the model-led commander of {0}", request.Workspace.Seat);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            CancellationToken token = limit.Token;
            Task<ModelPlan> planning = Task.Run(() => commander.PlanAsync(request, token), token);
            return await planning.WaitAsync(deadline, time ?? TimeProvider.System, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Error(exception, "The model-led consultation for {0} gave no plan", request.Workspace.Seat);
            request.Workspace.Close();
            return new ModelPlan(null, SeatPlanning.Take(request.Workspace) with { KeepsLiveCallbacks = true }) { Outcome = exception is TimeoutException ? ConsultOutcomeKind.WallClock : ConsultOutcomeKind.Failed };
        }
        finally
        {
            await limit.CancelAsync().ConfigureAwait(false);
        }
    }
}
