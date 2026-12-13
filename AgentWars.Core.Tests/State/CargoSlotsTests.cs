using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.State;

/// <summary>Tests the slot limits and the slot layout of carriers, ported from the reference's carrier cargo rules.</summary>
/// <remarks>
/// <para>Purpose: Proves the capacity of ships and air units, the order of cargo in slots and the refusal texts.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CargoSlotsTests
{
    /// <summary>Reads a unit ID that a case names.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The parsed ID.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for text that is not an ID.</para>
    /// </remarks>
    /// <param name="text">The ID text.</param>
    private static UnitId Id(string text) => UnitId.TryParse(text) ?? throw new InvalidDataException("Bad unit " + text);

    /// <summary>Asks whether a ship takes the cargo that the types describe.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the capacity cases short.</para>
    /// <para>When to use: By the ship case below.</para>
    /// <para>Expected outcome: The answer of <see cref="CargoSlots.Fits"/> for a ship.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cargo">The types of every passenger, the new one included.</param>
    private static bool ShipTakes(params UnitType[] cargo) => CargoSlots.Fits(UnitType.Naval, cargo);

    /// <summary>A ship has four slots.</summary>
    /// <remarks>
    /// <para>Purpose: Four infantry, two armor, or one armor and two infantry fit, and nothing more.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AShipHasFourSlots()
    {
        const UnitType i = UnitType.Infantry;
        const UnitType a = UnitType.Armor;

        Assert.Equal(4, CargoSlots.CountOf(UnitType.Naval));
        Assert.True(ShipTakes(i, i, i, i));
        Assert.False(ShipTakes(i, i, i, i, i));
        Assert.True(ShipTakes(a, a));
        Assert.False(ShipTakes(a, a, a));
        Assert.True(ShipTakes(a, i, i));
        Assert.False(ShipTakes(a, i, i, i));
        Assert.False(ShipTakes(a, i, i, i, i));
    }

    /// <summary>An air unit carries two infantry and no armor.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the limit and the type check of an air carrier.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitCarriesTwoInfantryAndNoArmor()
    {
        Assert.Equal(2, CargoSlots.CountOf(UnitType.Air));
        Assert.True(CargoSlots.Fits(UnitType.Air, [UnitType.Infantry, UnitType.Infantry]));
        Assert.False(CargoSlots.Fits(UnitType.Air, [UnitType.Infantry, UnitType.Infantry, UnitType.Infantry]));
        Assert.True(CargoSlots.Carries(UnitType.Air, UnitType.Infantry));
        Assert.False(CargoSlots.Carries(UnitType.Air, UnitType.Armor));
        Assert.True(CargoSlots.Carries(UnitType.Naval, UnitType.Armor));
        Assert.False(CargoSlots.Carries(UnitType.Armor, UnitType.Infantry));
        Assert.Equal(0, CargoSlots.CountOf(UnitType.Infantry));
    }

    /// <summary>Cargo sits armor first, and armor covers the next slot.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the layout, including cargo that does not fit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's slot lists.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CargoIsLaidOutArmorFirstAndArmorCoversTheNextSlot()
    {
        UnitId armor = Id("h1-t1");
        UnitId first = Id("h1-i1");
        UnitId second = Id("h1-i2");
        var ship = CargoSlots.Layout(UnitType.Naval, [second, armor, first]);

        Assert.Equal([new CargoSlot(armor, null), new CargoSlot(null, armor), new CargoSlot(first, null), new CargoSlot(second, null)], ship);
        Assert.Equal([first, second], CargoSlots.Layout(UnitType.Air, [second, first]).Select(slot => slot.Unit).OfType<UnitId>());
        Assert.Equal([first, second], CargoSlots.Layout(UnitType.Air, [first, second, Id("h1-i3")]).Select(slot => slot.Unit).OfType<UnitId>());
        Assert.Equal([null, null], CargoSlots.Layout(UnitType.Air, [armor]).Select(slot => slot.Unit));
    }

    /// <summary>The refusal texts name the capacity of the carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the three texts word for word.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheFullReasonsNameTheCapacity()
    {
        Assert.Equal("That naval unit has no room for it. A naval unit has 4 cargo slots: infantry takes 1 and armor 2.", CargoSlots.FullReason(UnitType.Naval));
        Assert.Equal("That air unit has no room for it. An air unit carries up to 2 infantry.", CargoSlots.FullReason(UnitType.Air));
        Assert.Equal("That unit cannot carry land units.", CargoSlots.FullReason(UnitType.Armor));
    }
}
