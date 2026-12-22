using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that a match saved by an earlier build loads and plays on by the corrected rules.</summary>
/// <remarks>
/// <para>Purpose: A file can hold a state that the corrected rules no longer make: an AI unit off its ship in open water, an operation on its way to a city that a hidden unit defends, or a world state that a refused beat changed. The match goes on from that state, and nothing is repaired.</para>
/// <para>When to use: Run it after a change of a rule that a saved match could have been written under.</para>
/// <para>Expected outcome: Each state is in the loaded match as it was stored, and the next turn or beat resolves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">Loads the map.</param>
public sealed class EarlierMatchLoadTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumanVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private MatchState Opening(string seats) => new HostedMatch(maps.Map, SessionTestHarness.SeatsFor(seats), 1, new SeededRandomSources()).State;

    /// <summary>An AI infantry unit that stands on a water hex off its ship stays there after a load, and the next turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The corrected unloading rule makes no such state, so the file proves that a load repairs nothing and does not fail.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The loaded unit is on the same hex, and the match plays the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAiInfantryUnitOnWaterStaysThereAndTheNextTurnResolves()
    {
        HexCell water = maps.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Water).Select(hex => hex.Cell).Order().First();
        MatchState stored = BattleScenes.With(Opening("AA"), water, 2, UnitType.Infantry);
        UnitId stranded = stored.Units[^1].Id;

        MatchState loaded = await LoadedFiles.ThroughAFileAsync(maps.Map, stored);
        await using SessionTestHarness harness = LoadedFiles.Again(maps.Map, loaded, "AA", loaded.TurnNumber + 1);
        MatchState final = await harness.Running;

        Assert.Equal(water, loaded.Units.Single(unit => unit.Id == stranded).Cell);
        Assert.True(final.TurnNumber > loaded.TurnNumber);
    }

    /// <summary>An air operation on its way to a city that a unit the seat cannot see defends goes on after a load.</summary>
    /// <remarks>
    /// <para>Purpose: With fog on the operation is planned with the units in sight, so it stays on its way, where the earlier build ended it because it read the hidden defender.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The operation is in the loaded memory as stored. After one turn it is still the same operation in transit, with its infantry aboard its carrier, because the seat sees no defender. With the same defender in sight the same stored operation ends and the infantry is unloaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAirOperationInTransitToACityWithAHiddenDefenderGoesOnAfterTheLoad()
    {
        MatchState opening = Opening("AA");
        MatchState fogged = opening with { Settings = opening.Settings with { FogOfWar = true } };
        SeatId seat = fogged.Seats[1].Id;
        HexCell home = fogged.Control.Where(pair => pair.Value == Owner.Of(seat) && fogged.Infrastructure.GetValueOrDefault(pair.Key).Airports > 0).Select(pair => pair.Key).Order().First();
        fogged = BattleScenes.With(fogged, home, 2, UnitType.Air, UnitType.Infantry);
        FrozenSet<HexCell> sight = SeatPerspective.For(maps.Map, fogged, seat).Visible;
        HexCell city = maps.Map.Hexes.Values.Where(hex => hex.Infrastructure.UrbanCells > 0 && !sight.Contains(hex.Cell)).Select(hex => hex.Cell).Order().First();
        fogged = fogged with { Control = fogged.Control.SetItem(city, Owner.Of(fogged.Seats[0].Id)) };
        fogged = BattleScenes.With(fogged, city, 1, UnitType.Infantry);
        MatchUnit defender = fogged.Units[^1];
        MatchUnit carrier = fogged.Units[^3];
        MatchUnit infantry = fogged.Units[^2] with { Carrier = carrier.Id };
        fogged = fogged with { Units = [.. fogged.Units.Select(unit => unit.Id == infantry.Id ? infantry : unit)] };
        var operation = new Operation { Id = "seat2-op1", Method = OperationMethod.Air, Objective = defender.Cell, Muster = home, Units = [infantry.Id], Carriers = [carrier.Id], Phase = OperationPhase.Transit, Source = OperationSource.Commander, LaunchedTurn = 1, PhaseTurn = 1 };
        MatchState stored = fogged.WithSeat(seat, own => own with { Memory = own.Memory with { Operations = [operation] }, Intel = own.Intel with { Hexes = own.Intel.Hexes.SetItem(city, new HexIntel(false, 1)) } });
        Assert.False(SeatPerspective.For(maps.Map, stored, seat).Visible.Contains(defender.Cell), "The defender must be out of sight.");

        MatchState loaded = await LoadedFiles.ThroughAFileAsync(maps.Map, stored);
        Dictionary<SeatId, OrderSet> orders = loaded.Seats.ToDictionary(own => own.Id, _ => OrderSet.Empty);
        TurnResult result = StrategicTurn.Resolve(loaded, maps.Map, orders, new SeededRandomSources(), new HashSet<SeatId> { seat });

        Operation reloaded = loaded.Seats[1].Memory.Operations.Single();
        Assert.Equal((operation.Id, operation.Method, operation.Objective, operation.Muster, operation.Phase, operation.PhaseTurn), (reloaded.Id, reloaded.Method, reloaded.Objective, reloaded.Muster, reloaded.Phase, reloaded.PhaseTurn));
        Assert.Equal(operation.Units.AsEnumerable(), reloaded.Units.AsEnumerable());
        Assert.Equal(operation.Carriers.AsEnumerable(), reloaded.Carriers.AsEnumerable());
        // The seat cannot see the defender, so the drop is still legal as far as it knows: the operation stays in transit with its infantry aboard.
        Operation kept = Assert.Single(result.State.Seats[1].Memory.Operations);
        Assert.Equal((operation.Id, OperationPhase.Transit), (kept.Id, kept.Phase));
        Assert.Equal(carrier.Id, result.State.Units.Single(unit => unit.Id == infantry.Id).Carrier);

        // With the defender in sight the same stored operation ends and unloads its infantry, which is what the earlier build did for a defender nobody saw.
        MatchState seen = loaded with { Settings = loaded.Settings with { FogOfWar = false } };
        TurnResult withSight = StrategicTurn.Resolve(seen, maps.Map, orders, new SeededRandomSources(), new HashSet<SeatId> { seat });
        Assert.Empty(withSight.State.Seats[1].Memory.Operations);
        Assert.Null(withSight.State.Units.Single(unit => unit.Id == infantry.Id).Carrier);
    }

    /// <summary>Makes the state that a refused beat of the earlier build left: a battle on beat 2 with a unit fewer in the world than when the battle began.</summary>
    /// <param name="random">The match's randomness.</param>
    private MatchState BattleOnBeatTwoWithTheWorldChanged(IRandomSources random)
    {
        HexCell hex = BattleScenes.Hex(maps.Map);
        HexCell other = BattleScenes.OtherHex(maps.Map);
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, random).State;
        MatchState contested = BattleScenes.Contested(maps.Map, BattleScenes.ContestedOn(opening, other, 1, 2), HumanVersusAi, 1, 2);
        MatchState started = BattleSession.Start(maps.Map, contested, hex, random).State!;
        BeatResult beat = BattleBeat.Resolve(maps.Map, started, [], random).Result!;
        MatchState later = beat.State with { Battle = beat.Battle };
        Assert.Equal(2, later.Battle!.Beat);
        MatchUnit missing = later.Units.First(unit => unit.Cell != hex && unit.Cell != other && unit.Owner.Seat == later.Seats[1].Id);
        return later with
        {
            ChosenBattles = [other],
            Units = [.. later.Units.Where(unit => unit.Id != missing.Id)],
        };
    }

    /// <summary>A battle on beat 2 whose world was changed by a refused beat loads as stored, and beat 2 resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The earlier build let a refused beat change the world state. A load goes on from that state and repairs nothing.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The loaded state has the same rubble and units as the stored one, beat 2 is offered, and after beat 2 the battle opens beat 3 or ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleWhoseWorldARefusedBeatChangedLoadsAsStoredAndBeatTwoResolves()
    {
        MatchState stored = BattleOnBeatTwoWithTheWorldChanged(new SeededRandomSources());

        MatchState loaded = await LoadedFiles.ThroughAFileAsync(maps.Map, stored);
        await using SessionTestHarness harness = LoadedFiles.Again(maps.Map, loaded);
        await using SeatClient client = await LoadedFiles.ConnectAsync(harness);
        List<ClientUpdate> read = [];
        BattleArrived first = await LoadedFiles.BattleAsync(harness, client, read, _ => true);
        await client.ReadyBeatAsync(2, BeatOrders.None);
        BattleArrived next = await LoadedFiles.BattleAsync(harness, client, read, update => update.View?.Beat == 3 || update.Notice?.Ended == true);

        Assert.Equal(stored.Rubble, loaded.Rubble);
        Assert.Equal(stored.Units.Select(unit => unit.Id), loaded.Units.Select(unit => unit.Id));
        Assert.Equal(2, first.View!.Beat);
        Assert.True(next.View?.Beat == 3 || next.Notice?.Ended == true);
    }

    /// <summary>A beat that is refused after a load changes nothing, and the corrected beat then resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The loaded match refuses a beat as the corrected rule says, with the world state as the load made it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A move of a unit that is not in the battle is refused, the match's state is the loaded one, and the same beat with no orders resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABeatRefusedAfterALoadChangesNothingAndTheCorrectedBeatResolves()
    {
        MatchState stored = BattleOnBeatTwoWithTheWorldChanged(new SeededRandomSources());
        MatchState loaded = await LoadedFiles.ThroughAFileAsync(maps.Map, stored);
        await using SessionTestHarness harness = LoadedFiles.Again(maps.Map, loaded);
        await using SeatClient client = await LoadedFiles.ConnectAsync(harness);
        List<ClientUpdate> read = [];
        BattleArrived first = await LoadedFiles.BattleAsync(harness, client, read, _ => true);
        MatchState before = harness.Match.State;
        SubUnitId ghost = new(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 999), 1);
        BeatMove move = new(ghost, first.View!.Units.First().Cell);

        await client.ReadyBeatAsync(2, BeatOrders.None with { Moves = [move] });
        await harness.WaitUntilAsync(() =>
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                read.Add(update!);
            }

            return read.OfType<RequestRefused>().Any();
        });
        Assert.Same(before, harness.Match.State);
        await client.ReadyBeatAsync(2, BeatOrders.None);
        BattleArrived next = await LoadedFiles.BattleAsync(harness, client, read, update => update.View?.Beat == 3 || update.Notice?.Ended == true);

        Assert.Equal(RejectionReason.InvalidOrders, read.OfType<RequestRefused>().Single().Reason);
        Assert.True(next.View?.Beat == 3 || next.Notice?.Ended == true);
    }
}
