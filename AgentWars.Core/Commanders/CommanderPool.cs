using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>Consults a commander against a deadline.</summary>
/// <remarks>
/// <para>Purpose: Settles every consultation, even when the commander ignores its token, so one faulty commander cannot stall a match.</para>
/// <para>When to use: Once for each AI seat each turn.</para>
/// <para>Expected outcome: The commander's orders, or an empty envelope on a timeout or a failure.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="commander">The commander to consult.</param>
/// <param name="deadline">How long to wait for an answer.</param>
public sealed class CommanderPool(ICommander commander, TimeSpan deadline)
{
    /// <summary>Asks the commander for orders and waits at most the deadline.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the commander off the caller's thread, links its token to the caller's, and cancels it afterward. A timeout or failure is logged as an error and gives an empty envelope.</para>
    /// <para>When to use: At the start of each turn for each AI seat.</para>
    /// <para>Expected outcome: An envelope for the view's seat and turn.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="cancellationToken">The caller's own cancellation, which is thrown and not turned into an empty envelope.</param>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    public async Task<OrderEnvelope> ConsultAsync(SeatView view, CancellationToken cancellationToken)
    {
        GameLog.Debug("Consulting the commander of {0} for turn {1}", view.Seat, view.TurnNumber);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            // Read the token now, because a late start must not touch a disposed source.
            CancellationToken token = limit.Token;
            // Task.Run keeps a commander that blocks before its first await off the caller's thread.
            Task<ImmutableArray<MoveOrder>> planning = Task.Run(() => commander.PlanAsync(view, token), token);
            ImmutableArray<MoveOrder> orders = await planning.WaitAsync(deadline, cancellationToken).ConfigureAwait(false);
            return new OrderEnvelope(view.Seat, view.TurnNumber, orders);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Error(exception, "Consultation for {0} on turn {1} gave no orders", view.Seat, view.TurnNumber);
            return OrderEnvelope.Empty(view.Seat, view.TurnNumber);
        }
        finally
        {
            await limit.CancelAsync().ConfigureAwait(false);
        }
    }
}
