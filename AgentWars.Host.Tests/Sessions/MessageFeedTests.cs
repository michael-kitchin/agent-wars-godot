using AgentWars.Core.Diplomacy;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests what each client is sent of the messages, and when.</summary>
/// <remarks>
/// <para>Purpose: Proves that a client gets its whole history once, in parts, and then only new lines, that a reclaimed seat starts again, that a client with no role gets nothing, and that a watcher reads every message of an AI.</para>
/// <para>When to use: Run with the session tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the matches are played on.</param>
public sealed class MessageFeedTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Stores messages in the opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a match a history before any client has joined.</para>
    /// <para>When to use: As the <c>prepare</c> of a harness.</para>
    /// <para>Expected outcome: A function that adds the messages, in the order given, as messages of turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The sender, the recipient (0 for Public) and the text of each message.</param>
    private static Func<MatchState, MatchState> Seeded(params (int From, int To, string Text)[] lines) => state =>
    {
        MatchDiplomacy diplomacy = state.Diplomacy;
        foreach ((int from, int to, string text) in lines)
        {
            diplomacy = MessageRules.AddSent(diplomacy, new SeatId(from), to == 0 ? null : new SeatId(to), text, 1).Diplomacy;
        }

        return state with { Diplomacy = diplomacy };
    };

    /// <summary>Waits until the host has handled everything that the client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A second claim by a client that holds a seat is rejected, so the rejection shows that earlier work is done.</para>
    /// <para>When to use: Before a test counts what a client has received.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">A client that holds a seat.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Lists the updates of messages that a client has received.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: After a barrier.</para>
    /// <para>Expected outcome: The updates in the order they arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static MessagesUpdate[] Updates(TestClient client) => [.. client.Received.OfType<MessagesUpdate>()];

    /// <summary>A client that claims a seat gets the history it may read once, and new lines once.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the first send, the send of new lines after the turn resolves, and that another player is told nothing of a line it may not read.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each human has one restart with its own lines and Public. After the turn the first human has one more update with the reply it wrote, and the second has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientGetsItsHistoryOnceAndNewLinesOnce()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 3, prepare: Seeded((3, 1, "to-one"), (3, 2, "to-two"), (3, 0, "to-all")));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await BarrierAsync(first);
        await BarrierAsync(second);

        await first.SendAsync(new StageMessageRequest(1, new SeatId(3), "reply"));
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await second.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await BarrierAsync(first);
        await BarrierAsync(second);

        MessagesUpdate[] one = Updates(first);
        MessagesUpdate[] two = Updates(second);
        Assert.Equal([true, false], one.Select(update => update.IsRestart));
        Assert.Equal(["to-one", "to-all"], one[0].Messages.Select(line => line.Text));
        Assert.Equal(["reply"], one[1].Messages.Select(line => line.Text));
        Assert.Equal((new SeatId(1), new SeatId(3), 1), (one[1].Messages[0].From, one[1].Messages[0].To, one[1].Messages[0].TurnNumber));
        Assert.Single(two);
        Assert.Equal(["to-two", "to-all"], two[0].Messages.Select(line => line.Text));
    }

    /// <summary>A line written in a battle reaches a player with its mark, and a line of a turn has none.</summary>
    /// <remarks>
    /// <para>Purpose: The chat marks such a line "(battle)", so the host must send the fact, and only the fact.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The player's history holds the two lines, the one written in a battle marked and the other not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALineWrittenInABattleIsMarkedForItsReader()
    {
        static MatchState Prepare(MatchState state)
        {
            MatchDiplomacy diplomacy = MessageRules.AddSent(state.Diplomacy, new SeatId(3), null, "of the turn", 1).Diplomacy;
            diplomacy = MessageRules.AddSent(diplomacy, new SeatId(3), null, "of the battle", 1, (new Core.Battles.BattleId("b1"), 2)).Diplomacy;
            return state with { Diplomacy = diplomacy };
        }

        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: Prepare);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(first);

        MessageLine[] lines = [.. Updates(first).SelectMany(update => update.Messages)];

        Assert.Equal(["of the turn", "of the battle"], lines.Select(line => line.Text));
        Assert.Equal([false, true], lines.Select(line => line.InBattle));
    }

    /// <summary>An empty history is sent as one empty part, and a client with no role gets nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A client must know that it has everything even when there is nothing, and a client that holds no seat and does not observe must learn nothing.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The seated client has one empty restart, and the client with no role has no update after the same time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEmptyHistoryIsOneEmptyPartAndAClientWithNoRoleGetsNothing()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: Seeded((3, 1, "to-one")));
        TestClient bystander = await harness.ConnectClientAsync();
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await BarrierAsync(second);
        await bystander.SendAsync(new ClaimSeatRequest(new SeatId(6)));
        await bystander.WaitForAsync<RequestRejected>(_ => true);

        MessagesUpdate only = Assert.Single(Updates(second));
        Assert.True(only.IsRestart);
        Assert.Empty(only.Messages);
        Assert.Empty(Updates(bystander));
    }

    /// <summary>Five hundred messages arrive in order, in parts of at most 200 lines.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the cutting into parts and that only the first part restarts the history.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Three parts of 200, 200 and 100 lines, the first a restart, and the texts in the order they were sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task FiveHundredMessagesArriveInOrderInParts()
    {
        (int, int, string)[] lines = [.. Enumerable.Range(0, 500).Select(index => (3, 1, $"line {index:D3}"))];
        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: Seeded(lines));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(first);

        MessagesUpdate[] parts = Updates(first);

        Assert.Equal([200, 200, 100], parts.Select(part => part.Messages.Length));
        Assert.Equal([true, false, false], parts.Select(part => part.IsRestart));
        Assert.Equal(lines.Select(line => line.Item3), parts.SelectMany(part => part.Messages).Select(line => line.Text));
    }

    /// <summary>A history is cut at the part size and not before.</summary>
    /// <remarks>
    /// <para>Purpose: The borders of a part are where an off-by-one would lose a line or send an empty part.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A history of 1, 200, 201 or 400 lines is sent in parts of at most 200 lines, only the first marked as a restart, with no line lost or repeated and no empty part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of lines in the history.</param>
    /// <param name="parts">The sizes of the parts that are expected.</param>
    [Theory]
    [InlineData(1, new[] { 1 })]
    [InlineData(200, new[] { 200 })]
    [InlineData(201, new[] { 200, 1 })]
    [InlineData(400, new[] { 200, 200 })]
    public async Task AHistoryIsCutAtThePartSizeAndNotBefore(int count, int[] parts)
    {
        (int, int, string)[] lines = [.. Enumerable.Range(0, count).Select(index => (3, 1, $"line {index:D3}"))];
        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: Seeded(lines));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(first);

        MessagesUpdate[] sent = Updates(first);

        Assert.Equal(parts, sent.Select(part => part.Messages.Length));
        Assert.Equal(parts.Select((_, index) => index == 0), sent.Select(part => part.IsRestart));
        Assert.Equal(lines.Select(line => line.Item3), sent.SelectMany(part => part.Messages).Select(line => line.Text));
    }

    /// <summary>A seat that is reclaimed starts again from the whole history.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a dropped client is forgotten, so the next one to hold the seat gets everything.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The new client has one restart with the same lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReclaimedSeatStartsAgain()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", prepare: Seeded((3, 1, "to-one")));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await BarrierAsync(first);
        await first.DisposeAsync();
        await second.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Vacant);

        TestClient again = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(again);

        MessagesUpdate only = Assert.Single(Updates(again));
        Assert.True(only.IsRestart);
        Assert.Equal(["to-one"], only.Messages.Select(line => line.Text));
    }

    /// <summary>A watcher reads every message of an AI, and the side it watches as changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the watcher row of the table through the host.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: One restart with all three AI messages, and no further update when the watcher changes the side it watches as.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AWatcherReadsEveryMessageOfAnAi()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", waitsForObserver: true, prepare: Seeded((1, 2, "one-to-two"), (2, 3, "two-to-three"), (3, 0, "to-all")));
        TestClient watcher = await harness.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await watcher.SendAsync(new ObserveRequest(new SeatId(2)));
        await watcher.WaitForAsync<ObserverViewUpdate>(update => update.View.Seat == new SeatId(2));
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(update => update.ViewAs is null && update.View.Seat == new SeatId(1));

        MessagesUpdate only = Assert.Single(Updates(watcher));

        Assert.True(only.IsRestart);
        Assert.Equal(["one-to-two", "two-to-three", "to-all"], only.Messages.Select(line => line.Text));
    }
}
