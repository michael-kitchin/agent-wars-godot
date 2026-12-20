using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks what a stop, a cancel or a change of a commander does during the round of talks.</summary>
/// <remarks>
/// <para>Purpose: Every model-led seat talks before the orders of a turn, and the round closes when each seat has talked, been stopped or run out of time.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: A cancelled talk counts as silent, a talk that finished stays, the round closes once, and the order of talk and orders is the same for every seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TalkCancelTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts a session of one human and three AI seats whose talks the given gates answer.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every test here. The clock never advances, so only a cancel or an answer closes the round.</para>
    /// <para>When to use: As the first line of a test.</para>
    /// <para>Expected outcome: A harness with messages on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates.</param>
    private ModelSessionHarness Start(HeldModelCalls gates) => gates.Start(maps.Map, "HAAA", new ModelSessionSetup { Messages = true, Time = new ManualTimeProvider() });

    /// <summary>Waits until all three seats have started to talk and only the hanging one is still talking.</summary>
    /// <remarks>
    /// <para>Purpose: A talk that has started can still be cut off by a stop, which loses its message.</para>
    /// <para>When to use: Before a stop that must find the other two talks finished.</para>
    /// <para>Expected outcome: One talk is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="gates">The gates, with one hanging talk.</param>
    private static Task WaitForOneOpenTalkAsync(ModelSessionHarness harness, HeldModelCalls gates) =>
        harness.WaitUntilAsync(() => gates.Talking.Count == 3 && harness.Session.StillTalking == 1);

    /// <summary>Waits until every given seat has asked for its orders.</summary>
    /// <remarks>
    /// <para>Purpose: A seat asks for orders only after the round closed.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Every given seat has started an orders call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="gates">The gates.</param>
    /// <param name="seats">The seat numbers.</param>
    private static Task WaitForOrdersAsync(ModelSessionHarness harness, HeldModelCalls gates, params int[] seats) =>
        harness.WaitUntilAsync(() => seats.All(gates.Started.ContainsKey));

    /// <summary>Lists the senders of the messages stored so far.</summary>
    /// <remarks>
    /// <para>Purpose: A talk that was kept leaves its message in the match.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The seat numbers, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    private static List<int> Senders(ModelSessionHarness harness) => [.. harness.Match.State.Diplomacy.Messages.Select(message => message.From.Number)];

    /// <summary>The round closes when the two other seats have talked, and their messages stay.</summary>
    /// <remarks>
    /// <para>Purpose: Only the cancelled seat loses its talk and its orders of this turn.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Seats 3 and 4 ask for orders, seat 2 does not, and the messages of 3 and 4 are stored once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingOneOfThreeSeatsLeavesTheOtherTwoTheirTalk()
    {
        var gates = new HeldModelCalls { HangingTalk = 2, TalkSays = new HashSet<int> { 3, 4 } };
        await using ModelSessionHarness harness = Start(gates);
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);

        await harness.Session.CancelCommanderAsync(new SeatId(2));
        await WaitForOrdersAsync(harness, gates, 3, 4);

        Assert.False(gates.Started.ContainsKey(2));
        Assert.Equal([3, 4], Senders(harness).Order());
    }

    /// <summary>A round that waits for one seat stays open until that seat is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: The cancel is what closes the round, with no clock.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Nothing asks for orders before the cancel, and both other seats do after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CancellingTheLastSeatTheRoundWaitsForClosesIt()
    {
        var gates = new HeldModelCalls { HangingTalk = 2, TalkSays = new HashSet<int> { 3, 4 } };
        await using ModelSessionHarness harness = Start(gates);
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Empty(gates.Started);
        Assert.Empty(harness.Match.State.Diplomacy.Messages);

        await harness.Session.CancelCommanderAsync(new SeatId(2));
        await WaitForOrdersAsync(harness, gates, 3, 4);

        Assert.Equal(2, harness.Match.State.Diplomacy.Messages.Length);
    }

    /// <summary>A cancelled talk counts as silent.</summary>
    /// <remarks>
    /// <para>Purpose: What a stopped commander meant to say must not reach the match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No message, stance or agreement comes from the cancelled seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledTalkWritesNoMessageStanceOrAgreement()
    {
        var gates = new HeldModelCalls { HangingTalk = 2, TalkSays = new HashSet<int> { 3 } };
        await using ModelSessionHarness harness = Start(gates);
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);

        await harness.Session.CancelCommanderAsync(new SeatId(2));
        await WaitForOrdersAsync(harness, gates, 3, 4);

        Assert.DoesNotContain(2, Senders(harness));
        Assert.Empty(harness.Match.State.Diplomacy.Stances.Where(stance => stance.Seat == new SeatId(2)));
        Assert.Empty(harness.Match.State.Diplomacy.Agreements.Where(agreement => agreement.Seat == new SeatId(2)));
    }

    /// <summary>Stop closes the round and nobody asks for orders.</summary>
    /// <remarks>
    /// <para>Purpose: The talks that finished before the stop stay.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The messages of 3 and 4 are stored, no orders call starts, and the seats play standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStopDuringTheRoundEndsEveryTalkAndKeepsTheFinishedOnes()
    {
        var gates = new HeldModelCalls { HangingTalk = 2, TalkSays = new HashSet<int> { 3, 4 } };
        await using ModelSessionHarness harness = Start(gates);
        await WaitForOneOpenTalkAsync(harness, gates);

        harness.Session.Commanders.Stop();
        await harness.WaitUntilAsync(() => harness.Match.State.Diplomacy.Messages.Length == 2);
        await Task.Delay(300, TestContext.Current.CancellationToken);

        Assert.Empty(gates.Started);
        Assert.Equal([3, 4], Senders(harness).Order());
    }

    /// <summary>A seat that Start brings back after the round plans its orders at once.</summary>
    /// <remarks>
    /// <para>Purpose: The order of talk and orders stays the same for all, and nobody talks twice in a turn.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every model seat asks for orders and no seat has talked more than once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StartAfterTheRoundClosedPlansTheOrdersWithoutANewTalk()
    {
        var gates = new HeldModelCalls { HangingTalk = 2, TalkSays = new HashSet<int> { 3 } };
        await using ModelSessionHarness harness = Start(gates);
        await WaitForOneOpenTalkAsync(harness, gates);

        // The stop closes the round, and the message of seat 3 is stored when it has closed.
        harness.Session.Commanders.Stop();
        await harness.WaitUntilAsync(() => !harness.Session.Commanders.PlanningOn && Senders(harness).Count > 0);
        Assert.Empty(gates.Started);

        harness.Session.Commanders.Start();
        await WaitForOrdersAsync(harness, gates, 2, 3, 4);

        Assert.All(gates.TalkCounts.Values, count => Assert.Equal(1, count));
        Assert.Single(Senders(harness));
    }

    /// <summary>A seat that changes its model during the round keeps its place in it.</summary>
    /// <remarks>
    /// <para>Purpose: The new model writes the orders when the round closes, and the seat does not talk again.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Seat 2 asks for orders once the others have talked, and its talk count stays 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AChangedModelWaitsForTheRoundAndThenWritesTheOrders()
    {
        var gates = new HeldModelCalls { HangingTalk = 2 };
        await using ModelSessionHarness harness = Start(gates);
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);

        harness.Session.Commanders.Change(new SeatId(2), new CommanderSetup(new ApiKey("test-key-new"), "test/new", null, ProviderSort.Throughput));
        await WaitForOrdersAsync(harness, gates, 2, 3, 4);

        Assert.Equal(1, gates.TalkCounts[2]);
    }

    /// <summary>A seat that loses its model or key during the round stops waiting for it.</summary>
    /// <remarks>
    /// <para>Purpose: The round must not wait for a seat that no model leads.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The other seats ask for orders and the seat does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TakingTheModelAwayDuringTheRoundTakesTheSeatOutOfIt()
    {
        var gates = new HeldModelCalls { HangingTalk = 2 };
        await using ModelSessionHarness harness = Start(gates);
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);

        harness.Session.Commanders.Change(new SeatId(2), new CommanderSetup(null, null, null, ProviderSort.Throughput));
        await WaitForOrdersAsync(harness, gates, 3, 4);

        Assert.False(gates.Started.ContainsKey(2));
    }

    /// <summary>The cost of a talk is on the seat even when the seat is cancelled later.</summary>
    /// <remarks>
    /// <para>Purpose: A talk is a paid call.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Seat 3 has the cost of its talk, and the cancelled seat has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ATalkThatFinishedBeforeTheCancelKeepsItsCost()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls { HangingTalk = 2, TalkCost = 0.04 };
        await using ModelSessionHarness harness = gates.Start(maps.Map, "HAAA", new ModelSessionSetup { Messages = true, Time = new ManualTimeProvider(), News = news });
        await harness.WaitUntilAsync(() => gates.Talking.Count == 3);

        await harness.Session.CancelCommanderAsync(new SeatId(2));
        await WaitForOrdersAsync(harness, gates, 3, 4);

        Dictionary<int, double> costs = [];
        while (news.TryRead(out CommanderNewsItem? item))
        {
            if (item!.Status is { } status)
            {
                costs[status.Seat.Number] = status.CostUsd;
            }
        }

        Assert.Equal(0.04, costs[3], 6);
        Assert.Equal(0.0, costs.GetValueOrDefault(2), 6);
    }

    /// <summary>With no cancel the round gives every talking seat its message.</summary>
    /// <remarks>
    /// <para>Purpose: The cancel changes nothing for a match that has none.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Three messages, one from each seat, stored before any orders call is answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARoundWithoutACancelGivesEverySeatItsMessage()
    {
        var gates = new HeldModelCalls { TalkSays = new HashSet<int> { 2, 3, 4 } };
        await using ModelSessionHarness harness = Start(gates);
        await WaitForOrdersAsync(harness, gates, 2, 3, 4);

        Assert.Equal([2, 3, 4], Senders(harness).Order());
        Assert.All(gates.TalkCounts.Values, count => Assert.Equal(1, count));
    }
}
