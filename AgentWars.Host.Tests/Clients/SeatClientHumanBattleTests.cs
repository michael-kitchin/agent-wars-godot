using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Core.Units;
using AgentWars.Host.Clients;
using AgentWars.Host.Sessions;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests that a human seat fights a battle through the seat client.</summary>
/// <remarks>
/// <para>Purpose: The client's battle screen sends the offer's answer, the orders of each beat and its cargo edits through the client alone, so each request and the order of the updates it reads must hold.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class SeatClientHumanBattleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumanVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private SessionTestHarness Harness() =>
        new(maps.Map, "HA", turnLimit: 3, prepare: opening => BattleScenes.Contested(maps.Map, opening, HumanVersusAi, 1, 2));

    private SessionTestHarness PortHarness()
    {
        MatchState start = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell port = BattleScenes.PortHex(maps.Map, start);
        return new(maps.Map, "HA", turnLimit: 3, prepare: opening =>
        {
            MatchState state = BattleScenes.ContestedOn(opening with { Settings = opening.Settings with { Battles = HumanVersusAi } }, port, 1, 2);
            state = BattleScenes.With(state, port, 1, UnitType.Naval, UnitType.Armor, UnitType.Infantry);
            return BattleScenes.With(state, port, 2, UnitType.Armor);
        });
    }

    /// <summary>Connects a client that holds seat 1.</summary>
    /// <param name="harness">The harness.</param>
    private static async Task<SeatClient> ConnectAsync(SessionTestHarness harness)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await harness.Session.AttachAsync(connection.HostEnd, harness.Token, true);
        var client = new SeatClient(connection.ClientEnd);
        await client.ClaimAsync(new SeatId(1));
        return client;
    }

    /// <summary>Waits for an update that a condition accepts, and keeps everything it read.</summary>
    private static async Task<TUpdate> WaitForAsync<TUpdate>(SessionTestHarness harness, SeatClient client, List<ClientUpdate> read, Func<TUpdate, bool> condition)
        where TUpdate : ClientUpdate
    {
        TUpdate? found = null;
        await harness.WaitUntilAsync(() =>
        {
            while (found is null && client.TryRead(out ClientUpdate? update))
            {
                read.Add(update!);
                if (update is TUpdate typed && condition(typed))
                {
                    found = typed;
                }
            }

            return found is not null;
        });
        return found!;
    }

    /// <summary>Plays turn 1 up to the first beat of the battle the human chose.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="client">The client.</param>
    /// <param name="read">Receives every update read.</param>
    private static async Task<BattleOffered> FightAsync(SessionTestHarness harness, SeatClient client, List<ClientUpdate> read)
    {
        await client.ReadyAsync(1, OrderSet.Empty);
        BattleOffered offer = await WaitForAsync<BattleOffered>(harness, client, read, _ => true);
        await client.ChooseBattleAsync(offer.TurnNumber, offer.Offered[0].Hex);
        await WaitForAsync<BattleArrived>(harness, client, read, update => update.View?.Beat == 1);
        return offer;
    }

    /// <summary>Finds orders for the first beat that the host accepts: one of the human's units marches one cell.</summary>
    /// <param name="harness">The harness.</param>
    private static BeatOrders AMove(SessionTestHarness harness)
    {
        Battle battle = harness.Match.State.Battle!;
        foreach (SubUnit unit in battle.SubUnits.Where(unit => unit.Owner == Owner.Of(new SeatId(1))))
        {
            foreach (HexCell to in HexGrid.Disk(unit.Cell, 1).Where(cell => cell != unit.Cell))
            {
                BeatOrders orders = BeatOrders.None with { Moves = [new BeatMove(unit.Id, to)] };
                if (harness.Match.Battles.CheckBeat(new SeatId(1), orders) is null)
                {
                    return orders;
                }
            }
        }

        throw new InvalidOperationException("No unit of the human can march one cell.");
    }

    /// <summary>The offer holds Yours, and the battle arrives before the turn that led to it.</summary>
    [Fact]
    public async Task TheBattleArrivesBeforeTheTurnThatLedToIt()
    {
        await using SessionTestHarness harness = Harness();
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];

        BattleOffered offer = await FightAsync(harness, client, read);
        ViewArrived turnTwo = await WaitForAsync<ViewArrived>(harness, client, read, update => update.View.TurnNumber == 2 && update.Playback is not null);

        Assert.False(string.IsNullOrEmpty(offer.Offered[0].Yours));
        BattleArrived first = read.OfType<BattleArrived>().First(update => update.View?.Beat == 1);
        Assert.True(read.IndexOf(first) < read.IndexOf(turnTwo), "The battle must be read before the view that carries the turn's playback.");
        Assert.Equal(turnTwo.View.TurnNumber, first.View!.StrategicTurn);
    }

    /// <summary>Ready with orders gives the next beat with a playback, and a bad order is refused so the same beat can be sent again.</summary>
    [Fact]
    public async Task ReadyWithOrdersGivesTheNextBeatAndABadOrderIsRefused()
    {
        await using SessionTestHarness harness = Harness();
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];
        await FightAsync(harness, client, read);
        BeatOrders good = AMove(harness);
        SubUnitId ghost = new(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 999), 1);

        await client.ReadyBeatAsync(1, BeatOrders.None with { Moves = [new BeatMove(ghost, good.Moves[0].To)] });
        RequestRefused refused = await WaitForAsync<RequestRefused>(harness, client, read, update => update.Reason == RejectionReason.InvalidOrders);
        await client.ReadyBeatAsync(1, good);
        BattleArrived second = await WaitForAsync<BattleArrived>(harness, client, read, update => update.View?.Beat == 2 || update.Notice?.Ended == true);

        Assert.False(string.IsNullOrEmpty(refused.Detail));
        Assert.NotNull(second.Playback);
    }

    /// <summary>A battle started from planning can be left, and the seat's next view says it fought.</summary>
    [Fact]
    public async Task ABattleStartedFromPlanningCanBeLeftAndTheViewSaysItWasFought()
    {
        await using SessionTestHarness harness = Harness();
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];
        await WaitForAsync<ViewArrived>(harness, client, read, _ => true);

        await client.StartBattleAsync(BattleScenes.Hex(maps.Map));
        await WaitForAsync<BattleArrived>(harness, client, read, update => update.View?.Beat == 1);
        await client.ExitBattleAsync();
        await WaitForAsync<BattleArrived>(harness, client, read, update => update.Notice?.Ended == true);
        ViewArrived after = await WaitForAsync<ViewArrived>(harness, client, read, update => update.View.Own.FoughtThisTurn);

        Assert.True(after.View.Own.FoughtThisTurn);
    }

    /// <summary>A cargo edit sends the same beat again with no playback, and the unit is aboard.</summary>
    [Fact]
    public async Task ACargoEditSendsTheSameBeatAgainWithNoPlayback()
    {
        await using SessionTestHarness harness = PortHarness();
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];
        await FightAsync(harness, client, read);
        Battle battle = harness.Match.State.Battle!;
        Owner me = Owner.Of(new SeatId(1));
        SubUnit ship = battle.SubUnits.First(unit => unit.Owner == me && unit.Type == UnitType.Naval);
        SubUnit passenger = battle.SubUnits.First(unit => unit.Owner == me && unit.Type == UnitType.Infantry && unit.Cell == ship.Cell && unit.EmbarkedOn is null);

        await client.EditBattleCargoAsync(ship.Cell, ship.Id, 1, passenger.Id);
        BattleArrived again = await WaitForAsync<BattleArrived>(harness, client, read, update => update.View?.Units.Any(unit => unit.Id == passenger.Id.ToString() && unit.EmbarkedOn == ship.Id.ToString()) == true);

        Assert.Equal(1, again.View!.Beat);
        Assert.Null(again.Playback);
    }
}
