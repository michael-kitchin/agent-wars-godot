using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>The two things a consultation asks of the model service.</summary>
/// <remarks>
/// <para>Purpose: Lets a consultation run against the real client or against a scripted one, so tests never reach a real model.</para>
/// <para>When to use: Implemented by <see cref="OpenRouterClient"/>. Tests implement it with fixed replies.</para>
/// <para>Expected outcome: Safe to call from several threads.</para>
/// <para>Exceptions: Cancellation throws <see cref="OperationCanceledException"/>.</para>
/// </remarks>
public interface IModelCalls
{
    /// <summary>Sends one chat request.</summary>
    /// <remarks>
    /// <para>Purpose: One round of a consultation.</para>
    /// <para>When to use: Once for each round, the final round and the repair.</para>
    /// <para>Expected outcome: A completion, or a failure that describes the cause. Failures are never thrown.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="model">The seat's key, model and choices.</param>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken);

    /// <summary>Tells what is known about a model.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the prompt follow what the model supports and what it refused before.</para>
    /// <para>When to use: Once at the start of a consultation.</para>
    /// <para>Expected outcome: The facts. A model that is not listed gets the baseline profile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The seat's key, model and choices.</param>
    ModelFacts FactsOf(SeatModel model);
}
