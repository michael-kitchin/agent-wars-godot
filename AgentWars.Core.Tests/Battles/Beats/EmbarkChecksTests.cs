using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Boarding a ship or an air unit in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EmbarkChecksTests
{
    /// <summary>Checks the pre-database outcomes of a boarding for a side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>assertPreDatabaseOutcomes</c>: units not found, units of the wrong side, units on different cells, and a unit already aboard.</para>
    /// <para>When to use: By the human and the AI tests.</para>
    /// <para>Expected outcome: Passes when every refusal and the accepted case match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="side">The side that orders.</param>
    /// <param name="other">A side that does not own the units.</param>
    /// <param name="wrongSide">The refusal text for units of the wrong side.</param>
    private static void AssertPreDatabaseOutcomes(BattleWorld world, Owner side, Owner other, string wrongSide)
    {
        HexCell cell = world.Core[0];
        HexCell elsewhere = world.Core[1];
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 1);
        var order = new BeatEmbark(BattleWorld.Id(UnitType.Infantry, 1), ship);

        BattleCheck missing = EmbarkChecks.Validate(world.With(), side, new BeatEmbark(BattleWorld.Id(UnitType.Infantry, 9), ship));
        Assert.False(missing.IsValid);
        Assert.StartsWith("Embark units not found", missing.Reason, StringComparison.Ordinal);

        BattleCheck wrongOwner = EmbarkChecks.Validate(world.With(BattleWorld.Sub(other, UnitType.Infantry, 1, cell), BattleWorld.Sub(other, UnitType.Naval, 1, cell)), side, order);
        Assert.Equal(wrongSide, wrongOwner.Reason);

        BattleCheck separated = EmbarkChecks.Validate(world.With(BattleWorld.Sub(side, UnitType.Infantry, 1, cell), BattleWorld.Sub(side, UnitType.Naval, 1, elsewhere)), side, order);
        Assert.Equal("Embark requires co-located land and naval units", separated.Reason);

        BattleCheck aboard = EmbarkChecks.Validate(world.With(BattleWorld.Sub(side, UnitType.Infantry, 1, cell, ship), BattleWorld.Sub(side, UnitType.Naval, 1, cell)), side, order);
        Assert.True(aboard.IsValid);
    }

    /// <summary>Human embark validation keeps the pre-database reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HumanEmbarkValidationKeepsThePreDatabaseReasons()
    {
        BattleWorld world = BattleWorld.Start();

        AssertPreDatabaseOutcomes(world, world.Human, world.Ai, EmbarkChecks.NotYourUnits);
    }

    /// <summary>An air sub-unit boards two infantry sub-units and refuses a third.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirSubUnitBoardsTwoInfantryAndRefusesAThird()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell cell = world.Core[0];
        SubUnitId air = BattleWorld.Id(UnitType.Air, 1);
        Owner human = world.Human;
        BeatEmbark Order(int number) => new(BattleWorld.Id(UnitType.Infantry, number), air);

        Assert.True(EmbarkChecks.Validate(world.With(BattleWorld.Sub(human, UnitType.Infantry, 1, cell), BattleWorld.Sub(human, UnitType.Air, 1, cell)), human, Order(1)).IsValid);
        Assert.False(EmbarkChecks.Validate(world.With(BattleWorld.Sub(human, UnitType.Armor, 1, cell), BattleWorld.Sub(human, UnitType.Air, 1, cell)), human, new BeatEmbark(BattleWorld.Id(UnitType.Armor, 1), air)).IsValid);
        Assert.True(EmbarkChecks.Validate(world.With(BattleWorld.Sub(human, UnitType.Infantry, 1, cell, air), BattleWorld.Sub(human, UnitType.Infantry, 2, cell), BattleWorld.Sub(human, UnitType.Air, 1, cell)), human, Order(2)).IsValid);
        BattleCheck third = EmbarkChecks.Validate(world.With(BattleWorld.Sub(human, UnitType.Infantry, 1, cell, air), BattleWorld.Sub(human, UnitType.Infantry, 2, cell, air), BattleWorld.Sub(human, UnitType.Infantry, 3, cell), BattleWorld.Sub(human, UnitType.Air, 1, cell)), human, Order(3));

        Assert.False(third.IsValid);
        Assert.Equal(CargoSlots.FullReason(UnitType.Air), third.Reason);
    }

    /// <summary>A naval sub-unit takes four infantry sub-units, on a coastal hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANavalSubUnitTakesFourInfantrySubUnits()
    {
        BattleWorld start = BattleWorld.Start();
        HexCell coastal = start.Map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Coastal).Cell;
        BattleWorld world = start with { Hex = coastal };
        Owner human = world.Human;
        HexCell cell = world.Core[0];
        SubUnitId ship = BattleWorld.Id(UnitType.Naval, 1);
        IEnumerable<SubUnit> Aboard(int count) => Enumerable.Range(1, count).Select(index => BattleWorld.Sub(human, UnitType.Infantry, index + 10, cell, ship));
        var order = new BeatEmbark(BattleWorld.Id(UnitType.Infantry, 1), ship);
        SubUnit[] Units(int count) => [.. Aboard(count), BattleWorld.Sub(human, UnitType.Infantry, 1, cell), BattleWorld.Sub(human, UnitType.Naval, 1, cell)];

        Assert.True(EmbarkChecks.Validate(world.With(Units(3)), human, order).IsValid);

        BattleCheck full = EmbarkChecks.Validate(world.With(Units(4)), human, order);

        Assert.False(full.IsValid);
        Assert.Equal(CargoSlots.FullReason(UnitType.Naval), full.Reason);
    }

    /// <summary>Opponent embark validation keeps the pre-database reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpponentEmbarkValidationKeepsThePreDatabaseReasons()
    {
        BattleWorld world = BattleWorld.Start();

        AssertPreDatabaseOutcomes(world, world.Ai, world.Human, EmbarkChecks.NotOpponentUnits);
    }
}
