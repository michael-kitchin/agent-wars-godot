using System.Text;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>What a joined client is told about the AI commanders.</summary>
/// <remarks>
/// <para>Purpose: Proves who gets the status of the commanders, what it holds and leaves out, how often it comes, and that the last costs arrive before the end of the match.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes, with no real model and no network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class CommanderStatusUpdateTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The key that the harness gives its model, which no message may hold.</summary>
    private const string Key = "test-key-not-real";

    /// <summary>Starts a match of a person and a model-led seat, with a board that the test can change.</summary>
    private ModelSessionHarness Start(StandInModelCalls calls, ManualTimeProvider? clock = null, int turnLimit = 3)
    {
        ModelSessionHarness? harness = null;
        calls.Read = () => harness!.Match.State;
        harness = new ModelSessionHarness(maps.Map, "HA", calls, new ModelSessionSetup { TurnLimit = turnLimit, WaitsForObserver = false, HostSeat = 1, News = new CommanderNews(), Time = clock, Key = Key });
        return harness;
    }

    private static CommanderStatusUpdate[] Updates(TestClient client) => [.. client.Received.OfType<CommanderStatusUpdate>()];

    /// <summary>A seated client is told which model leads the AI seat, and nothing that is a key or a prompt.</summary>
    [Fact]
    public async Task ASeatedClientIsToldWhichModelLeadsTheAiSeat()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        CommanderStatusUpdate update = await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, _ => true);

        CommanderStatusRow row = Assert.Single(update.Rows);
        Assert.Equal((new SeatId(2), true, "test/model"), (row.Seat, row.ModelLed, row.Model));
        await harness.WaitUntilAsync(() => !calls.Calls.IsEmpty);
        string text = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update));
        Assert.DoesNotContain(Key, text, StringComparison.Ordinal);
        Assert.DoesNotContain("STRATEGY", text, StringComparison.Ordinal);
        Assert.DoesNotContain(calls.Calls.First().Prompt[..40], text, StringComparison.Ordinal);
    }

    /// <summary>A client that holds no seat and watches nothing is sent no status.</summary>
    [Fact]
    public async Task AClientThatHoldsNoSeatIsSentNoStatus()
    {
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls);
        TestClient player = await harness.ConnectSeatedClientAsync(1);
        TestClient stranger = await harness.ConnectClientAsync();
        await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(player, _ => true);

        await stranger.SendAsync(new ClaimSeatRequest(new SeatId(5)));
        await stranger.WaitForAsync<RequestRejected>(_ => true);

        Assert.Empty(Updates(stranger));
    }

    /// <summary>Changes that come inside half a second are sent as one message when the gap has passed.</summary>
    [Fact]
    public async Task ChangesInsideHalfASecondAreSentOnceAfterTheGap()
    {
        var clock = new ManualTimeProvider();
        var calls = new StandInModelCalls();
        await using ModelSessionHarness harness = Start(calls, clock);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, _ => true);
        clock.Advance(TimeSpan.FromSeconds(2));
        harness.Board!.AddCost(new SeatId(2), 0.5);
        await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, update => update.Rows[0].CostUsd >= 0.5);
        int before = Updates(client).Length;

        for (int change = 0; change < 5; change++)
        {
            harness.Board.AddCost(new SeatId(2), 0.25);
        }

        await harness.WaitUntilAsync(() => harness.Board.CostOf(new SeatId(2)) >= 1.75);
        await RoundTripAsync(client);
        int inside = Updates(client).Length;
        clock.Advance(TimeSpan.FromSeconds(1));
        CommanderStatusUpdate last = await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, update => update.Rows[0].CostUsd >= 1.75);

        Assert.Equal(before, inside);
        Assert.Equal(before + 1, Updates(client).Length);
        Assert.Equal(1.75, last.Rows[0].CostUsd, 3);
    }

    /// <summary>The last costs reach the client before the end of the match, though the gap has not passed.</summary>
    [Fact]
    public async Task TheFinalCostsArriveBeforeTheMatchEnds()
    {
        var calls = new StandInModelCalls();
        // A manual clock that nobody moves, so the gap of half a second can never pass and only the forced flush can send the cost.
        var clock = new ManualTimeProvider();
        await using ModelSessionHarness harness = Start(calls, clock, turnLimit: 1);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, _ => true);
        harness.Board!.AddCost(new SeatId(2), 2.5);
        await harness.WaitUntilAsync(() => harness.Board.CostOf(new SeatId(2)) >= 2.5);

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await ClockTestKit.ReceivedAsync<MatchEnded>(client, _ => true);

        HostMessage[] seen = [.. client.Received.Where(message => message is CommanderStatusUpdate or MatchEnded)];
        int end = Array.FindIndex(seen, message => message is MatchEnded);
        Assert.Equal(2.5, Assert.IsType<CommanderStatusUpdate>(seen[end - 1]).Rows[0].CostUsd, 3);
    }

    /// <summary>A change that came inside the gap is sent by the timer alone, with no other event to prompt it.</summary>
    [Fact]
    public async Task AChangeHeldInsideTheGapIsSentWhenTheTimerEnds()
    {
        var clock = new ManualTimeProvider();
        await using ModelSessionHarness harness = Start(new StandInModelCalls(), clock);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, _ => true);
        harness.Board!.AddCost(new SeatId(2), 0.75);
        await harness.WaitUntilAsync(() => harness.Board.CostOf(new SeatId(2)) >= 0.75);
        await RoundTripAsync(client);
        int before = Updates(client).Length;

        clock.Advance(TimeSpan.FromMilliseconds(500));

        CommanderStatusUpdate sent = await ClockTestKit.ReceivedAsync<CommanderStatusUpdate>(client, update => update.Rows[0].CostUsd >= 0.75);
        Assert.Equal(before + 1, Updates(client).Length);
        Assert.Equal(0.75, sent.Rows[0].CostUsd, 3);
    }

    /// <summary>Sends a request that is always refused, so that the session has read what came before it.</summary>
    private static async Task RoundTripAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(5)));
        await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason != RejectionReason.NoSeat);
    }
}
