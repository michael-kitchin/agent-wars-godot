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
    private readonly List<ChatRequest> _requests = [];

    public IReadOnlyList<ChatRequest> Requests => _requests;

    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Add(request.Snapshot());
        return Task.FromResult(reply(_requests.Count - 1, request));
    }

    public ModelFacts FactsOf(SeatModel model) => facts;
}
