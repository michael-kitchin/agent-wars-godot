using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that what a person changes around tactical battles survives a load, and that a loaded battle can be played on.</summary>
/// <remarks>
/// <para>Purpose: The file is written from a planning base or from the live state, so a battle request that forgets the keeper would be lost without an error.</para>
/// <para>When to use: Run it after a change to the keeper, to the battle requests or to what a client is sent after a claim.</para>
/// <para>Expected outcome: Each change is in a session that starts from the written file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">Loads the map.</param>
public sealed class HumanBattleLoadTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumanVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private static readonly SeatId Me = new(1);

    /// <summary>Writes a state to a match file and reads it back.</summary>
    /// <param name="state">The state.</param>
    private async Task<MatchState> ThroughAFileAsync(MatchState state)
    {
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(state);
        await database.DisposeAsync();
        return MatchStateReader.Read(database.FilePath, maps.Map);
    }

    /// <summary>Starts a session from a loaded state.</summary>
    /// <param name="loaded">The state.</param>
    private SessionTestHarness Again(MatchState loaded) => new(maps.Map, "HA", turnLimit: 3, hostSeat: 1, isLoaded: true, prepare: _ => loaded);

    /// <summary>Connects the client that the game uses and claims seat 1.</summary>
    /// <param name="harness">The session.</param>
    private static async Task<SeatClient> ConnectAsync(SessionTestHarness harness)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await harness.Session.AttachAsync(connection.HostEnd, harness.Token, true);
        var client = new SeatClient(connection.ClientEnd);
        await client.ClaimAsync(Me);
        return client;
    }

    /// <summary>Reads updates until a battle update fits.</summary>
    /// <param name="harness">The session.</param>
    /// <param name="client">The client.</param>
    /// <param name="read">Takes every update that was read.</param>
    /// <param name="condition">The condition.</param>
    private static async Task<BattleArrived> BattleAsync(SessionTestHarness harness, SeatClient client, List<ClientUpdate> read, Func<BattleArrived, bool> condition)
    {
        BattleArrived? found = null;
        await harness.WaitUntilAsync(() =>
        {
            while (found is null && client.TryRead(out ClientUpdate? update))
            {
                read.Add(update!);
                found = update is BattleArrived battle && condition(battle) ? battle : null;
            }

            return found is not null;
        });
        return found!;
    }

    /// <summary>A change of the offer setting while a model still plans is in the loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: The file is written from the planning base then, which holds only the changes that were passed to it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The loaded state and the session that starts from it have the setting off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheOfferSettingOfAPlanningSurvivesALoad()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new FakeModelCalls(async (_, _, token) =>
        {
            await gate.Task.WaitAsync(token);
            return FakeModelCalls.Text("""{"strategy":"Hold.","propaganda":"","orders":[]}""");
        });
        MatchState stored;
        await using (var harness = new ModelSessionHarness(maps.Map, "HA", calls, new ModelSessionSetup { TurnLimit = 3, WaitsForObserver = false, HostSeat = 1 }))
        {
            TestClient client = await harness.ConnectSeatedClientAsync(1);
            await client.WaitForViewAsync(_ => true);
            await client.SendAsync(new OfferBattlesRequest(false));
            await harness.WaitUntilAsync(() => !harness.Store.States[^1].Seats[0].OffersBattles);
            stored = harness.Store.States[^1];
            gate.SetResult();
        }

        MatchState loaded = await ThroughAFileAsync(stored);
        await using SessionTestHarness again = Again(loaded);

        Assert.Equal(1, loaded.TurnNumber);
        Assert.False(again.Match.State.Seats[0].OffersBattles);
    }

    /// <summary>A unit that a person loads onto a ship in a battle is aboard after a load.</summary>
    /// <remarks>
    /// <para>Purpose: A cargo edit changes the open beat without ending it, so nothing else would write it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first battle view of the loaded match has the unit aboard, on the same beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACargoEditOfAnOpenBeatSurvivesALoad()
    {
        MatchState start = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell port = BattleScenes.PortHex(maps.Map, start);
        MatchState stored;
        SubUnit ship;
        SubUnit passenger;
        await using (var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, hostSeat: 1, prepare: opening =>
        {
            MatchState state = BattleScenes.ContestedOn(opening with { Settings = opening.Settings with { Battles = HumanVersusAi } }, port, 1, 2);
            state = BattleScenes.With(state, port, 1, UnitType.Naval, UnitType.Armor, UnitType.Infantry);
            return BattleScenes.With(state, port, 2, UnitType.Armor);
        }))
        {
            TestClient client = await harness.ConnectSeatedClientAsync(1);
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
            await client.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
            await harness.WaitUntilAsync(() => harness.Match.State.Battle is not null);
            SubUnit[] own = [.. harness.Match.State.Battle!.SubUnits.Where(unit => unit.Owner == Owner.Of(Me))];
            ship = own.First(unit => unit.Type == UnitType.Naval);
            passenger = own.First(unit => unit.Type == UnitType.Infantry && unit.Cell == ship.Cell && unit.EmbarkedOn is null);

            await client.SendAsync(new BattleCargoSlotRequest(ship.Cell, ship.Id, 1, passenger.Id));
            await harness.WaitUntilAsync(() => harness.Store.States[^1].Battle?.SubUnits.Any(unit => unit.Id == passenger.Id && unit.EmbarkedOn == ship.Id) == true);
            stored = harness.Store.States[^1];
        }

        await using SessionTestHarness again = Again(await ThroughAFileAsync(stored));
        await using SeatClient returned = await ConnectAsync(again);
        BattleArrived first = await BattleAsync(again, returned, [], _ => true);

        Assert.Equal(1, first.View!.Beat);
        Assert.Equal(ship.Id.ToString(), first.View.Units.Single(unit => unit.Id == passenger.Id.ToString()).EmbarkedOn);
    }

    /// <summary>A battle saved on a later beat, with another chosen behind it, is played on by the client.</summary>
    /// <remarks>
    /// <para>Purpose: After a load the client gets no offer and no playback before the first battle view, and the host has no last battle end to repeat.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first battle view is on beat 2 with no offer before it. The beat can be readied, the battle ends with a notice, and the battle that waited opens next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleSavedOnALaterBeatIsPlayedOnAndTheWaitingOneFollows()
    {
        HexCell hex = BattleScenes.Hex(maps.Map);
        HexCell other = BattleScenes.OtherHex(maps.Map);
        var random = new SeededRandomSources();
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, random).State;
        MatchState contested = BattleScenes.Contested(maps.Map, BattleScenes.ContestedOn(opening, other, 1, 2), HumanVersusAi, 1, 2);
        MatchState started = BattleSession.Start(maps.Map, contested, hex, random).State!;
        BeatResult beat = BattleBeat.Resolve(maps.Map, started, [], random).Result!;
        MatchState later = beat.State with { Battle = beat.Battle };
        Assert.Equal(2, later.Battle!.Beat);
        await using SessionTestHarness harness = Again(await ThroughAFileAsync(later with { ChosenBattles = [other] }));
        await using SeatClient client = await ConnectAsync(harness);
        List<ClientUpdate> read = [];

        BattleArrived first = await BattleAsync(harness, client, read, _ => true);
        await client.ReadyBeatAsync(2, BeatOrders.None);
        await BattleAsync(harness, client, read, update => update.View?.Beat == 3);
        await client.ExitBattleAsync();
        BattleArrived ended = await BattleAsync(harness, client, read, update => update.Notice?.Ended == true);
        BattleArrived next = await BattleAsync(harness, client, read, update => update.View?.Beat == 1);

        Assert.Equal(2, first.View!.Beat);
        Assert.Null(first.Playback);
        Assert.DoesNotContain(read, update => update is BattleOffered);
        Assert.NotNull(ended.Notice);
        Assert.NotEqual(first.View.Id, next.View!.Id);
    }
}
