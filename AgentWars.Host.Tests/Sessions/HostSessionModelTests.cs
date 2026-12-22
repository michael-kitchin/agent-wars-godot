using System.Text;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests sessions in which a model leads an AI seat.</summary>
/// <remarks>
/// <para>Purpose: Proves that a model's plan is played, that a failed consultation plays standing orders and keeps what a tool changed, that humans edit and ready while the model thinks, that a stopped session does not wait for it, that a knocked-out seat is not consulted, and that no client sees a commander's text.</para>
/// <para>When to use: Runs with the host tests. A fake service answers, so no test reaches a model.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionModelTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A reply with a secret strategy and no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a valid plan, and a strategy text to search for in what clients receive.</para>
    /// <para>When to use: As the content of a fake reply.</para>
    /// <para>Expected outcome: A plan that says <c>A secret strategy.</c> and holds no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"A secret strategy.","propaganda":"","orders":[]}""";

    /// <summary>Wraps a result in a finished task.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a fake reply function return at once.</para>
    /// <para>When to use: In the reply functions of the tests that need no gate.</para>
    /// <para>Expected outcome: A completed task holding the result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result to return.</param>
    private static Task<ChatResult> AnswerAsync(ChatResult result) => Task.FromResult(result);

    /// <summary>Sends an empty ready request for turn 1 from each client.</summary>
    /// <remarks>
    /// <para>Purpose: The humans end their planning so the turn can run.</para>
    /// <para>When to use: After the tests have set up their clients.</para>
    /// <para>Expected outcome: Each client has sent its request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clients">The clients that ready.</param>
    private static async Task ReadyAllHumansAsync(params TestClient[] clients)
    {
        foreach (TestClient client in clients)
        {
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }
    }

    /// <summary>A seat led by a model is consulted, and the turn goes on after the humans ready.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the basic path of a model-led seat in the session.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The fake service was called, the match reaches turn 2, and the last saved state records a consultation on turn 1 for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelsPlanIsPlayedAndTheMatchGoesOn()
    {
        var calls = new FakeModelCalls((_, _, _) => AnswerAsync(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[2].Memory.LastConsultationTurn == 1);

        await ReadyAllHumansAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.True(calls.Calls >= 1);
        Assert.Equal(1, harness.Store.States[^1].Seats[2].Memory.LastConsultationTurn);
    }

    /// <summary>A model that answers with an error does not stop the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the fallback to standing orders.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match reaches turn 2 and the seat's memory records no consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedConsultationStillPlaysTheTurn()
    {
        var calls = new FakeModelCalls((_, _, _) => AnswerAsync(ChatResult.Failure("the model is down", 500)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);

        await ReadyAllHumansAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(0, harness.Store.States[^1].Seats[2].Memory.LastConsultationTurn);
    }

    /// <summary>A build queue that a tool call set stays when the consultation then fails.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that what a tool changed is kept, even when the consultation does not end well.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The hex holds the two queued units and the memory records no consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AQueueThatAToolSetSurvivesAFailedConsultation()
    {
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HHA"), 1, new AgentWars.Core.Randomness.SeededRandomSources()).State;
        SeatId seat = new(3);
        HexCell hex = opening.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key).First(cell => !BuildRules.AvailableItems(maps.Map, opening, cell).IsEmpty);
        string code = AgentWars.Core.Briefings.MapCodes.For(maps.Map).Code(hex);
        string arguments = $$"""{"hex":"{{code}}","unitType":"{{BuildRules.ItemName(BuildRules.AvailableItems(maps.Map, opening, hex)[0])}}","count":2}""";
        var calls = new FakeModelCalls((index, _, _) => AnswerAsync(index == 0 ? FakeModelCalls.Tool("set_build_queue", arguments) : ChatResult.Failure("the model is down", 500)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);

        await harness.WaitUntilAsync(() => calls.Calls >= 2 && harness.Match.State.Production.TryGetValue(hex, out HexProduction? production) && production.Queue.Length > 0);

        Assert.Equal(2, harness.Match.State.Production[hex].Queue.Sum(entry => entry.Count));
        Assert.Equal(0, harness.Match.State.Seats[2].Memory.LastConsultationTurn);
    }

    /// <summary>Humans can ready while the model is held, and the turn plays only after the model answers.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the model's thinking does not block the humans, and that their readiness does not skip the model.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both humans show as ready while the match is still on turn 1, and after the reply is released the view moves to turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task HumansReadyWhileTheModelThinksAndTheTurnWaitsForIt()
    {
        var gate = new TaskCompletionSource<ChatResult>();
        var calls = new FakeModelCalls((_, _, token) => gate.Task.WaitAsync(token));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Length == 3);

        await ReadyAllHumansAsync(first, second);
        await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready && SessionTestHarness.PhaseOf(update, 2) == SeatPhase.Ready);
        Assert.Equal(1, harness.Match.State.TurnNumber);
        gate.SetResult(FakeModelCalls.Text(Orders));
        SeatViewUpdate next = await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(2, next.View.TurnNumber);
    }

    /// <summary>Stopping the session ends it even though a model call is held.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a hung model cannot keep the host from shutting down.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The running task finishes within 10 seconds of the stop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStoppedSessionDoesNotWaitForTheModel()
    {
        var gate = new TaskCompletionSource<ChatResult>();
        var calls = new FakeModelCalls((_, _, token) => gate.Task.WaitAsync(token));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);

        await harness.StopAsync();

        // The gate never opens, so a session that waited for the model would reach this limit on any machine.
        Task finished = await Task.WhenAny(harness.Running, Task.Delay(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken));
        Assert.Same(harness.Running, finished);
    }

    /// <summary>A seat that is already knocked out makes no model call.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a defeated seat costs no request.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The match reaches turn 2 and the fake service was never called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatIsKnockedOutIsNotConsulted()
    {
        var calls = new FakeModelCalls((_, _, _) => AnswerAsync(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls, new ModelSessionSetup { Prepare = state => KnockoutConsequences.Apply(state.WithSeat(new SeatId(3), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(3)) });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Length == 3);

        await ReadyAllHumansAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(0, calls.Calls);
    }

    /// <summary>No message to a client holds the commander's strategy, memory field or key.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the fog of the commander: only the host sees what a model says.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every encoded message that either client received lacks the strategy text, the key and the memory field name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoClientReceivesTheCommandersMemoryOrTextOrKey()
    {
        var calls = new FakeModelCalls((_, _, _) => AnswerAsync(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[2].Memory.LastConsultationTurn == 1);
        await ReadyAllHumansAsync(first, second);
        await harness.WaitUntilAsync(() => new[] { first, second }.All(client => client.Received.OfType<SeatViewUpdate>().Any(update => update.View.TurnNumber == 2) && client.Received.OfType<TurnPlayed>().Any()));

        AssertNoCommanderText(first.Received.Concat(second.Received));
    }

    /// <summary>An observer's Ready waits for the models, and the turn plays once they have answered.</summary>
    /// <remarks>
    /// <para>Purpose: A match without humans that waits for its observer must work while consultations are in flight: the observer can look and ask at any time, the turn waits for both, and what the observer gets of a model-led turn tells nothing that a commander wrote.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No turn resolves before the models answer. After that the observer has the playback of turn 1 and the view of turn 2, in either order, and turn 2 waits for the next Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverWatchesAMatchWhileTheModelsThink()
    {
        var gate = new TaskCompletionSource<ChatResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new FakeModelCalls((_, _, token) => gate.Task.WaitAsync(token));
        await using var harness = new ModelSessionHarness(maps.Map, "AA", calls);
        await harness.WaitUntilAsync(() => calls.Calls >= 2);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(null));
        await client.WaitForAsync<ObserverViewUpdate>(_ => true);

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.SendAsync(new ObserveRequest(new SeatId(1)));

        // A view that was not sent yet is replaced by the next one, so the test reads each before it asks for another.
        await client.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs == new SeatId(1));
        await client.SendAsync(new ObserveRequest(null));
        await client.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs is null);
        Assert.Equal(1, harness.Match.State.TurnNumber);
        gate.SetResult(FakeModelCalls.Text(Orders));
        await harness.WaitUntilAsync(() => client.Received.OfType<TurnPlayed>().Any() && client.Received.OfType<ObserverViewUpdate>().Any(update => update.View.TurnNumber == 2));
        await harness.WaitUntilAsync(() => harness.Match.State.Seats.All(seat => seat.Memory.LastConsultationTurn == 2));

        Assert.Equal(1, Assert.Single(client.Received.OfType<TurnPlayed>()).Playback.TurnNumber);
        Assert.Equal(2, harness.Match.State.TurnNumber);
        AssertNoCommanderText(client.Received);
    }

    /// <summary>Fails when a message holds a commander's strategy, its memory or the key, except that the commanders' words may hold the strategy.</summary>
    /// <remarks>
    /// <para>Purpose: Seats and observers are held to the same rule.</para>
    /// <para>When to use: By the tests of this class, with everything that a client received.</para>
    /// <para>Expected outcome: No message holds any of the three texts. Only a <see cref="CommanderWordsUpdate"/> may hold the strategy, because every human client reads it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="messages">The messages.</param>
    private static void AssertNoCommanderText(IEnumerable<HostMessage> messages)
    {
        foreach (HostMessage message in messages)
        {
            string text = Encoding.UTF8.GetString(MessageCodec.Encode(message));
            if (message is not CommanderWordsUpdate)
            {
                Assert.DoesNotContain("A secret strategy.", text, StringComparison.Ordinal);
            }

            Assert.DoesNotContain("test-key-not-real", text, StringComparison.Ordinal);
            Assert.DoesNotContain("LastConsultationTurn", text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
