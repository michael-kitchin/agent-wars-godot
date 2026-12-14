using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Host.Tests.Support;

/// <summary>A model service that a test answers by hand.</summary>
/// <remarks>
/// <para>Purpose: Lets a session test lead an AI seat with a model that no network or key is behind.</para>
/// <para>When to use: Give it a function that makes each reply. The function may wait on a gate to hold the model while the test acts.</para>
/// <para>Expected outcome: Counts each call and keeps the number of consultations that started.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="reply">Makes the reply to the zero-based call and its request.</param>
internal sealed class FakeModelCalls(Func<int, ChatRequest, CancellationToken, Task<ChatResult>> reply) : IModelCalls
{
    private int _calls;

    public int Calls => Volatile.Read(ref _calls);

    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken) =>
        reply(Interlocked.Increment(ref _calls) - 1, request, cancellationToken);

    public ModelFacts FactsOf(SeatModel model) => new(RequestProfile.Baseline, false, false);

    public static ChatResult Text(string content) => ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true });

    public static ChatResult Tool(string name, string arguments) =>
        ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall("call_1", name, arguments)], HasMessage = true });
}
