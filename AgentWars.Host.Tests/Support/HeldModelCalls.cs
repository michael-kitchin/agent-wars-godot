using System.Collections.Concurrent;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Tests.Support;

/// <summary>A fake model whose answers the test releases seat by seat.</summary>
/// <remarks>
/// <para>Purpose: Holds each seat's orders call until the test lets it go, notes which seats were asked and whose token ended, and can ignore the token.</para>
/// <para>When to use: By the session tests.</para>
/// <para>Expected outcome: Talks answer at once with nothing to say, unless a seat is made to hang.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HeldModelCalls
{
    /// <summary>A reply that plans nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The text that a released call answers with.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An orders reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    /// <summary>A reply that says nothing in a talk.</summary>
    /// <remarks>
    /// <para>Purpose: The text of a talk that has nothing to send.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: No messages and no stances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Quiet = """{"messages":[],"stances":[]}""";

    /// <summary>Tells whether a request is a talk.</summary>
    /// <remarks>
    /// <para>Purpose: The same model answers talks and orders.</para>
    /// <para>When to use: By the fake model.</para>
    /// <para>Expected outcome: True for a diplomacy prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    public static bool IsTalk(ChatRequest request) => request.Messages[^1]["content"]!.GetValue<string>().Contains("# Diplomacy: turn", StringComparison.Ordinal);

    /// <summary>Finds the seat that a request is for.</summary>
    /// <remarks>
    /// <para>Purpose: The fake model treats the seats differently.</para>
    /// <para>When to use: By the fake model.</para>
    /// <para>Expected outcome: The seat number of the commander the prompt names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="request">The request.</param>
    public static int SeatOf(MatchState state, ChatRequest request) =>
        state.Seats.First(seat => seat.Kind == SeatKind.Ai && (request.Messages[0]["content"]!.GetValue<string>().Contains($"commander of {seat.Home.DisplayName} in", StringComparison.Ordinal) || request.Messages[0]["content"]!.GetValue<string>().Contains($"You command {seat.Home.DisplayName} in", StringComparison.Ordinal))).Id.Number;

    /// <summary>The opening state, set by the setup.</summary>
    public MatchState? State { get; set; }

    /// <summary>Whether a call stops when its token ends.</summary>
    public bool HonorToken { get; init; } = true;

    /// <summary>The seat whose talk never ends, or 0.</summary>
    public int HangingTalk { get; init; }

    /// <summary>The seats whose orders call started.</summary>
    public ConcurrentDictionary<int, bool> Started { get; } = [];

    /// <summary>The seats whose orders call token ended.</summary>
    public ConcurrentDictionary<int, bool> Cancelled { get; } = [];

    /// <summary>The seats whose talk started.</summary>
    public ConcurrentDictionary<int, bool> Talking { get; } = [];

    /// <summary>The gate of each seat's orders call.</summary>
    public ConcurrentDictionary<int, List<TaskCompletionSource<ChatResult>>> Held { get; } = [];

    /// <summary>What each answered orders call costs, in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: A test of the cost readout needs answers that cost something.</para>
    /// <para>When to use: Set it in such a test.</para>
    /// <para>Expected outcome: Zero means that no cost is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Cost { get; init; }

    /// <summary>Makes the answer of a released call.</summary>
    /// <remarks>
    /// <para>Purpose: An orders reply that plans nothing, with the cost.</para>
    /// <para>When to use: When a call is released.</para>
    /// <para>Expected outcome: A completion with the usage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ChatResult Reply() => ChatResult.Success(new ChatCompletion { Content = Orders, HasMessage = true, Usage = Cost > 0 ? new ChatUsage(Cost, 10, 5, null, null) : null });

    /// <summary>Lets a seat's orders call answer.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the gate.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The call answers with an empty plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Release(int seat)
    {
        foreach (TaskCompletionSource<ChatResult> held in Calls(seat))
        {
            held.TrySetResult(Reply());
        }
    }

    /// <summary>Lets only the first orders call of a seat answer.</summary>
    /// <remarks>
    /// <para>Purpose: Answers the call of the first turn late, while the call of the next turn stays held.</para>
    /// <para>When to use: By the late answer test.</para>
    /// <para>Expected outcome: The first call of the seat answers with an empty plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void ReleaseFirst(int seat) => Calls(seat)[0].TrySetResult(Reply());

    /// <summary>Copies the held calls of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a snapshot under the lock so a test can look at the calls while others arrive.</para>
    /// <para>When to use: By the release and wait methods here.</para>
    /// <para>Expected outcome: A new list of the seat's calls, empty when it has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    private List<TaskCompletionSource<ChatResult>> Calls(int seat)
    {
        List<TaskCompletionSource<ChatResult>> list = Held.GetOrAdd(seat, _ => []);
        lock (list)
        {
            return [.. list];
        }
    }

    /// <summary>Starts a session whose model is this one.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every session test that holds the calls of the seats.</para>
    /// <para>When to use: By the session tests, as the first line.</para>
    /// <para>Expected outcome: A harness with the calls wired to this fake model, and the opening state in <see cref="State"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seatCode">One letter for each seat, as the session tests write it.</param>
    /// <param name="setup">Changes to the setup.</param>
    public ModelSessionHarness Start(GameMap map, string seatCode, ModelSessionSetup? setup = null)
    {
        var calls = new FakeModelCalls((_, request, token) => AnswerAsync(request, token));
        ModelSessionSetup chosen = (setup ?? new ModelSessionSetup()) with { Prepare = opening => State = setup?.Prepare?.Invoke(opening) ?? opening };
        return new ModelSessionHarness(map, seatCode, calls, chosen);
    }

    /// <summary>The seats whose talk says one thing to the next AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A test of a talk that was kept or dropped needs a talk that writes a message.</para>
    /// <para>When to use: Set it in such a test.</para>
    /// <para>Expected outcome: Other seats talk quietly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<int> TalkSays { get; init; } = new HashSet<int>();

    /// <summary>What each answered talk call costs, in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: A test of the cost of a talk needs answers that cost something.</para>
    /// <para>When to use: Set it in such a test.</para>
    /// <para>Expected outcome: Zero means that no cost is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double TalkCost { get; init; }

    /// <summary>How many talk calls each seat has made.</summary>
    /// <remarks>
    /// <para>Purpose: A test can tell a seat that talked again from one that did not.</para>
    /// <para>When to use: Read it after the calls were made.</para>
    /// <para>Expected outcome: A seat that never talked is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentDictionary<int, int> TalkCounts { get; } = [];

    /// <summary>Makes the answer of a talk call.</summary>
    /// <remarks>
    /// <para>Purpose: A quiet talk, or one message to the next AI seat, with the cost.</para>
    /// <para>When to use: When a talk call is answered.</para>
    /// <para>Expected outcome: A completion with the usage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that talks.</param>
    private ChatResult TalkReply(int seat)
    {
        string content = Quiet;
        if (TalkSays.Contains(seat))
        {
            int to = seat == 4 ? 2 : seat + 1;
            content = $$"""{"messages":[{"to":"{{State!.Seats[to - 1].Code}}","text":"Greetings from {{seat}}."}],"stances":[]}""";
        }

        return ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true, Usage = TalkCost > 0 ? new ChatUsage(TalkCost, 10, 5, null, null) : null });
    }

    /// <summary>Answers one call.</summary>
    /// <remarks>
    /// <para>Purpose: The function of the fake model.</para>
    /// <para>When to use: By <see cref="FakeModelCalls"/>.</para>
    /// <para>Expected outcome: A quiet talk, or the held answer of the seat's orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="token">The call's token.</param>
    public Task<ChatResult> AnswerAsync(ChatRequest request, CancellationToken token)
    {
        int seat = SeatOf(State!, request);
        if (IsTalk(request))
        {
            TalkCounts.AddOrUpdate(seat, 1, (_, count) => count + 1);
            Talking[seat] = true;
            return seat == HangingTalk ? new TaskCompletionSource<ChatResult>().Task : Task.FromResult(TalkReply(seat));
        }

        token.Register(() => Cancelled[seat] = true);
        var call = new TaskCompletionSource<ChatResult>();
        List<TaskCompletionSource<ChatResult>> list = Held.GetOrAdd(seat, _ => []);
        lock (list)
        {
            list.Add(call);
        }

        // Last, because a test that sees the seat as started may release or cancel the call at once.
        Started[seat] = true;

        Task<ChatResult> held = call.Task;
        return HonorToken ? held.WaitAsync(token) : held;
    }
}
