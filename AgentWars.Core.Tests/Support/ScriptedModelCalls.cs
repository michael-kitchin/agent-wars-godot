using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.Support;

/// <summary>A model service that gives fixed replies and keeps every request.</summary>
/// <remarks>
/// <para>Purpose: Lets a consultation run in a test without a network and without a model.</para>
/// <para>When to use: Give it a function that makes the reply to each request.</para>
/// <para>Expected outcome: Each request is kept, deep copied, in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="facts">What the service says about the model.</param>
/// <param name="reply">Makes the reply to a request. It gets the zero-based number of the call.</param>
internal sealed class ScriptedModelCalls(ModelFacts facts, Func<int, ChatRequest, ChatResult> reply) : IModelCalls
{
    /// <summary>The requests that were sent, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Backs Requests and gives the number of the next call.</para>
    /// <para>When to use: Added to by SendAsync.</para>
    /// <para>Expected outcome: One copy of each request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<ChatRequest> _requests = [];

    /// <summary>The requests that the service has seen, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check what was asked, and in what order.</para>
    /// <para>When to use: After a consultation has run.</para>
    /// <para>Expected outcome: A list of copies, so a later change to a request does not alter it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<ChatRequest> Requests => _requests;

    /// <summary>Keeps a copy of the request and returns the scripted reply.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the network call of a consultation.</para>
    /// <para>When to use: By the consultation, once for each round.</para>
    /// <para>Expected outcome: A completed task with the reply that the function gives for the zero-based number of the call.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token is canceled.</exception>
    /// <param name="model">The model, which is not used.</param>
    /// <param name="request">The request to keep.</param>
    /// <param name="cancellationToken">Checked before the request is kept.</param>
    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Add(request.Snapshot());
        return Task.FromResult(reply(_requests.Count - 1, request));
    }

    /// <summary>Gives the facts that the service was made with.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the model can do, without a model list.</para>
    /// <para>When to use: By the consultation, once at its start.</para>
    /// <para>Expected outcome: The same facts for every model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, which is not used.</param>
    public ModelFacts FactsOf(SeatModel model) => facts;
}
