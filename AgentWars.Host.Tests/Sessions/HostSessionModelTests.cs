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
    private const string Orders = """{"strategy":"A secret strategy.","propaganda":"","orders":[]}""";

    private static Task<ChatResult> AnswerAsync(ChatResult result) => Task.FromResult(result);

    private static async Task ReadyAllHumansAsync(params TestClient[] clients)
    {
        foreach (TestClient client in clients)
        {
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }
    }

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

    [Fact]
    public async Task AStoppedSessionDoesNotWaitForTheModel()
    {
        var gate = new TaskCompletionSource<ChatResult>();
        var calls = new FakeModelCalls((_, _, token) => gate.Task.WaitAsync(token));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);

        await harness.StopAsync();

        Task finished = await Task.WhenAny(harness.Running, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        Assert.Same(harness.Running, finished);
    }

    [Fact]
    public async Task ASeatThatIsKnockedOutIsNotConsulted()
    {
        var calls = new FakeModelCalls((_, _, _) => AnswerAsync(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls, prepare: state => KnockoutConsequences.Apply(state.WithSeat(new SeatId(3), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(3)));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Length == 3);

        await ReadyAllHumansAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(0, calls.Calls);
    }

    [Fact]
    public async Task NoClientReceivesTheCommandersMemoryOrTextOrKey()
    {
        var calls = new FakeModelCalls((_, _, _) => AnswerAsync(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[2].Memory.LastConsultationTurn == 1);
        await ReadyAllHumansAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        foreach (HostMessage message in first.Received.Concat(second.Received))
        {
            string text = Encoding.UTF8.GetString(MessageCodec.Encode(message));
            Assert.DoesNotContain("A secret strategy.", text, StringComparison.Ordinal);
            Assert.DoesNotContain("test-key-not-real", text, StringComparison.Ordinal);
            Assert.DoesNotContain("LastConsultationTurn", text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
