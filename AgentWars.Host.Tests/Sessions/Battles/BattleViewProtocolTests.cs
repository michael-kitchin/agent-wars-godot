using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Host.Sessions;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks what clients are sent of a battle, in process and over a socket.</summary>
/// <remarks>
/// <para>Purpose: A party and a watcher get the update that the views rule gives them, the seat list names who fights and who waits, and a message survives the codec.</para>
/// <para>When to use: Run by the test runner, with the in-process and the socket topology.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleViewProtocolTests(MapFixture maps) : IClassFixture<MapFixture>
{
    public static TheoryData<string> Topologies => ["inProcess", "socket"];

    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private static ITestTopology TopologyOf(string name) => name == "socket" ? new SocketTopology() : new InProcessTopology();

    /// <summary>Starts a battle between seat 1 and seat 2 with seat 3 as a watcher, and returns the clients.</summary>
    private async Task<(SessionTestHarness Harness, TestClient Party, TestClient Watcher)> StartAsync(string topology)
    {
        var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, topology: TopologyOf(topology), prepare: opening => BattleScenes.Contested(maps.Map, opening, HumansVersusAi, 1, 2));
        TestClient party = await harness.ConnectSeatedClientAsync(1);
        TestClient watcher = await harness.ConnectSeatedClientAsync(3);
        await watcher.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await party.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await party.WaitForAsync<BattleOfferUpdate>(_ => true);
        await party.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        return (harness, party, watcher);
    }

    /// <summary>The party and the watcher each get the update that the rule gives their seat.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task EachClientGetsTheUpdateOfItsSeat(string topology)
    {
        (SessionTestHarness harness, TestClient party, TestClient watcher) = await StartAsync(topology);
        await using (harness)
        await using (party)
        await using (watcher)
        {
            BattleUpdate own = await party.WaitForAsync<BattleUpdate>(update => update.View is not null);
            BattleUpdate other = await watcher.WaitForAsync<BattleUpdate>(_ => true);

            BattleSight expectedOwn = BattleViews.For(maps.Map, harness.Match.State, new SeatId(1))!;
            BattleSight expectedOther = BattleViews.For(maps.Map, harness.Match.State, new SeatId(3))!;
            Assert.Equal(MessageCodec.Encode(new BattleUpdate(expectedOwn.View, expectedOwn.Notice, null)), MessageCodec.Encode(own with { Playback = null }));
            Assert.Equal(MessageCodec.Encode(new BattleUpdate(expectedOther.View, expectedOther.Notice, null)), MessageCodec.Encode(other with { Playback = null }));
            Assert.Equal(expectedOther.Sees, other.View is not null);
        }
    }

    /// <summary>The seat list names the parties and the seat that waits.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task TheSeatListNamesWhoFightsAndWhoWaits(string topology)
    {
        (SessionTestHarness harness, TestClient party, TestClient watcher) = await StartAsync(topology);
        await using (harness)
        await using (party)
        await using (watcher)
        {
            SeatViewUpdate update = await watcher.WaitForViewAsync(view => view.Seats.Any(seat => seat.Phase == SeatPhase.InBattle));

            Assert.Equal([SeatPhase.InBattle, SeatPhase.InBattle, SeatPhase.Waiting], update.Seats.Select(seat => seat.Phase));
            Assert.NotNull(update.View.ActiveBattle);
        }
    }

    /// <summary>A battle update with a real beat's playback survives the codec.</summary>
    [Fact]
    public void ABattleUpdateRoundTripsThroughTheCodec()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "AA", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        match.Adopt(BattleSession.Start(maps.Map, match.State, BattleScenes.Hex(maps.Map), new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start."));
        match.Battles.CommitBeat(new SeatId(1), BeatOrders.None);
        match.Battles.CommitBeat(new SeatId(2), BeatOrders.None);
        BeatPlayback playback = match.Battles.ResolveBeat().Playback ?? throw new InvalidOperationException("The beat gave no playback.");
        BattleView view = BattleViews.For(maps.Map, match.State, null)?.View ?? throw new InvalidOperationException("The battle ended.");
        var update = new BattleUpdate(view, null, playback);

        BattleUpdate decoded = Assert.IsType<BattleUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));

        Assert.Equal(MessageCodec.Encode<HostMessage>(update), MessageCodec.Encode<HostMessage>(decoded));
        Assert.Equal(view.Units.Length, decoded.View!.Units.Length);
        Assert.NotNull(decoded.Playback);
    }
}
