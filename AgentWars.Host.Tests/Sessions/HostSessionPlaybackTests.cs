using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the playback that the host sends after each resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Proves that every seated client gets one playback for each turn and can show it with the view of the next turn, in whichever order they arrive, and that the message survives the codec.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class HostSessionPlaybackTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Every seated client gets one playback for each turn, and pairs it with the view of the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: A player must see each resolved turn once, before its new state. The two messages may arrive in either order, so the check is on what <see cref="UpdatePairing"/> delivers and not on the order of arrival.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Exactly three playbacks for turns one to three, each delivered with the first view of the turn after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachSeatGetsOnePlaybackForEachTurnWithTheNextView()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH");
        TestClient[] clients = [.. await Task.WhenAll(Enumerable.Range(1, 3).Select(harness.ConnectSeatedClientAsync))];

        List<ViewArrived>[] delivered = await Task.WhenAll(clients.Select(PlayThreeTurnsAsync));

        for (int index = 0; index < clients.Length; index++)
        {
            Assert.Equal([1, 2, 3], clients[index].Received.OfType<TurnPlayed>().Select(message => message.Playback.TurnNumber));
            AssertEachNewTurnHasItsPlayback(delivered[index], 4);
        }
    }

    /// <summary>A view that takes the place of an unsent one arrives before the playback, and the client still shows them together.</summary>
    /// <remarks>
    /// <para>Purpose: This is what happens to a client on a slow connection. The gate makes it happen every time, without any timing.</para>
    /// <para>When to use: Run it after a change to how messages are queued for clients or paired by them.</para>
    /// <para>Expected outcome: The view of turn two arrives ahead of the playback of turn one, and is delivered once, with that playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AViewThatOvertakesItsPlaybackIsDeliveredWithIt()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        InProcessConnection connection = InProcessConnection.Create();
        var slow = new GatedTransport(connection.HostEnd);
        await harness.Session.AttachAsync(slow, harness.Token);
        var first = new TestClient(connection.ClientEnd, harness.Token);
        await first.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await slow.Holding.WaitAsync(harness.Token);

        // The first client's opening view is held at the gate, so the view made by this claim stays unsent.
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await BarrierAsync(second);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await BarrierAsync(second);
        slow.Open();
        List<ViewArrived> delivered = [];
        await ReadToTurnAsync(first, new UpdatePairing(), delivered, 2);

        Assert.Collection(
            first.Received.Where(message => message is not MessagesUpdate and not CommanderWordsUpdate and not RelationsUpdate and not StatisticsUpdate),
            message => Assert.Equal(1, Assert.IsType<SeatViewUpdate>(message).View.TurnNumber),
            message => Assert.Equal(2, Assert.IsType<SeatViewUpdate>(message).View.TurnNumber),
            message => Assert.Equal(1, Assert.IsType<TurnPlayed>(message).Playback.TurnNumber));
        AssertEachNewTurnHasItsPlayback(delivered, 2);
    }

    /// <summary>A playback with every kind of row encodes and decodes to the same text.</summary>
    /// <remarks>
    /// <para>Purpose: A missing converter or a required field would fail only on the wire.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The decoded message encodes to the same bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnPlayedMessageRoundTrips()
    {
        HexCell cell = HexCell.TryParse("83391afffffffff")!.Value;
        var unit = new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1);
        TurnPlayback playback = new(4)
        {
            Moves = [new PlaybackMove(unit, Owner.Neutral, null, cell, []), new PlaybackMove(unit, Owner.Neutral, cell, cell, []) { Carrier = unit }],
            Shots = [new PlaybackShot(null, null, cell, false)],
            Flights = [new PlaybackFlight(null, null, null, cell, true, []), new PlaybackFlight(unit, Owner.Neutral, cell, cell, true, []) { Aboard = [unit] }],
            Launches = [new PlaybackLaunch(Owner.Neutral, null, cell)],
            Losses = [new PlaybackLoss(PlaybackStage.Melee, unit, Owner.Neutral, cell)],
        };
        byte[] encoded = MessageCodec.Encode<HostMessage>(new TurnPlayed(playback));

        var decoded = Assert.IsType<TurnPlayed>(MessageCodec.Decode<HostMessage>(encoded));

        Assert.Equal(encoded, MessageCodec.Encode<HostMessage>(decoded));
        Assert.Equal(4, decoded.Playback.TurnNumber);
        Assert.Equal(unit, decoded.Playback.Moves[1].Carrier);
        Assert.Equal([unit], decoded.Playback.Flights[1].Aboard);
    }

    /// <summary>Readies with no orders for three turns, and reads everything the host sent for them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host resolve three turns, and plays from what the client's own pairing delivers.</para>
    /// <para>When to use: By the first test.</para>
    /// <para>Expected outcome: The views delivered up to turn four. A second playback of a turn would have arrived by then too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task<List<ViewArrived>> PlayThreeTurnsAsync(TestClient client)
    {
        var pairing = new UpdatePairing();
        List<ViewArrived> delivered = [];
        for (int turn = 1; turn <= 3; turn++)
        {
            await ReadToTurnAsync(client, pairing, delivered, turn);
            await client.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
        }

        await ReadToTurnAsync(client, pairing, delivered, 4);
        await BarrierAsync(client);
        return delivered;
    }

    /// <summary>Reads messages through the pairing until it delivers a view of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Sees the match as the game's own client does.</para>
    /// <para>When to use: By the tests that play turns.</para>
    /// <para>Expected outcome: Every view delivered on the way is added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="pairing">The pairing of this client.</param>
    /// <param name="delivered">The views delivered so far.</param>
    /// <param name="turn">The turn to wait for.</param>
    private static async Task ReadToTurnAsync(TestClient client, UpdatePairing pairing, List<ViewArrived> delivered, int turn)
    {
        while (delivered.Count == 0 || delivered[^1].View.TurnNumber < turn)
        {
            if (pairing.Accept(await client.WaitForAsync<HostMessage>(_ => true)) is ViewArrived view)
            {
                delivered.Add(view);
            }
        }
    }

    /// <summary>Waits until the client has everything that the host queued for it before this call.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal never takes the place of another message, so it arrives after all that were queued earlier.</para>
    /// <para>When to use: Before a test counts messages, or relies on the host having handled a request.</para>
    /// <para>Expected outcome: The refusal of a claim on a taken seat has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">A seated client.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(1)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Checks that the first view of each turn came with the playback of the turn before it.</summary>
    /// <remarks>
    /// <para>Purpose: This is what a player sees: each resolved turn once, with its new state.</para>
    /// <para>When to use: By the tests that play turns.</para>
    /// <para>Expected outcome: No playback on the opening view or on a later view of the same turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delivered">The delivered views, in order.</param>
    /// <param name="lastTurn">The last turn that was reached.</param>
    private static void AssertEachNewTurnHasItsPlayback(List<ViewArrived> delivered, int lastTurn)
    {
        Assert.Equal(Enumerable.Range(1, lastTurn), delivered.Select(view => view.View.TurnNumber).Distinct());
        int shown = 0;
        foreach (ViewArrived view in delivered)
        {
            int turn = view.View.TurnNumber;
            Assert.Equal(turn > shown && turn > 1 ? turn - 1 : null, view.Playback?.TurnNumber);
            shown = turn;
        }
    }
}
