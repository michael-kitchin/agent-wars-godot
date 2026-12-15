using System.Collections.Concurrent;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that one commander can be stopped without stopping the others.</summary>
/// <remarks>
/// <para>Purpose: Each led seat has its own attempt and token. Stopping one makes its standing orders run and leaves the other seats calls alone.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The attempt numbers, and a session of one human and three model-led seats in which one is stopped at each moment: while its orders run, while a round of talks is open, after its plan was committed, and when it is out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatAttemptsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A reply that plans nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The text that a released call answers with.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: An orders reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    /// <summary>A reply that says nothing in a talk.</summary>
    /// <remarks>
    /// <para>Purpose: The text of a talk that has nothing to send.</para>
    /// <para>When to use: By the talk test.</para>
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
    private static bool IsTalk(ChatRequest request) => request.Messages[^1]["content"]!.GetValue<string>().Contains("# Diplomacy: turn", StringComparison.Ordinal);

    /// <summary>Finds the seat that a request is for.</summary>
    /// <remarks>
    /// <para>Purpose: The fake model treats the seats differently.</para>
    /// <para>When to use: By the fake model.</para>
    /// <para>Expected outcome: The seat number of the commander the prompt names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="request">The request.</param>
    private static int SeatOf(MatchState state, ChatRequest request) =>
        state.Seats.First(seat => seat.Kind == SeatKind.Ai && request.Messages[0]["content"]!.GetValue<string>().Contains($"commander of {seat.Home.DisplayName} in", StringComparison.Ordinal) || request.Messages[0]["content"]!.GetValue<string>().Contains($"You command {seat.Home.DisplayName} in", StringComparison.Ordinal)).Id.Number;

    /// <summary>A fake model whose answers the test releases seat by seat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds each seat's orders call until the test lets it go, notes which seats were asked and whose token ended, and can ignore the token.</para>
    /// <para>When to use: By the session tests.</para>
    /// <para>Expected outcome: Talks answer at once with nothing to say, unless a seat is made to hang.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Gates
    {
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
                held.TrySetResult(FakeModelCalls.Text(Orders));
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
        public void ReleaseFirst(int seat) => Calls(seat)[0].TrySetResult(FakeModelCalls.Text(Orders));

        private List<TaskCompletionSource<ChatResult>> Calls(int seat)
        {
            List<TaskCompletionSource<ChatResult>> list = Held.GetOrAdd(seat, _ => []);
            lock (list)
            {
                return [.. list];
            }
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
                Talking[seat] = true;
                return seat == HangingTalk ? new TaskCompletionSource<ChatResult>().Task : Task.FromResult(FakeModelCalls.Text(Quiet));
            }

            Started[seat] = true;
            token.Register(() => Cancelled[seat] = true);
            var call = new TaskCompletionSource<ChatResult>();
            List<TaskCompletionSource<ChatResult>> list = Held.GetOrAdd(seat, _ => []);
            lock (list)
            {
                list.Add(call);
            }

            Task<ChatResult> held = call.Task;
            return HonorToken ? held.WaitAsync(token) : held;
        }
    }

    /// <summary>Starts a session of one human and three model-led seats.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every session test.</para>
    /// <para>When to use: By the session tests.</para>
    /// <para>Expected outcome: A harness, with the gates wired to the fake model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates.</param>
    /// <param name="setup">Changes to the setup.</param>
    private ModelSessionHarness Start(Gates gates, ModelSessionSetup? setup = null)
    {
        var calls = new FakeModelCalls((_, request, token) => gates.AnswerAsync(request, token));
        ModelSessionSetup chosen = (setup ?? new ModelSessionSetup()) with { Prepare = opening => gates.State = setup?.Prepare?.Invoke(opening) ?? opening };
        return new ModelSessionHarness(maps.Map, "HAAA", calls, chosen);
    }

    /// <summary>Cancels a seat's commander through the session loop.</summary>
    /// <remarks>
    /// <para>Purpose: The call every test makes.</para>
    /// <para>When to use: By the session tests.</para>
    /// <para>Expected outcome: The request is queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="seat">The seat number.</param>
    private static Task CancelAsync(ModelSessionHarness harness, int seat) => harness.Session.CancelCommanderAsync(new SeatId(seat));

    /// <summary>Reads the turn that a seat last consulted its model.</summary>
    /// <remarks>
    /// <para>Purpose: A plan that was applied leaves its turn in the seat's memory.</para>
    /// <para>When to use: By the session tests.</para>
    /// <para>Expected outcome: 0 for a seat whose model plan was never applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="seat">The seat number.</param>
    private static int Consulted(ModelSessionHarness harness, int seat) => harness.Match.State.Seats[seat - 1].Memory.LastConsultationTurn;

    /// <summary>A new attempt of a seat gets the next number and ends the old token.</summary>
    /// <remarks>
    /// <para>Purpose: Each turn is a new attempt.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Numbers 1 and 2, the first token ended, the second alive, and only the second settles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BeginNumbersAttemptsAndCancelsTheOneBefore()
    {
        using var session = new CancellationTokenSource();
        var attempts = new SeatAttempts();
        (int first, CancellationToken firstToken) = attempts.Begin(new SeatId(2), session.Token);
        (int second, CancellationToken secondToken) = attempts.Begin(new SeatId(2), session.Token);
        Assert.Equal((1, 2), (first, second));
        Assert.True(firstToken.IsCancellationRequested);
        Assert.False(secondToken.IsCancellationRequested);
        Assert.False(attempts.Settle(new SeatId(2), 1));
        Assert.True(attempts.Settle(new SeatId(2), 2));
        Assert.False(attempts.Settle(new SeatId(2), 2));
        attempts.ReleaseAll();
        await Task.CompletedTask;
    }

    /// <summary>Cancel ends one seat token and leaves the others.</summary>
    /// <remarks>
    /// <para>Purpose: One commander stops without the rest.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seat token ended, the other seat token alive, the stale number refused, a second cancel false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingEndsOneSeatAndMakesItsNumberStale()
    {
        using var session = new CancellationTokenSource();
        var attempts = new SeatAttempts();
        (int two, CancellationToken twoToken) = attempts.Begin(new SeatId(2), session.Token);
        (int three, CancellationToken threeToken) = attempts.Begin(new SeatId(3), session.Token);
        Assert.True(attempts.Cancel(new SeatId(2)));
        Assert.False(attempts.Cancel(new SeatId(2)));
        Assert.True(twoToken.IsCancellationRequested);
        Assert.False(threeToken.IsCancellationRequested);
        Assert.False(attempts.Settle(new SeatId(2), two));
        Assert.True(attempts.Settle(new SeatId(3), three));
        Assert.False(attempts.Cancel(new SeatId(3)));
        Assert.False(attempts.Cancel(new SeatId(6)));
        attempts.ReleaseAll();
        await Task.CompletedTask;
    }

    /// <summary>Ending the session ends every seat token.</summary>
    /// <remarks>
    /// <para>Purpose: Ending the match still stops all.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both tokens ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheSessionTokenEndsEveryAttempt()
    {
        using var session = new CancellationTokenSource();
        var attempts = new SeatAttempts();
        (_, CancellationToken two) = attempts.Begin(new SeatId(2), session.Token);
        (_, CancellationToken three) = attempts.Begin(new SeatId(3), session.Token);
        await session.CancelAsync();
        Assert.True(two.IsCancellationRequested && three.IsCancellationRequested);
        attempts.ReleaseAll();
    }

    /// <summary>Stopping one of three seats lets the turn resolve when the others settle.</summary>
    /// <remarks>
    /// <para>Purpose: The stopped seat plays its standing orders and its call alone is cancelled.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Only the stopped seat token ended, the turn resolved, and only the other two seats applied a model plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OneSeatIsStoppedWhileTheOthersFinish()
    {
        var gates = new Gates();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Started.Count == 3);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await CancelAsync(harness, 2);
        await harness.WaitUntilAsync(() => gates.Cancelled.ContainsKey(2));
        Assert.False(gates.Cancelled.ContainsKey(3) || gates.Cancelled.ContainsKey(4));
        gates.Release(3);
        gates.Release(4);
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal([0, 1, 1], new[] { Consulted(harness, 2), Consulted(harness, 3), Consulted(harness, 4) });
    }

    /// <summary>The answer of a stopped seat that ignores its token changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A late answer must leave no orders, no memory and no notes.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seat memory stays at 0 although its call answered after the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAnswerThatComesLateChangesNothing()
    {
        var gates = new Gates { HonorToken = false };
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Started.Count == 3);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await CancelAsync(harness, 2);
        gates.Release(3);
        gates.Release(4);
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        gates.ReleaseFirst(2);
        await Task.Delay(300, TestContext.Current.CancellationToken);

        Assert.Equal(0, Consulted(harness, 2));
        Assert.Equal(1, Consulted(harness, 3));
    }

    /// <summary>A second cancel of the same seat does nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A double press must not harm the match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn resolves and the other seats are untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoCancelsInARowStopTheSeatOnce()
    {
        var gates = new Gates();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Started.Count == 3);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await CancelAsync(harness, 3);
        await CancelAsync(harness, 3);
        await harness.WaitUntilAsync(() => gates.Cancelled.ContainsKey(3));
        Assert.False(gates.Cancelled.ContainsKey(2) || gates.Cancelled.ContainsKey(4));
        gates.Release(2);
        gates.Release(4);
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal([1, 0, 1], new[] { Consulted(harness, 2), Consulted(harness, 3), Consulted(harness, 4) });
    }

    /// <summary>Stopping a seat that already planned leaves its plan.</summary>
    /// <remarks>
    /// <para>Purpose: The commander is already done.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seat memory keeps the turn it planned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelAfterThePlanWasCommittedDoesNothing()
    {
        var gates = new Gates();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Started.Count == 3);
        gates.Release(2);
        gates.Release(3);
        gates.Release(4);
        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 1 && Consulted(harness, 3) == 1 && Consulted(harness, 4) == 1);

        await CancelAsync(harness, 2);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(1, Consulted(harness, 2));
    }

    /// <summary>Stopping the only seat that the turn waits for resolves the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The human and two commanders are done, and one commander is left.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn resolves with no help from the stopped seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StoppingTheLastWaitingSeatResolvesTheTurn()
    {
        var gates = new Gates();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Started.Count == 3);
        gates.Release(2);
        gates.Release(3);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 1 && Consulted(harness, 3) == 1);
        Assert.Equal(1, harness.Match.State.TurnNumber);

        await CancelAsync(harness, 4);
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(0, Consulted(harness, 4));
    }

    /// <summary>Stopping a seat that was knocked out changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat is not consulted, so it has no attempt to stop.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The others finish and the turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatIsOutHasNothingToStop()
    {
        var gates = new Gates();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { Prepare = opening => KnockoutConsequences.Apply(opening.WithSeat(new SeatId(4), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(4)) });
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Started.Count == 2);

        await CancelAsync(harness, 4);
        gates.Release(2);
        gates.Release(3);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.False(gates.Started.ContainsKey(4));
    }

    /// <summary>Ending the session after a stop does not wait for any call.</summary>
    /// <remarks>
    /// <para>Purpose: The calls that ignore their tokens must not hold the shutdown.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The session ends within the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EndingTheMatchStillStopsEverySeat()
    {
        var gates = new Gates { HonorToken = false };
        await using ModelSessionHarness harness = Start(gates);
        await harness.WaitUntilAsync(() => gates.Started.Count == 3);
        await CancelAsync(harness, 2);

        await harness.StopAsync();

        Task finished = await Task.WhenAny(harness.Running, Task.Delay(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken));
        Assert.Same(harness.Running, finished);
    }

    /// <summary>A seat stopped during the round of talks leaves it without waiting for the clock.</summary>
    /// <remarks>
    /// <para>Purpose: The round must not stay open for 75 seconds, and the seat commits its plan only when the round has settled.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: With a clock that never advances the round still settles, the other seats ask for orders, and the stopped seat never does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StoppingASeatWhileTheTalksAreOpenEndsItsTalkAtOnce()
    {
        var clock = new ManualTimeProvider();
        var gates = new Gates { HangingTalk = 2 };
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { Messages = true, Time = clock });
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);
        Assert.Empty(gates.Started);

        await CancelAsync(harness, 2);
        await harness.WaitUntilAsync(() => gates.Started.ContainsKey(3) && gates.Started.ContainsKey(4));
        gates.Release(3);
        gates.Release(4);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.False(gates.Started.ContainsKey(2));
        Assert.Equal(0, Consulted(harness, 2));
    }
}
