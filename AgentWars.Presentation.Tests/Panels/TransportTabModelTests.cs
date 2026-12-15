using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the Transport tab of the stack callout.</summary>
/// <remarks>
/// <para>Purpose: The reference shows the tab only where a ship or an air unit can take cargo, and its slots follow the host rules.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The rows, slots, options and switches read as the reference reads them, and nothing is offered that the host would refuse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class TransportTabModelTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public TransportTabModelTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes the planning state of seat 1 with its own units replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Every test places a few units on one hex.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the state and the units in the order that they were asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex of the units.</param>
    /// <param name="units">The unit types and the number of the carrier that holds each, or 0.</param>
    private (GameMap Map, MatchState State, UnitId[] Ids) Place(Func<GameMap, HexCell> cell, params (UnitType Type, int Carrier)[] units)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState planned = PlanningState.From(map, OpeningMatch.ViewOf(map, opening, 1));
        SideCode side = planned.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1))).Id.Side;
        HexCell at = cell(map);
        UnitId[] ids = [.. units.Select((entry, index) => new UnitId(side, entry.Type, 900 + index))];
        MatchUnit[] placed = [.. units.Select((entry, index) => new MatchUnit(ids[index], Owner.Of(new SeatId(1)), at, new UnitOrigin(at, null, TerrainKind.Plains, false), index) { Carrier = entry.Carrier > 0 ? ids[entry.Carrier - 1] : null })];
        MatchState state = planned with { Units = [.. planned.Units.Where(unit => unit.Owner != Owner.Of(new SeatId(1))), .. placed] };
        return (map, state, ids);
    }

    /// <summary>Finds a coastal hex, where the seat may always board and unload.</summary>
    /// <remarks>
    /// <para>Purpose: The simplest hex where a ship takes cargo.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The first coastal hex in cell order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    private static HexCell Coast(GameMap map) => map.Hexes.Values.OrderBy(hex => hex.Cell).First(hex => hex.Terrain == TerrainKind.Coastal).Cell;

    /// <summary>Finds an open sea hex without a port.</summary>
    /// <remarks>
    /// <para>Purpose: A ship at sea may not change its cargo.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A water hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    private static HexCell Sea(GameMap map) => map.Hexes.Values.OrderBy(hex => hex.Cell).First(hex => hex.Terrain == TerrainKind.Water && hex.Infrastructure.Seaports == 0).Cell;

    /// <summary>Finds a land hex with no seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Air units load anywhere.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A plains hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    private static HexCell Inland(GameMap map) => map.Hexes.Values.OrderBy(hex => hex.Cell).First(hex => hex.Terrain == TerrainKind.Plains && hex.Infrastructure.Seaports == 0).Cell;

    /// <summary>A ship in a coastal hex shows four slots and offers the infantry and armor there.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists every land unit of the seat in the hex, armor first.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One row with four enabled slots, and the landing buttons off while the slots are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipAtACoastHasFourSlotsAndOffersEveryLandUnit()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Coast, (UnitType.Naval, 0), (UnitType.Infantry, 0), (UnitType.Armor, 0));
        TransportTabModel model = TransportTabModel.Create(map, state, new SeatId(1), Coast(map))!;
        TransportRow row = Assert.Single(model.Rows);
        Assert.Equal(ids[0], row.Carrier);
        Assert.Equal(4, row.Slots.Length);
        Assert.All(row.Slots, slot => Assert.False(slot.Disabled || slot.DebarkEnabled));
        Assert.Equal([ids[2], ids[1]], row.Slots[0].Options);
        Assert.Null(row.DisabledReason);
    }

    /// <summary>An armor unit fills its slot and the one after it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the armor in its second slot too, and takes no edit there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Slot 2 is covered, off, and has no options, and slot 1 may be landed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorTakesTwoSlotsAndTheSecondOneIsOffAndEmpty()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Coast, (UnitType.Naval, 0), (UnitType.Armor, 1), (UnitType.Infantry, 0));
        TransportRow row = TransportTabModel.Create(map, state, new SeatId(1), Coast(map))!.Rows[0];
        Assert.Equal(ids[1], row.Slots[0].Unit);
        Assert.True(row.Slots[0].DebarkEnabled);
        Assert.Equal(ids[1], row.Slots[1].CoveredBy);
        Assert.True(row.Slots[1].Disabled);
        Assert.False(row.Slots[1].DebarkEnabled);
        Assert.Empty(row.Slots[1].Options);
        Assert.Null(row.Slots[2].Unit);
        Assert.False(row.Slots[2].Disabled);
    }

    /// <summary>An air unit shows two slots and offers infantry only, anywhere.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives an air unit a row while infantry stands with it, with its lists always on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two slots, only the infantry offered even with armor and a ship around, and no reason for being off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitHasTwoSlotsAndTakesInfantryOnly()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Inland, (UnitType.Air, 0), (UnitType.Infantry, 0), (UnitType.Armor, 0));
        TransportRow row = TransportTabModel.Create(map, state, new SeatId(1), Inland(map))!.Rows[0];
        Assert.True(row.IsAir);
        Assert.Equal(2, row.Slots.Length);
        Assert.Equal([ids[1]], row.Slots[0].Options);
        Assert.False(row.Slots[0].Disabled);
        Assert.Null(row.DisabledReason);
        (GameMap sameMap, MatchState withShip, _) = Place(Coast, (UnitType.Naval, 0), (UnitType.Air, 0), (UnitType.Infantry, 0), (UnitType.Armor, 0));
        TransportRow plane = TransportTabModel.Create(sameMap, withShip, new SeatId(1), Coast(sameMap))!.Rows.Single(candidate => candidate.IsAir);
        Assert.Single(plane.Slots[0].Options);
    }

    /// <summary>Where the seat may not board, the lists are off and the reason is given.</summary>
    /// <remarks>
    /// <para>Purpose: The host refuses the edit with these sentences, and the tab says so up front.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At sea the reason reads that assignments cannot change while at sea, and the landing buttons are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShipAtSeaOrAtAnInlandHexHasItsListsOffWithTheReason()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Sea, (UnitType.Naval, 0), (UnitType.Infantry, 1));
        TransportRow row = TransportTabModel.Create(map, state, new SeatId(1), Sea(map))!.Rows[0];
        Assert.Equal(BoardingRules.AtSea, row.DisabledReason);
        Assert.All(row.Slots, slot => Assert.True(slot.Disabled));
        Assert.All(row.Slots, slot => Assert.False(slot.DebarkEnabled));
    }

    /// <summary>A unit that is aboard one ship is offered by the other ships too.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists every land unit of the hex, and choosing it moves it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both ships offer the infantry that sits in the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitInAnotherCarriersSlotIsStillOffered()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Coast, (UnitType.Naval, 0), (UnitType.Naval, 0), (UnitType.Infantry, 1));
        TransportTabModel model = TransportTabModel.Create(map, state, new SeatId(1), Coast(map))!;
        Assert.Equal(ids[2], model.Rows[0].Slots[0].Unit);
        Assert.Contains(ids[2], model.Rows[1].Slots[0].Options);
        Assert.Equal([ids[2]], model.Aboard);
    }

    /// <summary>The tab is missing where the reference has none.</summary>
    /// <remarks>
    /// <para>Purpose: It shows only for the seat s own carriers with something to load, or with cargo aboard.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for an observer, for a hex with only land units, and for a hex where the seat has no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoCarrierNoLandUnitAnObserverAndAnEnemyPileHaveNoTab()
    {
        (GameMap map, MatchState state, _) = Place(Coast, (UnitType.Infantry, 0), (UnitType.Armor, 0));
        Assert.Null(TransportTabModel.Create(map, state, new SeatId(1), Coast(map)));
        (GameMap withShip, MatchState shipState, _) = Place(Coast, (UnitType.Naval, 0));
        Assert.Null(TransportTabModel.Create(withShip, shipState, new SeatId(1), Coast(withShip)));
        Assert.Null(TransportTabModel.Create(withShip, shipState, null, Coast(withShip)));
        Assert.Null(TransportTabModel.Create(withShip, shipState, new SeatId(2), Coast(withShip)));
    }

    /// <summary>A ship that already carries a unit keeps its tab.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the section while anyone is aboard, so they can be landed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row shows the unit in slot 1 with its landing button on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACarrierWithCargoKeepsTheTabWithNothingLeftToLoad()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Coast, (UnitType.Naval, 0), (UnitType.Infantry, 1));
        TransportRow row = TransportTabModel.Create(map, state, new SeatId(1), Coast(map))!.Rows[0];
        Assert.Equal(ids[1], row.Slots[0].Unit);
        Assert.True(row.Slots[0].DebarkEnabled);
    }

    /// <summary>A choice and the landing button make the host edit for the slot.</summary>
    /// <remarks>
    /// <para>Purpose: The edit takes effect at once, counts slots from 1 and empties a slot with a null unit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The edit names the carrier, the slot and the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChoiceAndALandingSendTheSameEdit()
    {
        (GameMap map, MatchState state, UnitId[] ids) = Place(Coast, (UnitType.Naval, 0), (UnitType.Infantry, 0));
        TransportRow row = TransportTabModel.Create(map, state, new SeatId(1), Coast(map))!.Rows[0];
        Assert.Equal(new SetCargoSlotEdit(ids[0], 3, ids[1]), TransportTabModel.EditFor(row, 3, ids[1]));
        Assert.Equal(new SetCargoSlotEdit(ids[0], 1, null), TransportTabModel.EditFor(row, 1, null));
    }

    /// <summary>A hex remembers its tab, and another hex opens on Select.</summary>
    /// <remarks>
    /// <para>Purpose: The reference remembers one hex at a time.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Same hex gives the chosen tab and any other gives Select.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACalloutOpensOnTheTabLastChosenForTheSameHex()
    {
        var memory = new StackCalloutTabMemory();
        HexCell first = HexCell.TryParse("831f9dfffffffff")!.Value;
        HexCell second = HexCell.TryParse("831f9efffffffff")!.Value;
        Assert.Equal(StackCalloutTab.Select, memory.For(first));
        memory.Remember(first, StackCalloutTab.Transport);
        Assert.Equal(StackCalloutTab.Transport, memory.For(first));
        Assert.Equal(StackCalloutTab.Select, memory.For(second));
        memory.Remember(second, StackCalloutTab.Select);
        Assert.Equal(StackCalloutTab.Select, memory.For(first));
    }
}
