using System.Collections.Immutable;
using AgentWars.Core.Production;
using AgentWars.Core.Turns;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests the four replay messages on the wire.</summary>
/// <remarks>
/// <para>Purpose: Proves that each message survives its codec and that the largest step stays under the socket's line limit.</para>
/// <para>When to use: Run it after a change to the replay messages or the views they carry.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayMessageTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Round trips a message and returns the text that the decoded one encodes to.</summary>
    private static string RoundTrip<TMessage>(TMessage message)
        where TMessage : class
    {
        TMessage decoded = MessageCodec.Decode<TMessage>(MessageCodec.Encode(message));
        Assert.IsType(message.GetType(), decoded);
        return System.Text.Encoding.UTF8.GetString(MessageCodec.Encode(decoded));
    }

    /// <summary>The two requests and the two answers round trip.</summary>
    /// <remarks>
    /// <para>Purpose: A missing derived-type entry, a null view or a flag that is lost would fail only on the wire.</para>
    /// <para>When to use: Run it after a change to the messages.</para>
    /// <para>Expected outcome: Each message encodes to the same text after a round trip, and a refusal and a failure keep their flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReplayMessagesRoundTrip()
    {
        var hosted = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("AA"), 1, new SeededRandomSources());
        MatchView view = AllSidesView.For(maps.Map, hosted.State);
        var step = new ReplayStepUpdate(3, 2, view) { ViewBefore = view, IsAllSides = true, Reports = [Report(1)] };

        Assert.Equal(3, Assert.IsType<ReplayTurnsRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ReplayTurnsRequest(3)))).Request);
        var stepRequest = Assert.IsType<ReplayStepRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ReplayStepRequest(4, 9))));
        Assert.Equal((4, 9), (stepRequest.Request, stepRequest.Turn));
        Assert.Equal(System.Text.Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(step)), RoundTrip<HostMessage>(step));
        var turns = Assert.IsType<ReplayTurnsUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new ReplayTurnsUpdate(5, [1, 2, 3]))));
        Assert.Equal([1, 2, 3], turns.Turns);
        var refused = Assert.IsType<ReplayStepUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new ReplayStepUpdate(6, 1, null) { Refusal = "The match is over." })));
        Assert.Null(refused.View);
        Assert.Equal("The match is over.", refused.Refusal);
        var failed = Assert.IsType<ReplayTurnsUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new ReplayTurnsUpdate(7, []) { Failed = true })));
        Assert.True(failed.Failed);
    }

    /// <summary>A step holds at most one report for each seat.</summary>
    [Fact]
    public void MoreReportsThanSeatsAreRefused()
    {
        var hosted = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("AA"), 1, new SeededRandomSources());
        var step = new ReplayStepUpdate(3, 2, AllSidesView.For(maps.Map, hosted.State)) { Reports = [.. Enumerable.Range(0, HostMessageLimits.MaxSeats).Select(index => Report((index % 6) + 1))] };

        Assert.True(HostMessageLimits.Accepts(step));
        Assert.False(HostMessageLimits.Accepts(step with { Reports = step.Reports.Add(Report(1)) }));
    }

    private static TurnReport Report(int seat) => new(new SeatId(seat), new ProductionReport(new SeatId(seat), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []);

    /// <summary>The two beat requests and the two beat answers round trip.</summary>
    [Fact]
    public void TheBeatReplayMessagesRoundTrip()
    {
        var beatsRequest = Assert.IsType<ReplayBeatsRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ReplayBeatsRequest(3, "tb-a-1-1"))));
        var beatRequest = Assert.IsType<ReplayBeatRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ReplayBeatRequest(4, "tb-a-1-1", 7))));
        var beats = Assert.IsType<ReplayBeatsUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new ReplayBeatsUpdate(5, "tb-a-1-1", [1, 3]) { Refusal = "No." })));
        var beat = Assert.IsType<ReplayBeatUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new ReplayBeatUpdate(6, 2, null) { Failed = true })));

        Assert.Equal((3, "tb-a-1-1"), (beatsRequest.Request, beatsRequest.Battle));
        Assert.Equal((4, "tb-a-1-1", 7), (beatRequest.Request, beatRequest.Battle, beatRequest.Beat));
        Assert.Equal([1, 3], beats.Beats);
        Assert.Equal("No.", beats.Refusal);
        Assert.True(beat.Failed);
        Assert.Equal(2, beat.Beat);
        Assert.Null(beat.View);
    }

    /// <summary>A step of the global map with six sides is under the socket's line limit.</summary>
    /// <remarks>
    /// <para>Purpose: A step holds two views, and a line that is too long would end the connection.</para>
    /// <para>When to use: Run it after a change to the views.</para>
    /// <para>Expected outcome: The encoded step of every side, with both views and the births, is smaller than the limit less the margin that the host keeps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEverySideStepOfTheGlobalMapWithSixSidesFitsALine()
    {
        GameMap global = GameMapLoader.Load(PackFolder.Root(), "global");
        var hosted = new HostedMatch(global, SessionTestHarness.SeatsFor("AAAAAA"), 1, new SeededRandomSources());
        MatchView view = AllSidesView.For(global, hosted.State);
        var step = new ReplayStepUpdate(1, 1, view)
        {
            ViewBefore = view,
            IsAllSides = true,
            Births = UnitBirths.Of(global, hosted.State, view, new Dictionary<UnitId, AgentWars.Core.State.MatchUnit>(), null),
        };

        int size = MessageCodec.Encode<HostMessage>(step).Length;

        Assert.True(size < SocketLimits.MaxLineBytes - 4096, $"A step of {size} bytes does not fit a line.");
    }
}
