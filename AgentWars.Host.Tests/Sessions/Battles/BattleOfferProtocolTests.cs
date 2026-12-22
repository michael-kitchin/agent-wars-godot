using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks the offers of tactical battles and the choices about them over both transports.</summary>
/// <remarks>
/// <para>Purpose: Proves that an offer reaches the human who is asked, that each kind of wrong choice is refused, that a dropped human ignores its offer, and that a local observer answers an offer between AI seats.</para>
/// <para>When to use: Run by the test runner, in process and over a socket.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleOfferProtocolTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The names of the transports the cases run over.</summary>
    public static TheoryData<string> Topologies => ["inProcess", "socket"];

    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private static ITestTopology TopologyOf(string name) => name == "socket" ? new SocketTopology() : new InProcessTopology();

    private SessionTestHarness Harness(string name, string seats, BattleSettings settings, params int[] fighters) =>
        new(maps.Map, seats, turnLimit: 3, topology: TopologyOf(name), prepare: opening => BattleScenes.Contested(maps.Map, opening, settings, fighters));

    /// <summary>Sets the pause for a drop to the matches where every seat is human.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test drop its only human and still see the match go on.</para>
    /// <para>When to use: In a state for a match with an AI seat.</para>
    /// <para>Expected outcome: The state with the changed option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static AgentWars.Core.State.MatchState AllHumanPause(AgentWars.Core.State.MatchState state) =>
        state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PauseOnDisconnect = AgentWars.Core.State.PauseOnDisconnect.AllHumanOnly } } };

    /// <summary>The asked human gets the offer and its choice starts the battle.</summary>
    /// <remarks>
    /// <para>Purpose: An offer travels to the seat, and a Fight answer holds the hex for a battle.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The offer names the other side, and the match has a battle on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task TheAskedHumanGetsTheOfferAndItsChoiceStartsTheBattle(string name)
    {
        await using SessionTestHarness harness = Harness(name, "HA", HumansVersusAi, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));

        Assert.Single(offer.Offered);
        Assert.Equal(BattleScenes.Hex(maps.Map), offer.Offered[0].Hex);
        Assert.NotEmpty(offer.Offered[0].Others);
        await harness.WaitUntilAsync(() => harness.Match.State.Battle?.Hex == BattleScenes.Hex(maps.Map));
    }

    /// <summary>The offer holds the chooser's own units, and the hexes that only the world map can resolve.</summary>
    /// <remarks>
    /// <para>Purpose: The list shows a Yours column and a part for hexes that cannot be fought, as the reference does, and nothing that the chooser cannot see.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The fought hex has Yours. A hex of three sides is in the world map part. A hex between two other sides that the seat does not see is in neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task TheOfferHoldsYoursAndTheHexesForTheWorldMap(string name)
    {
        HexCell three = BattleScenes.OtherHex(maps.Map);
        HexCell unseen = maps.Map.Hexes.Values.Where(hex => hex.Terrain == Core.Terrain.TerrainKind.Plains).Select(hex => hex.Cell).Order().Last();
        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, topology: TopologyOf(name), prepare: opening =>
            BattleScenes.ContestedOn(BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2), three, 1, 2, 3), unseen, 2, 3));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await third.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, null));

        Assert.Equal(BattleScenes.Hex(maps.Map), Assert.Single(offer.Offered).Hex);
        Assert.False(string.IsNullOrEmpty(offer.Offered[0].Yours));
        OfferedHex world = Assert.Single(offer.WorldMapOnly);
        Assert.Equal(three, world.Hex);
        Assert.Equal(2, world.Others.Length);
        Assert.False(string.IsNullOrEmpty(world.Yours));
        Assert.DoesNotContain(offer.WorldMapOnly, row => row.Hex == unseen);
    }

    /// <summary>Ignoring an offer lets the turn go on with no battle.</summary>
    /// <remarks>
    /// <para>Purpose: A null choice is Ignore.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The match reaches turn 2 with no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task IgnoringAnOfferLetsTheTurnGoOn(string name)
    {
        await using SessionTestHarness harness = Harness(name, "HA", HumansVersusAi, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForAsync<BattleOfferUpdate>(_ => true);

        await client.SendAsync(new BattleChoiceRequest(1, null));

        await client.WaitForViewAsync(update => update.View.TurnNumber == 2);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A wrong choice is refused with its own reason.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that is not offered, a stale turn and a choice with no offer open are each refused.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The three reasons, and the offer stays open for the right answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AWrongChoiceIsRefusedForItsReason(string name)
    {
        await using SessionTestHarness harness = Harness(name, "HA", HumansVersusAi, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new BattleChoiceRequest(1, null));
        RequestRejected none = await client.WaitForAsync<RequestRejected>(_ => true);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        HexCell other = maps.Map.Hexes.Keys.Order().First(cell => cell != offer.Offered[0].Hex);

        await client.SendAsync(new BattleChoiceRequest(1, other));
        RequestRejected notOffered = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NoBattleOffer && rejected != none);
        await client.SendAsync(new BattleChoiceRequest(7, null));
        RequestRejected stale = await client.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.StaleTurn);

        Assert.Equal(RejectionReason.NoBattleOffer, none.Reason);
        Assert.NotNull(notOffered);
        Assert.NotNull(stale);
        Assert.NotNull(harness.Match.Battles.Asking);
    }

    /// <summary>A seat that is not asked has no offer to answer.</summary>
    /// <remarks>
    /// <para>Purpose: Humans answer one at a time, so the second human is refused until the first has answered.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The second human's choice is refused with no offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ASeatThatIsNotAskedIsRefused(string name)
    {
        await using SessionTestHarness harness = Harness(name, "HH", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForAsync<BattleOfferUpdate>(_ => true);

        await second.SendAsync(new BattleChoiceRequest(1, BattleScenes.Hex(maps.Map)));

        RequestRejected refused = await second.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NoBattleOffer);
        Assert.NotNull(refused);
    }

    /// <summary>A human who dropped counts as ignoring its offer.</summary>
    /// <remarks>
    /// <para>Purpose: A vacant seat must not hold the turn.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The match passes turn 1 with no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The transport.</param>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task ADroppedHumansOfferCountsAsIgnore(string name)
    {
        // The match would wait for the only player, so the pause is left to matches where every seat is human.
        await using SessionTestHarness harness = new(maps.Map, "HA", turnLimit: 3, topology: TopologyOf(name), prepare: opening => AllHumanPause(BattleScenes.Contested(maps.Map, opening, HumansVersusAi, 1, 2)));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForAsync<BattleOfferUpdate>(_ => true);

        await client.DisposeAsync();

        // The vacant seat holds no later turn either, so the match may already have run past turn 2.
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber >= 2);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A local observer may fight or ignore the offer between AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: With no human playing, the observer answers.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Fight holds the hex for a battle. Ignore lets the turn go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fight">Whether the observer fights.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ALocalObserverFightsOrIgnoresTheOfferBetweenAiSeats(bool fight)
    {
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, waitsForObserver: true, prepare: opening => BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off), 1, 2));
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await observer.WaitForAsync<BattleOfferUpdate>(_ => true);

        await observer.SendAsync(new BattleChoiceRequest(1, fight ? offer.Offered[0].Hex : null));

        if (fight)
        {
            await harness.WaitUntilAsync(() => harness.Match.State.Battle is not null);
        }
        else
        {
            await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);
            Assert.Null(harness.Match.State.Battle);
        }
    }

    /// <summary>A match with the battles off sends no battle message.</summary>
    /// <remarks>
    /// <para>Purpose: A client of the preview, which knows no battle message, must never get one over a socket.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Two humans on a contested hex play the turn, and no offer reaches either.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BattlesOffSendNothingNew()
    {
        await using SessionTestHarness harness = Harness("socket", "HH", BattleSettings.Off, 1, 2);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await second.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.DoesNotContain(first.Received, message => message is BattleOfferUpdate);
        Assert.DoesNotContain(second.Received, message => message is BattleOfferUpdate);
        foreach (HostMessage message in first.Received.Concat(second.Received))
        {
            Assert.IsNotType<BattleUpdate>(message);
            string json = System.Text.Encoding.UTF8.GetString(MessageCodec.Encode(message));
            Assert.DoesNotContain("\"inBattle\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"waiting\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"kind\":\"battle", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"activeBattle\":{", json, StringComparison.Ordinal);
        }
    }
}
