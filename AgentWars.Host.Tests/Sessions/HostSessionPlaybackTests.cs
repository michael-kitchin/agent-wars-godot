using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the playback that the host sends after each resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Proves that every seated client gets one playback for each turn, before the view of the next turn, and that the message survives the codec.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class HostSessionPlaybackTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Every seated client gets a playback for each turn, ahead of the next view.</summary>
    /// <remarks>
    /// <para>Purpose: The client shows the playback and then the new state, so the order matters.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Three playbacks for turns one to three, each before the view of the next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachSeatGetsOnePlaybackForEachTurnBeforeTheNextView()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHH");
        TestClient[] clients = [.. await Task.WhenAll(Enumerable.Range(1, 3).Select(harness.ConnectSeatedClientAsync))];

        await Task.WhenAll(clients.Select(PlayThreeTurnsAsync));

        foreach (TestClient client in clients)
        {
            HostMessage[] messages = [.. client.Received];
            int[] played = [.. messages.OfType<TurnPlayed>().Select(message => message.Playback.TurnNumber)];
            Assert.Equal([1, 2, 3], played.Take(3));
            for (int turn = 1; turn <= 3; turn++)
            {
                int playedAt = Array.FindIndex(messages, message => message is TurnPlayed { Playback.TurnNumber: var number } && number == turn);
                int viewAt = Array.FindIndex(messages, message => message is SeatViewUpdate update && update.View.TurnNumber == turn + 1);
                Assert.InRange(playedAt, 0, viewAt - 1);
            }
        }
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

    /// <summary>Readies with no orders for three turns.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host resolve three turns.</para>
    /// <para>When to use: By the first test.</para>
    /// <para>Expected outcome: The client has seen the view of the fourth turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task PlayThreeTurnsAsync(TestClient client)
    {
        for (int turn = 1; turn <= 3; turn++)
        {
            await client.WaitForViewAsync(update => update.View.TurnNumber == turn);
            await client.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
        }

        await client.WaitForViewAsync(update => update.View.TurnNumber == 4);
    }
}
