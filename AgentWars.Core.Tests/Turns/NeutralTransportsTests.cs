using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Checks how Neutral's loaded transports unload, sail or are deleted before a turn.</summary>
/// <remarks>
/// <para>Purpose: Compares <see cref="NeutralTransports"/> with the reference's preparation of 15 exported matches, and ports its tests of the landing choice and of loaded Neutral ships and air units.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The same units, cargo and standing orders as the reference, and the same choice of a landing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NeutralTransportsTests
{
    /// <summary>Describes the standing orders of a state in the layout of the export.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the type, target and two flags of each order, sorted by unit text.</para>
    /// <para>When to use: By the comparison with the export.</para>
    /// <para>Expected outcome: One text for each order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static IEnumerable<string> Standing(MatchState state) => state.StandingOrders.Values
        .Select(order => $"{order.Unit} {order.Type.ToString().ToLowerInvariant()} {order.Target?.ToString() ?? "-"} {(order.AvoidsEnemies ? 1 : 0)} {(order.EngagesEnRoute ? 1 : 0)}")
        .Order(StringComparer.Ordinal);

    /// <summary>All 15 exported preparations end as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the choice of a landing, the unloading, the march and the deletion of a ship that cannot land.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The living units, the cargo and the standing orders equal the export in every case.</para>
    /// <para>Exceptions: An assertion failure that lists the first differences.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedPreparationAgreesWithTheReference()
    {
        List<string> differences = [];
        int cases = 0;
        foreach (GoldenCase entry in ExportedSealift.Neutral())
        {
            (GameMap map, MatchState start) = CombatStates.Start(entry.Args[0], entry.Args[1].GetUInt32());
            MatchState state = CombatStates.With(map, start, entry.Answer.GetProperty("before"));
            MatchState prepared = NeutralTransports.Prepare(map, state);
            JsonElement after = entry.Answer.GetProperty("after");
            cases++;
            string units = string.Join(',', prepared.Units.Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal));
            string wantedUnits = string.Join(',', after.GetProperty("units").EnumerateArray().Select(id => id.GetString()).Order(StringComparer.Ordinal));
            string cargo = string.Join(',', prepared.Units.Where(unit => unit.Carrier is not null).Select(unit => $"{unit.Id}>{unit.Carrier}").Order(StringComparer.Ordinal));
            string wantedCargo = string.Join(',', after.GetProperty("cargo").EnumerateArray().Select(pair => $"{pair[0].GetString()}>{pair[1].GetString()}").Order(StringComparer.Ordinal));
            string[] standing = [.. Standing(prepared)];
            string[] wantedStanding = [.. after.GetProperty("standing").EnumerateArray()
                .Select(row => $"{row[0].GetString()} {row[1].GetString()} {row[2].GetString() ?? "-"} {row[3].GetInt32()} {row[4].GetInt32()}").Order(StringComparer.Ordinal)];
            if (units != wantedUnits || cargo != wantedCargo || !standing.SequenceEqual(wantedStanding))
            {
                differences.Add($"case {cases}: units {units == wantedUnits}, cargo {cargo == wantedCargo}, standing {standing.SequenceEqual(wantedStanding)} ({string.Join(';', standing.Except(wantedStanding).Take(2))} against {string.Join(';', wantedStanding.Except(standing).Take(2))})");
            }
        }

        Assert.Equal(15, cases);
        // The reference cannot measure these two ships' landings near a pentagon and deletes the ships, and the port sails them.
        NamedDifferences.Check(
            differences,
            new NamedDifference("a Neutral ship measures the distance to every landing, also near a pentagon", "case 1: units False, cargo False, standing False (a1-n15 march 810cfffffffffff 1 1 against )"),
            new NamedDifference("a Neutral ship measures the distance to every landing, also near a pentagon", "case 10: units False, cargo False, standing False (a1-n13 march 81bb3ffffffffff 1 1 against )"));
    }

    /// <summary>A loaded ship whose only landing H3 can't measure with a line sails to it and is not deleted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the corrected rule on the hexes of exported case 1, where the reference deleted the ship and its cargo.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship a1-n15 is still there and has a march to 810cfffffffffff.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipWhoseLandingHasNoLineDistanceSailsToIt()
    {
        GoldenCase entry = ExportedSealift.Neutral()[0];
        (GameMap map, MatchState start) = CombatStates.Start(entry.Args[0], entry.Args[1].GetUInt32());
        MatchState prepared = NeutralTransports.Prepare(map, CombatStates.With(map, start, entry.Answer.GetProperty("before")));

        Assert.Contains(prepared.Units, unit => unit.Id.ToString() == "a1-n15");
        Assert.Contains(Standing(prepared), row => row == "a1-n15 march 810cfffffffffff 1 1");
    }

    /// <summary>Finds a coastal hex with water beside it, and a land hex that is no landing.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases a harbor, the open water next to it and a hex where a ship cannot unload or sail.</para>
    /// <para>When to use: By the cases that use a scene.</para>
    /// <para>Expected outcome: The three hexes, the same for every call.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has none.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    private static (HexCell Coast, HexCell Water, HexCell Dry) Spots(CombatScene scene)
    {
        bool IsWater(HexCell cell) => scene.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        HexCell coast = scene.Map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
            .First(cell => HexGrid.Disk(cell, 1).Any(other => IsWater(other) && !TransportHexes.CanUnload(scene.Map, scene.State, Owner.Neutral, other)));
        HexCell water = HexGrid.Disk(coast, 1).First(other => IsWater(other) && !TransportHexes.CanUnload(scene.Map, scene.State, Owner.Neutral, other));
        HexCell dry = scene.Map.Hexes.Values.Where(hex => hex.Terrain is not (TerrainKind.Coastal or TerrainKind.Wetlands or TerrainKind.Water)).Select(hex => hex.Cell).Order()
            .First(cell => !TransportHexes.CanUnload(scene.Map, scene.State, Owner.Neutral, cell));
        return (coast, water, dry);
    }

    /// <summary>Loads a Neutral carrier with one infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the setup of the cases.</para>
    /// <para>When to use: By the cases that use a scene.</para>
    /// <para>Expected outcome: The carrier and its passenger, aboard on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    /// <param name="type">Naval or air.</param>
    /// <param name="cell">The hex.</param>
    private static (MatchUnit Carrier, MatchUnit Passenger) Load(CombatScene scene, UnitType type, HexCell cell)
    {
        MatchUnit carrier = scene.Place(0, type, cell);
        MatchUnit passenger = scene.Place(0, UnitType.Infantry, cell);
        scene.SetCarrier(passenger.Id, carrier.Id);
        return (carrier, passenger);
    }

    /// <summary>A loaded Neutral ship on a coastal hex unloads and both units defend the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's case of a loaded Neutral ship on a coastal hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The infantry has no carrier and both units hold a defend order on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedShipOnACoastalHexUnloads()
    {
        var scene = new CombatScene(3);
        (HexCell coast, _, _) = Spots(scene);
        (MatchUnit ship, MatchUnit infantry) = Load(scene, UnitType.Naval, coast);

        MatchState prepared = NeutralTransports.Prepare(scene.Map, scene.State);

        Assert.Null(prepared.Units.First(unit => unit.Id == infantry.Id).Carrier);
        Assert.All([ship.Id, infantry.Id], id =>
        {
            StandingOrder order = prepared.StandingOrders[id];
            Assert.Equal((StandingOrderType.Defend, coast), (order.Type, order.Target));
        });
    }

    /// <summary>A loaded Neutral ship on open water gets a march to a landing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's case of a loaded Neutral ship that sails to a coast. The march engages enemies on the way and goes around them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A march to a hex where the ship can unload, with the flags set, and the infantry still aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedShipOnOpenWaterGetsAMarchToALanding()
    {
        var scene = new CombatScene(3);
        (_, HexCell water, _) = Spots(scene);
        (MatchUnit ship, MatchUnit infantry) = Load(scene, UnitType.Naval, water);

        MatchState prepared = NeutralTransports.Prepare(scene.Map, scene.State);

        StandingOrder march = prepared.StandingOrders[ship.Id];
        Assert.Equal(StandingOrderType.March, march.Type);
        Assert.True(march.EngagesEnRoute);
        Assert.True(march.AvoidsEnemies);
        Assert.True(TransportHexes.CanUnload(scene.Map, prepared, Owner.Neutral, march.Target ?? water));
        Assert.Equal(ship.Id, prepared.Units.First(unit => unit.Id == infantry.Id).Carrier);
    }

    /// <summary>Neutral air cargo unloads in place and both units remain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the Neutral case of the reference's airlift tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The infantry has no carrier and both units are still Neutral's, on the same hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralAirCargoUnloadsInPlace()
    {
        var scene = new CombatScene(3);
        (_, _, HexCell dry) = Spots(scene);
        (MatchUnit air, MatchUnit infantry) = Load(scene, UnitType.Air, dry);

        MatchState prepared = NeutralTransports.Prepare(scene.Map, scene.State);

        MatchUnit landed = prepared.Units.First(unit => unit.Id == infantry.Id);
        Assert.Null(landed.Carrier);
        Assert.Equal((Owner.Neutral, dry), (landed.Owner, landed.Cell));
        Assert.Equal(dry, prepared.Units.First(unit => unit.Id == air.Id).Cell);
    }

    /// <summary>A ship with no route to a landing is deleted with its cargo, and no report names them.</summary>
    /// <remarks>
    /// <para>Purpose: The reference deletes a stranded transport without a word, and so does the port.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship, its infantry and their standing orders are gone, and no seat's report holds a loss of theirs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipWithNoRouteIsDeletedWithItsCargoAndNoReportNamesThem()
    {
        var scene = new CombatScene(3);
        (_, _, HexCell dry) = Spots(scene);
        (MatchUnit ship, MatchUnit infantry) = Load(scene, UnitType.Naval, dry);
        MatchState state = scene.State with { StandingOrders = scene.State.StandingOrders.SetItem(infantry.Id, NewUnitOrders.Defend(infantry.Id, Owner.Neutral, dry, 1)) };

        MatchState prepared = NeutralTransports.Prepare(scene.Map, state);
        TurnResult played = StrategicTurn.Resolve(state, scene.Map, new Dictionary<SeatId, OrderSet>(), new SeededRandomSources());

        Assert.DoesNotContain(prepared.Units, unit => unit.Id == ship.Id || unit.Id == infantry.Id);
        Assert.DoesNotContain(prepared.StandingOrders.Keys, unit => unit == ship.Id || unit == infantry.Id);
        Assert.All(played.Reports, report => Assert.DoesNotContain(report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses), loss => loss.Unit == ship.Id || loss.Unit == infantry.Id));
    }

    /// <summary>A hex held by any seat counts as occupied, whatever the kind of seat.</summary>
    /// <remarks>
    /// <para>Purpose: With two human seats and an AI seat, an empty landing is preferred to one that any of them holds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: When a seat's unit stands on the chosen landing, the ship picks another one, for each of the three seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALandingHeldByAnySeatCountsAsOccupied()
    {
        foreach (int seat in new[] { 1, 2, 3 })
        {
            var scene = new CombatScene([SeatKind.Human, SeatKind.Human, SeatKind.Ai]);
            (_, HexCell water, _) = Spots(scene);
            (MatchUnit ship, _) = Load(scene, UnitType.Naval, water);
            HexCell chosen = NeutralTransports.Prepare(scene.Map, scene.State).StandingOrders[ship.Id].Target ?? water;
            scene.Place(seat, UnitType.Infantry, chosen);

            StandingOrder again = NeutralTransports.Prepare(scene.Map, scene.State).StandingOrders[ship.Id];

            Assert.NotEqual(chosen, again.Target);
            Assert.True(again.AvoidsEnemies);
        }
    }

    /// <summary>Makes the three landings of the choice cases.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cases name hexes by their distance, so each case builds hexes of its own and the functions say how far and how long.</para>
    /// <para>When to use: By the cases of the landing choice.</para>
    /// <para>Expected outcome: Two distinct hexes next to each other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (HexCell First, HexCell Second) Pair()
    {
        HexCell[] ring = [.. HexGrid.Disk(HexCell.Parse("8001fffffffffff"), 1)];
        return (ring[0], ring[1]);
    }

    /// <summary>An empty landing beats a closer occupied one when both have routes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference's landing tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The empty landing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyLandingBeatsACloserOccupiedOne()
    {
        (HexCell occupied, HexCell empty) = Pair();
        NeutralLanding? choice = NeutralTransports.ChooseLanding([new NeutralLanding(occupied, true), new NeutralLanding(empty, false)], cell => cell == occupied ? 1 : 4, 2, _ => 2);

        Assert.Equal(new NeutralLanding(empty, false), choice);
    }

    /// <summary>An occupied landing wins when no empty one has a route.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the reference's landing tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The occupied landing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOccupiedLandingWinsWhenNoEmptyOneHasARoute()
    {
        (HexCell empty, HexCell occupied) = Pair();
        NeutralLanding? choice = NeutralTransports.ChooseLanding([new NeutralLanding(empty, false), new NeutralLanding(occupied, true)], _ => 1, 2, landing => landing.IsOccupied ? 3 : null);

        Assert.Equal(new NeutralLanding(occupied, true), choice);
    }

    /// <summary>A farther hex with a shorter route is not skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the reference's landing tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fast landing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFartherHexWithAShorterRouteIsNotSkipped()
    {
        (HexCell slow, HexCell fast) = Pair();
        NeutralLanding? choice = NeutralTransports.ChooseLanding([new NeutralLanding(slow, false), new NeutralLanding(fast, false)], cell => cell == slow ? 2 : 4, 2, landing => landing.Cell == slow ? 5 : 2);

        Assert.Equal(new NeutralLanding(fast, false), choice);
    }

    /// <summary>No landing is chosen when nothing has a route, and one that cannot be measured is skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case of the reference's landing tests, and the skip of a pair that H3 cannot measure.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoLandingIsChosenWhenNothingHasARoute()
    {
        (HexCell empty, HexCell occupied) = Pair();
        NeutralLanding[] landings = [new NeutralLanding(empty, false), new NeutralLanding(occupied, true)];

        Assert.Null(NeutralTransports.ChooseLanding(landings, _ => 1, 2, _ => null));
        Assert.Null(NeutralTransports.ChooseLanding(landings, _ => null, 2, _ => 1));
    }
}
