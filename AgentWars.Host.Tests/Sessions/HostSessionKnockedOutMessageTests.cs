using System.Text;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests messages in a match with a knocked-out human, a watcher and an end.</summary>
/// <remarks>
/// <para>Purpose: Proves, through a session, who a knocked-out human may write to, that its drafts go out when the turn resolves whether or not it has dropped, that nobody writes once the last human is out, and that the end of the match sends each client its history before the end, with direct messages between humans revealed only when the match says so.</para>
/// <para>When to use: Run with the session tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the matches are played on.</param>
public sealed class HostSessionKnockedOutMessageTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Prepares an opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the options for messages, knocks out the named seats and stores direct messages between seats.</para>
    /// <para>When to use: As the <c>prepare</c> of a harness.</para>
    /// <para>Expected outcome: A function that gives the state described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="option">Whether knocked-out humans may write.</param>
    /// <param name="reveal">Whether direct messages are revealed after the match.</param>
    /// <param name="fallen">The numbers of the seats that are knocked out.</param>
    /// <param name="lines">The sender, the recipient and the text of each message to store.</param>
    private static Func<MatchState, MatchState> Prepared(bool option, bool reveal, int[] fallen, params (int From, int To, string Text)[] lines) => state =>
    {
        state = state with { Settings = state.Settings with { Diplomacy = new DiplomacySettings { KnockedOutMayMessage = option, RevealDirectMessages = reveal } } };
        foreach (int number in fallen)
        {
            var seat = new SeatId(number);
            state = KnockoutConsequences.Apply(state.WithSeat(seat, own => own with { Knockout = new SeatKnockout(1, null, []) }), seat);
        }

        MatchDiplomacy diplomacy = state.Diplomacy;
        foreach ((int from, int to, string text) in lines)
        {
            diplomacy = MessageRules.AddSent(diplomacy, new SeatId(from), new SeatId(to), text, 1).Diplomacy;
        }

        return state with { Diplomacy = diplomacy };
    };

    /// <summary>Waits until the host has handled everything that the client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A claim by a client that holds a seat is rejected, so the rejection shows that earlier work is done.</para>
    /// <para>When to use: Before a test counts what a client has received.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">A client that holds a seat.</param>
    /// <param name="seat">The seat it holds.</param>
    private static async Task BarrierAsync(TestClient client, int seat)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(seat)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Joins everything that a client was sent, as JSON text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test search for a unique word.</para>
    /// <para>When to use: After a barrier or the end.</para>
    /// <para>Expected outcome: One line for each message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static string Everything(TestClient client) =>
        string.Join('\n', client.Received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message))));

    /// <summary>A knocked-out human writes to a human when the option is on, and its draft goes out with the turn even after it dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat has nothing to confirm, so its drafts are delivered when the turn resolves whether or not its client sent ready, and also when it has dropped.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A draft to an AI commander is refused. A draft to the other human is kept, and the player reads it after the turn resolves although the writer is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanWritesToAHumanAndItsDraftIsDeliveredEvenWhenItDropped()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAH", turnLimit: 2, prepare: Prepared(true, false, [2]));
        TestClient player = await harness.ConnectSeatedClientAsync(1);
        TestClient fallen = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(4);

        await fallen.SendAsync(new StageMessageRequest(1, new SeatId(3), "to the AI"));
        RequestRejected refused = await fallen.WaitForAsync<RequestRejected>(_ => true);
        await fallen.SendAsync(new StageMessageRequest(1, new SeatId(1), "from the fallen"));
        await BarrierAsync(fallen, 2);
        await fallen.DisposeAsync();
        await player.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await third.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        MessagesUpdate arrived = await player.WaitForAsync<MessagesUpdate>(update => update.Messages.Any(line => line.Text == "from the fallen"));

        Assert.Equal(RejectionReason.MessageRefused, refused.Reason);
        Assert.Equal((new SeatId(2), new SeatId(1)), (arrived.Messages[^1].From, arrived.Messages[^1].To));
        Assert.DoesNotContain("to the AI", Everything(player), StringComparison.Ordinal);
    }

    /// <summary>A knocked-out human with the option off cannot write.</summary>
    /// <remarks>
    /// <para>Purpose: The option is off by default.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The draft is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanWithTheOptionOffCannotWrite()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAH", turnLimit: 2, prepare: Prepared(false, false, [2]));
        await harness.ConnectSeatedClientAsync(1);
        TestClient fallen = await harness.ConnectSeatedClientAsync(2);

        await fallen.SendAsync(new StageMessageRequest(1, new SeatId(1), "from the fallen"));
        RequestRejected refused = await fallen.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.MessageRefused, refused.Reason);
    }

    /// <summary>When the last human is out nobody can write, and a client that observes gets the watcher's history.</summary>
    /// <remarks>
    /// <para>Purpose: The last human has nobody to write to, and starting to observe changes the row of the table.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The draft is refused, and after the observe request the client gets a restarted history with every line of an AI and none of the lines between others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WhenTheLastHumanIsOutNobodyWritesAndObservingGivesTheWatchersHistory()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, waitsForObserver: true, prepare: Prepared(true, false, [1], (2, 3, "ai-to-ai"), (2, 1, "ai-to-fallen")));
        TestClient fallen = await harness.ConnectSeatedClientAsync(1);

        await fallen.SendAsync(new StageMessageRequest(1, new SeatId(2), "no one"));
        RequestRejected refused = await fallen.WaitForAsync<RequestRejected>(_ => true);
        await fallen.SendAsync(new ObserveRequest(null));
        await fallen.WaitForAsync<ObserverViewUpdate>(_ => true);
        await BarrierAsync(fallen, 1);

        MessagesUpdate[] updates = [.. fallen.Received.OfType<MessagesUpdate>()];
        Assert.Equal(RejectionReason.MessageRefused, refused.Reason);
        Assert.True(updates[^1].IsRestart);
        Assert.Equal(["ai-to-ai", "ai-to-fallen"], updates[^1].Messages.Select(line => line.Text));
    }

    /// <summary>The end of the match sends each client its history before the end, and reveals direct messages between humans only on request.</summary>
    /// <remarks>
    /// <para>Purpose: With the reveal off a third human never gets a direct message between two others, and with it on every client gets it. The history comes before the match end, which is the last message.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: As described, for both settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reveal">Whether direct messages are revealed after the match.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheEndSendsTheHistoryBeforeTheEndAndRevealsDirectMessagesOnlyOnRequest(bool reveal)
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHHA", turnLimit: 1, prepare: Prepared(false, reveal, [], (1, 2, "one-to-two"), (4, 3, "ai-to-three")));
        TestClient[] clients = [.. await Task.WhenAll(Enumerable.Range(1, 3).Select(harness.ConnectSeatedClientAsync))];
        foreach (TestClient client in clients)
        {
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }

        foreach (TestClient client in clients)
        {
            await client.WaitForAsync<MatchEnded>(_ => true);
        }

        // The goodbye that follows the end of the match may or may not have arrived yet.
        HostMessage[] third = [.. clients[2].Received.Where(message => message is not Goodbye)];
        int lastHistory = Array.FindLastIndex(third, message => message is MessagesUpdate);
        Assert.IsType<MatchEnded>(third[^1]);
        Assert.True(lastHistory < third.Length - 1);
        Assert.Contains("one-to-two", Everything(clients[0]), StringComparison.Ordinal);
        Assert.Contains("ai-to-three", Everything(clients[2]), StringComparison.Ordinal);
        Assert.Equal(reveal, Everything(clients[2]).Contains("one-to-two", StringComparison.Ordinal));
    }
}
