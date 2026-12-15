using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>Model calls that tell a watcher what each answered call cost.</summary>
/// <remarks>
/// <para>Purpose: Every call of a commander, orders or talk, repair or final round, goes through one object, so one hook sees all costs, also those of a consultation that is cancelled or fails later.</para>
/// <para>When to use: Made by <see cref="Commanders.ModelCommander"/> when it has a watcher.</para>
/// <para>Expected outcome: The calls behave as the inner ones, and the watcher hears the cost of each answered call.</para>
/// <para>Exceptions: None of its own.</para>
/// </remarks>
/// <param name="inner">The calls that do the work.</param>
/// <param name="watcher">Who hears the costs.</param>
internal sealed class WatchedModelCalls(IModelCalls inner, IConsultWatcher watcher) : IModelCalls
{
    /// <summary>Sends a request and reports the cost of its answer.</summary>
    /// <remarks>
    /// <para>Purpose: The cost hook.</para>
    /// <para>When to use: Through <see cref="IModelCalls"/>.</para>
    /// <para>Expected outcome: The inner result, after the watcher heard the cost of a completion.</para>
    /// <para>Exceptions: Whatever the inner call throws, for example a cancellation.</para>
    /// </remarks>
    /// <param name="model">The seat's model.</param>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public async Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        ChatResult result = await inner.SendAsync(model, request, cancellationToken).ConfigureAwait(false);
        if (result.Completion is { } completion)
        {
            watcher.CallFinished(completion.Usage?.Cost);
        }

        return result;
    }

    /// <summary>Gives what is known about the model.</summary>
    /// <remarks>
    /// <para>Purpose: Passes the question on.</para>
    /// <para>When to use: Through <see cref="IModelCalls"/>.</para>
    /// <para>Expected outcome: The inner answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The seat's model.</param>
    public ModelFacts FactsOf(SeatModel model) => inner.FactsOf(model);
}
