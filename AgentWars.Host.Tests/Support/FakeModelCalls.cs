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
    /// <summary>The number of requests received so far.</summary>
    /// <remarks>
    /// <para>Purpose: Counts calls and doubles as the zero-based index that the reply function gets.</para>
    /// <para>When to use: Changed with an atomic increment, read with a volatile read.</para>
    /// <para>Expected outcome: The count of requests made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _calls;

    /// <summary>The number of requests received.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait until the model has been asked, and check that it was never asked.</para>
    /// <para>When to use: In the waits and asserts of the session tests.</para>
    /// <para>Expected outcome: The count so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Calls => Volatile.Read(ref _calls);

    /// <summary>Counts the request and hands it to the test's reply function.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for the real service of the model client.</para>
    /// <para>When to use: Called by the commander when it consults the model.</para>
    /// <para>Expected outcome: The task the reply function returns, called with the index of this call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model asked, which is ignored.</param>
    /// <param name="request">The request to pass on.</param>
    /// <param name="cancellationToken">Stops the call.</param>
    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken) =>
        reply(Interlocked.Increment(ref _calls) - 1, request, cancellationToken);

    /// <summary>Gives the same plain facts for every model.</summary>
    /// <remarks>
    /// <para>Purpose: The consultation asks the service what the model can do.</para>
    /// <para>When to use: Called by the commander before it builds a request.</para>
    /// <para>Expected outcome: The baseline request profile with both flags off, whatever the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model asked, which is ignored.</param>
    public ModelFacts FactsOf(SeatModel model) => new(RequestProfile.Baseline, false, false);

    /// <summary>Makes a reply that holds only text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test answer with a final plan.</para>
    /// <para>When to use: In the reply function of a test.</para>
    /// <para>Expected outcome: A successful result whose message holds the content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The text of the reply.</param>
    public static ChatResult Text(string content) => ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true });

    /// <summary>Makes a reply that calls one tool.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test answer with a tool call, such as a build queue edit.</para>
    /// <para>When to use: In the reply function of a test.</para>
    /// <para>Expected outcome: A successful result whose message holds one tool call with the name and arguments.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name of the tool.</param>
    /// <param name="arguments">The JSON arguments of the call.</param>
    public static ChatResult Tool(string name, string arguments) =>
        ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall("call_1", name, arguments)], HasMessage = true });
}
