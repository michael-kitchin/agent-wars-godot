using System.Collections.Concurrent;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Tests.Support;

/// <summary>A model service for the tests of the stand-in commander, which tells the commanders apart by their model.</summary>
/// <remarks>
/// <para>Purpose: Records which model was asked for which seat and what the prompt held, and answers each order consultation with a strategy and a broadcast that name the seat. A call for a seat in <see cref="Held"/> waits until <see cref="Release"/>.</para>
/// <para>When to use: Pass it to <see cref="ModelSessionHarness"/> and read the match state through the function.</para>
/// <para>Expected outcome: One <see cref="Call"/> for each request, in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StandInModelCalls : IModelCalls
{
    /// <summary>Reads the match state, which names the seat that a prompt is for. Set it once the match exists.</summary>
    /// <remarks>
    /// <para>Purpose: A prompt names a side, and the seat of that side changes kind while the match runs.</para>
    /// <para>When to use: Set before the first consultation.</para>
    /// <para>Expected outcome: The live state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<MatchState>? Read { get; set; }

    /// <summary>The strategy text that an answer for a seat holds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look for what the stand-in thought.</para>
    /// <para>When to use: By assertions.</para>
    /// <para>Expected outcome: A text that holds the seat's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static string StrategyOf(int seat) => $"STRATEGY-OF-SEAT-{seat}";

    /// <summary>The broadcast line that an answer for a seat holds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look for what every seat may read.</para>
    /// <para>When to use: By assertions.</para>
    /// <para>Expected outcome: A text that holds the seat's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static string BroadcastOf(int seat) => $"BROADCAST-OF-SEAT-{seat}";

    /// <summary>Whether the answers for a battle beat carry the exit flag, as a model that ignores its prompt would send it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test prove that a stand-in's exit flag changes nothing.</para>
    /// <para>When to use: Set before the battle's first beat.</para>
    /// <para>Expected outcome: Answers to battle prompts hold <c>"exitBattle":true</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ExitInBattle { get; set; }

    /// <summary>The order rows that an answer for a seat holds, written as the model would write them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test have the stand-in give a particular order, such as a boarding.</para>
    /// <para>When to use: Set before the seat's first consultation. A seat with no entry answers with no rows.</para>
    /// <para>Expected outcome: The text goes between the brackets of <c>"orders"</c> in every order answer for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentDictionary<int, string> Rows { get; } = [];

    /// <summary>One request that was sent.</summary>
    /// <param name="ModelId">The model that was asked.</param>
    /// <param name="Seat">The seat that the prompt is for, or 0 when it names none.</param>
    /// <param name="Prompt">Every message of the request, joined.</param>
    public sealed record Call(string ModelId, int Seat, string Prompt);

    /// <summary>The requests so far, in order.</summary>
    public ConcurrentQueue<Call> Calls { get; } = [];

    /// <summary>The seats whose calls wait for <see cref="Release"/>.</summary>
    public ConcurrentDictionary<int, bool> Held { get; } = [];

    /// <summary>The held calls.</summary>
    private readonly ConcurrentDictionary<int, TaskCompletionSource<ChatResult>> _gates = [];

    /// <summary>Lets the held calls of a seat answer.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the wait of a seat's call.</para>
    /// <para>When to use: After the test acted while the model was busy.</para>
    /// <para>Expected outcome: The call answers with the seat's orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Release(int seat) => _gates.GetOrAdd(seat, _ => new TaskCompletionSource<ChatResult>(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult(Reply(seat));

    /// <summary>The calls that a model was asked.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the stand-in's calls apart from the others.</para>
    /// <para>When to use: By assertions.</para>
    /// <para>Expected outcome: The calls in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model's identifier.</param>
    public Call[] Of(string modelId) => [.. Calls.Where(call => call.ModelId == modelId)];

    /// <summary>The calls that a model was asked for orders, leaving out its talks.</summary>
    /// <remarks>
    /// <para>Purpose: A commander talks before it is asked for orders, and only the call for orders is held, so a test that acts during the held call waits for this one.</para>
    /// <para>When to use: By tests that hold a seat's call.</para>
    /// <para>Expected outcome: The calls in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model's identifier.</param>
    public Call[] OrdersOf(string modelId) => [.. Of(modelId).Where(call => !IsTalk(call.Prompt))];

    /// <summary>Tells whether a prompt asks for a round of talks.</summary>
    /// <param name="prompt">Every message of the request, joined.</param>
    private static bool IsTalk(string prompt) => prompt.Contains("# Diplomacy: turn", StringComparison.Ordinal);

    /// <inheritdoc />
    public async Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        string prompt = string.Join("\n", request.Messages.Select(message => message["content"]?.ToString() ?? string.Empty));
        string system = request.Messages[0]["content"]?.ToString() ?? string.Empty;
        int seat = Read!().Seats.FirstOrDefault(row => system.Contains($"commander of {row.Home.DisplayName} in", StringComparison.Ordinal) || system.Contains($"You command {row.Home.DisplayName} in", StringComparison.Ordinal))?.Id.Number ?? 0;
        Calls.Enqueue(new Call(model.ModelId, seat, prompt));
        if (IsTalk(prompt))
        {
            return ChatResult.Success(new ChatCompletion { Content = """{"messages":[],"stances":[]}""", HasMessage = true });
        }

        if (Held.ContainsKey(seat))
        {
            TaskCompletionSource<ChatResult> gate = _gates.GetOrAdd(seat, _ => new TaskCompletionSource<ChatResult>(TaskCreationOptions.RunContinuationsAsynchronously));
            return await gate.Task.WaitAsync(cancellationToken);
        }

        return prompt.Contains("tactical beat:", StringComparison.Ordinal) && ExitInBattle ? Reply(seat, true) : Reply(seat);
    }

    /// <inheritdoc />
    public ModelFacts FactsOf(SeatModel model) => new(RequestProfile.Baseline, false, false);

    /// <summary>Makes the orders that a seat's model answers with.</summary>
    /// <remarks>
    /// <para>Purpose: A plain hold that carries the seat's strategy and broadcast.</para>
    /// <para>When to use: By <see cref="SendAsync"/> and <see cref="Release"/>.</para>
    /// <para>Expected outcome: A successful result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="exit">Whether the answer sets the exit flag.</param>
    private ChatResult Reply(int seat, bool exit = false)
    {
        string flag = exit ? ",\"exitBattle\":true" : string.Empty;
        string rows = exit ? string.Empty : Rows.GetValueOrDefault(seat, string.Empty);
        return ChatResult.Success(new ChatCompletion { Content = $$"""{"strategy":"{{StrategyOf(seat)}}","propaganda":"{{BroadcastOf(seat)}}","orders":[{{rows}}]{{flag}} }""", HasMessage = true });
    }
}
