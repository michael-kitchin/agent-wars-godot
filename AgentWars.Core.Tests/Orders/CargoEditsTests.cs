using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the cargo slot edit, ported from the reference's slot assignment, stack popup and airlift tests and compared with its exported edits.</summary>
/// <remarks>
/// <para>Purpose: Proves who may load and unload where, the texts of every refusal, and that a refusal never says more than the seat's own view.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes and all nine exported cases agree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CargoEditsTests
{
    /// <summary>The seat that edits in most cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names seat 1, a human seat of the test board.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Seat = new(1);

    /// <summary>Applies one slot edit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The result of <see cref="CargoEdits.SetSlot"/> on the test map for seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="slot">The slot from 1.</param>
    /// <param name="unit">The unit to load, or null.</param>
    private static StateChange Edit(MatchState state, UnitId carrier, int slot, UnitId? unit) => CargoEdits.SetSlot(CargoBoard.Map(), state, Seat, (carrier, slot, unit));

    /// <summary>Lists the IDs that ride on a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Compares cargo in text order.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The passengers' IDs as text, in text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="carrier">The carrier.</param>
    private static string[] Aboard(MatchState? state, UnitId carrier) =>
        [.. (state?.Units ?? []).Where(unit => unit.Carrier == carrier).Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal)];

    /// <summary>A unit takes a slot, a later pick replaces it, and an empty pick unloads it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the replace, move and unload cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Cargo follows each edit and a unit leaves its old carrier.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASlotTakesReplacesAndUnloadsAUnit()
    {
        MatchState state = CargoBoard.State((1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Naval, 2, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast), (1, UnitType.Infantry, 2, CargoBoard.Coast), (1, UnitType.Infantry, 3, CargoBoard.Coast));
        UnitId ship = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId other = CargoBoard.Id(state, 1, UnitType.Naval, 2);
        UnitId first = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        UnitId second = CargoBoard.Id(state, 1, UnitType.Infantry, 2);
        UnitId third = CargoBoard.Id(state, 1, UnitType.Infantry, 3);

        MatchState loaded = Edit(state, ship, 1, first).State ?? throw new InvalidOperationException();
        loaded = Edit(loaded, ship, 2, second).State ?? throw new InvalidOperationException();
        Assert.Equal([first.ToString(), second.ToString()], Aboard(loaded, ship));
        MatchState replaced = Edit(loaded, ship, 2, third).State ?? throw new InvalidOperationException();
        Assert.Equal([first.ToString(), third.ToString()], Aboard(replaced, ship));
        MatchState moved = Edit(replaced, other, 1, third).State ?? throw new InvalidOperationException();
        Assert.Equal([first.ToString()], Aboard(moved, ship));
        Assert.Equal([third.ToString()], Aboard(moved, other));
        MatchState emptied = Edit(moved, ship, 1, null).State ?? throw new InvalidOperationException();
        Assert.Empty(Aboard(emptied, ship));
        Assert.Equal(Edit(moved, ship, 4, null).State?.Units, moved.Units);
    }

    /// <summary>A slot outside the carrier, a covered slot and armor that has no room are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the slot range, armor cover and capacity cases, with their texts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void SlotsOutsideTheCarrierAndCoveredSlotsAreRefused()
    {
        MatchState state = CargoBoard.State((1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Armor, 1, CargoBoard.Coast), (1, UnitType.Armor, 2, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast), (1, UnitType.Infantry, 2, CargoBoard.Coast), (1, UnitType.Infantry, 3, CargoBoard.Coast), (1, UnitType.Infantry, 4, CargoBoard.Coast));
        UnitId ship = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId armor = CargoBoard.Id(state, 1, UnitType.Armor, 1);
        UnitId infantry = CargoBoard.Id(state, 1, UnitType.Infantry, 1);

        Assert.Equal("That carrier has only 4 cargo slots.", Edit(state, ship, 5, infantry).Refusal);
        Assert.NotNull(Edit(state, ship, 0, null).Refusal);
        MatchState withArmor = Edit(state, ship, 1, armor).State ?? throw new InvalidOperationException();
        Assert.Equal(CargoEdits.SlotCovered, Edit(withArmor, ship, 2, infantry).Refusal);

        MatchState three = state;
        foreach (int number in new[] { 1, 2, 3 })
        {
            three = Edit(three, ship, number, CargoBoard.Id(three, 1, UnitType.Infantry, number)).State ?? throw new InvalidOperationException();
        }

        Assert.Equal(CargoSlots.FullReason(UnitType.Naval), Edit(three, ship, 4, CargoBoard.Id(three, 1, UnitType.Armor, 2)).Refusal);
        MatchState two = Edit(Edit(state, ship, 1, CargoBoard.Id(state, 1, UnitType.Infantry, 1)).State ?? state, ship, 2, CargoBoard.Id(state, 1, UnitType.Infantry, 2)).State ?? state;
        Assert.Null(Edit(two, ship, 3, CargoBoard.Id(two, 1, UnitType.Armor, 2)).Refusal);
        MatchState four = Edit(three, ship, 3, CargoBoard.Id(three, 1, UnitType.Infantry, 4)).State ?? three;
        Assert.Equal(["h1-i1", "h1-i2", "h1-i4"], Aboard(four, ship));
    }

    /// <summary>Four infantry fit through the slot editor and a fifth pick replaces the one in its slot.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the four infantry case of the stack popup test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship holds four units after five picks, and slot 5 does not exist.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AShipTakesFourInfantryThroughTheSlotEditor()
    {
        MatchState state = CargoBoard.State([(1, UnitType.Naval, 1, CargoBoard.WaterPort), .. Enumerable.Range(1, 5).Select(number => (1, UnitType.Infantry, number, CargoBoard.WaterPort))]);
        UnitId ship = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        foreach (int number in Enumerable.Range(1, 4))
        {
            StateChange change = Edit(state, ship, number, CargoBoard.Id(state, 1, UnitType.Infantry, number));
            state = change.State ?? throw new InvalidOperationException(change.Refusal);
        }

        Assert.Equal(["h1-i1", "h1-i2", "h1-i3", "h1-i4"], Aboard(state, ship));
        MatchState fifth = Edit(state, ship, 4, CargoBoard.Id(state, 1, UnitType.Infantry, 5)).State ?? throw new InvalidOperationException();
        Assert.Equal(["h1-i1", "h1-i2", "h1-i3", "h1-i5"], Aboard(fifth, ship));
        Assert.Equal("That carrier has only 4 cargo slots.", Edit(state, ship, 5, CargoBoard.Id(state, 1, UnitType.Infantry, 1)).Refusal);
    }

    /// <summary>Loading follows the port rules of the hex and unloading follows the landing rules.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the controlled water seaport, open water, enemy water seaport and land seaport cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts for each hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void LoadingAndUnloadingFollowTheHexRules()
    {
        MatchState Place(HexCell cell) => CargoBoard.State((1, UnitType.Naval, 1, cell), (1, UnitType.Armor, 1, cell));
        UnitId Ship(MatchState state) => CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId Armor(MatchState state) => CargoBoard.Id(state, 1, UnitType.Armor, 1);

        MatchState port = Place(CargoBoard.WaterPort);
        Assert.Equal([Armor(port).ToString()], Aboard(Edit(port, Ship(port), 1, Armor(port)).State, Ship(port)));
        MatchState open = Place(CargoBoard.OpenWater);
        Assert.Equal(BoardingRules.AtSea, Edit(open, Ship(open), 1, Armor(open)).Refusal);
        MatchState enemy = port with { Control = port.Control.SetItem(CargoBoard.WaterPort, Owner.Of(new SeatId(2))) };
        Assert.Equal(BoardingRules.AtSea, Edit(enemy, Ship(enemy), 1, Armor(enemy)).Refusal);
        MatchState inland = Place(CargoBoard.Inland);
        Assert.Equal(BoardingRules.NeedsPort, Edit(inland, Ship(inland), 1, Armor(inland)).Refusal);
        MatchState dry = Place(CargoBoard.DryPort);
        Assert.Equal(BoardingRules.NeedsPort, Edit(dry, Ship(dry), 1, Armor(dry)).Refusal);
        MatchState land = Place(CargoBoard.LandPort);
        Assert.Null(Edit(land, Ship(land), 1, Armor(land)).Refusal);

        MatchState aboardAtSea = open with { Units = [.. open.Units.Select(unit => unit.Type == UnitType.Armor ? unit with { Carrier = Ship(open) } : unit)] };
        Assert.Equal(CargoEdits.CannotUnloadHere, Edit(aboardAtSea, Ship(aboardAtSea), 1, null).Refusal);
        MatchState aboardDry = dry with { Units = [.. dry.Units.Select(unit => unit.Type == UnitType.Armor ? unit with { Carrier = Ship(dry) } : unit)] };
        Assert.Empty(Aboard(Edit(aboardDry, Ship(aboardDry), 1, null).State, Ship(aboardDry)));
        MatchState aboardWet = Place(CargoBoard.Wetland) with { };
        aboardWet = aboardWet with { Units = [.. aboardWet.Units.Select(unit => unit.Type == UnitType.Armor ? unit with { Carrier = Ship(aboardWet) } : unit)] };
        Assert.Null(Edit(aboardWet, Ship(aboardWet), 1, null).Refusal);
    }

    /// <summary>An air unit takes two infantry by slot, a third is refused and armor is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the slot case of the airlift test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts, with no port needed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitTakesTwoInfantryThroughTheSlotEditor()
    {
        MatchState state = CargoBoard.State((1, UnitType.Air, 1, CargoBoard.Inland), (1, UnitType.Infantry, 1, CargoBoard.Inland), (1, UnitType.Infantry, 2, CargoBoard.Inland), (1, UnitType.Infantry, 3, CargoBoard.Inland), (1, UnitType.Armor, 1, CargoBoard.Inland));
        UnitId air = CargoBoard.Id(state, 1, UnitType.Air, 1);
        UnitId[] infantry = [.. Enumerable.Range(1, 3).Select(number => CargoBoard.Id(state, 1, UnitType.Infantry, number))];

        MatchState loaded = Edit(Edit(state, air, 1, infantry[0]).State ?? state, air, 2, infantry[1]).State ?? throw new InvalidOperationException();
        Assert.Equal(["h1-i1", "h1-i2"], Aboard(loaded, air));
        Assert.Equal("That carrier has only 2 cargo slots.", Edit(loaded, air, 3, infantry[2]).Refusal);
        Assert.Equal(BoardingRules.AirTakesInfantry, Edit(state, air, 1, CargoBoard.Id(state, 1, UnitType.Armor, 1)).Refusal);
        Assert.DoesNotContain("h1-i1", Aboard(Edit(loaded, air, 1, null).State, air));
    }

    /// <summary>Loading cancels a march and nothing else, and unloading cancels nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves which standing orders a slot edit removes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The march of a loaded unit is gone and a defend order stays.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void LoadingCancelsOnlyAMarch()
    {
        MatchState state = CargoBoard.State((1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast), (1, UnitType.Infantry, 2, CargoBoard.Coast));
        UnitId ship = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId marcher = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        UnitId defender = CargoBoard.Id(state, 1, UnitType.Infantry, 2);
        StandingOrder defend = NewUnitOrders.Defend(defender, Owner.Of(Seat), CargoBoard.Coast, 1);
        state = state with { StandingOrders = state.StandingOrders.Add(marcher, defend with { Unit = marcher, Type = StandingOrderType.March }).Add(defender, defend) };

        MatchState loaded = Edit(Edit(state, ship, 1, marcher).State ?? state, ship, 2, defender).State ?? throw new InvalidOperationException();
        Assert.False(loaded.StandingOrders.ContainsKey(marcher));
        Assert.True(loaded.StandingOrders.ContainsKey(defender));
        MatchState emptied = Edit(loaded, ship, 2, null).State ?? throw new InvalidOperationException();
        Assert.True(emptied.StandingOrders.ContainsKey(defender));
    }

    /// <summary>A refusal says no more than the seat's own view.</summary>
    /// <remarks>
    /// <para>Purpose: A missing unit, an enemy's unit and a unit on another hex get one text, and so do a missing carrier and an enemy's carrier.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal texts.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARefusalNeverShowsAHiddenUnit()
    {
        MatchState state = CargoBoard.State((1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Inland), (2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast), (2, UnitType.Air, 1, CargoBoard.Coast), (1, UnitType.Air, 2, CargoBoard.Coast));
        UnitId ship = CargoBoard.Id(state, 1, UnitType.Naval, 1);
        UnitId enemyShip = CargoBoard.Id(state, 2, UnitType.Naval, 1);
        UnitId enemyInfantry = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        var missingInfantry = new UnitId(state.Seats[1].Code, UnitType.Infantry, 9);
        var missingShip = new UnitId(state.Seats[1].Code, UnitType.Naval, 9);

        string? enemyText = Edit(state, ship, 1, enemyInfantry).Refusal;
        Assert.Equal(CargoEdits.UnitNotHere, enemyText);
        Assert.Equal(enemyText, Edit(state, ship, 1, missingInfantry).Refusal);
        Assert.Equal(enemyText, Edit(state, ship, 1, CargoBoard.Id(state, 1, UnitType.Infantry, 1)).Refusal);
        Assert.Equal(CargoEdits.CarrierNotHere, Edit(state, enemyShip, 1, null).Refusal);
        Assert.Equal(CargoEdits.CarrierNotHere, Edit(state, missingShip, 1, null).Refusal);
        Assert.Equal(CargoEdits.CarrierNotHere, Edit(state, CargoBoard.Id(state, 1, UnitType.Infantry, 1), 1, null).Refusal);
        Assert.Equal(CargoEdits.CarrierNotHere, Edit(state, CargoBoard.Id(state, 2, UnitType.Air, 1), 1, enemyInfantry).Refusal);
        Assert.Equal(CargoEdits.CarrierNotHere, Edit(state, CargoBoard.Id(state, 1, UnitType.Air, 2), 1, null).Refusal);
        Assert.Equal(CargoEdits.UnitNotHere, Edit(state, ship, 1, new UnitId(state.Seats[1].Code, UnitType.Naval, 1)).Refusal);
    }

    /// <summary>Every edit of the nine exported cases is answered as the reference answered it.</summary>
    /// <remarks>
    /// <para>Purpose: Compares 540 edits that follow each other on one state: the refusal, the cargo and the units with a march.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: An assertion failure that lists the first differences.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedEditIsAnsweredAsInTheReference()
    {
        List<string> differences = [];
        int edits = 0;
        foreach (GoldenCase entry in ExportedSealift.Slots())
        {
            (GameMap map, MatchState start) = CombatStates.Start(entry.Args[0], entry.Args[1].GetUInt32());
            JsonElement before = entry.Answer.GetProperty("before");
            MatchState state = CombatStates.With(map, start, before);
            state = state with
            {
                StandingOrders = before.GetProperty("standing").EnumerateArray().Select(row =>
                {
                    UnitId unit = CombatStates.Id(row[0]);
                    MatchUnit placed = state.Units.First(candidate => candidate.Id == unit);
                    StandingOrder order = NewUnitOrders.Defend(unit, placed.Owner, placed.Cell, 1);
                    return order with { Type = row[1].GetString() == "march" ? StandingOrderType.March : row[1].GetString() == "defend" ? StandingOrderType.Defend : StandingOrderType.HoldFire };
                }).ToImmutableSortedDictionary(order => order.Unit, order => order),
            };
            foreach (JsonElement row in entry.Answer.GetProperty("edits").EnumerateArray())
            {
                JsonElement edit = row.GetProperty("edit");
                UnitId? unit = edit[2].ValueKind == JsonValueKind.Null ? null : CombatStates.Id(edit[2]);
                StateChange change = CargoEdits.SetSlot(map, state, new SeatId(1), (CombatStates.Id(edit[0]), edit[1].GetInt32(), unit));
                state = change.State ?? state;
                edits++;
                string? wanted = row.GetProperty("refused").GetString();
                string cargo = string.Join(',', state.Units.Where(candidate => candidate.Carrier is not null).Select(candidate => $"{candidate.Id}>{candidate.Carrier}").Order(StringComparer.Ordinal));
                string expected = string.Join(',', row.GetProperty("cargo").EnumerateArray().Select(pair => $"{pair[0].GetString()}>{pair[1].GetString()}").Order(StringComparer.Ordinal));
                string marches = string.Join(',', state.StandingOrders.Values.Where(order => order.Type == StandingOrderType.March).Select(order => order.Unit.ToString()).Order(StringComparer.Ordinal));
                string expectedMarches = string.Join(',', row.GetProperty("marches").EnumerateArray().Select(id => id.GetString()).Order(StringComparer.Ordinal));
                if (!string.Equals(change.Refusal, wanted, StringComparison.Ordinal))
                {
                    differences.Add($"edit {edits} {string.Join(' ', edit.EnumerateArray())}: refusal '{change.Refusal}' but the reference has '{wanted}'");
                }
                else if (cargo != expected || marches != expectedMarches)
                {
                    differences.Add($"edit {edits} {string.Join(' ', edit.EnumerateArray())}: cargo or marches differ");
                }
            }
        }

        Assert.Equal(540, edits);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }
}
