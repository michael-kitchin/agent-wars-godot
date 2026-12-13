using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks the refusals of air strikes and air drops.</summary>
/// <remarks>
/// <para>Purpose: Ports the strike and drop cases of the reference's air validation tests and adds the range and base cases.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each refusal has the reference's text, and a legal order gets null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirRulesTests
{
    /// <summary>Gives an air unit its refusals in the order of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the texts and their order for strikes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One text for each broken condition.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikeIsRefusedForEachBrokenCondition()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = fixture.Land(true);
        HexCell far = fixture.Land(false);
        MatchUnit air = fixture.Air;
        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);

        Assert.Equal("Only air units can execute strikes", AirRules.Check(withArmor.Map, withArmor.State, OrderFixture.One, new AirStrike(armor.Id, near, StrikeTarget.Units)));
        Assert.Equal("Target hex not on map", AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirStrike(air.Id, HexGrid.ResolutionZeroCells()[0], StrikeTarget.Units)));
        Assert.Equal("Target out of range (air range 3)", AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirStrike(air.Id, far, StrikeTarget.Units)));
        Assert.Equal("Target hex has no enemy units", AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirStrike(air.Id, near, StrikeTarget.Units)));
        Assert.Null(AirRules.Check(fixture.WithEnemy(near).Map, fixture.WithEnemy(near).State, OrderFixture.One, new AirStrike(air.Id, near, StrikeTarget.Units)));
        Assert.Equal("Target hex has no urban infrastructure", Gap(fixture, near, StrikeTarget.Urban));
        Assert.Equal("Target hex has no airport", Gap(fixture, near, StrikeTarget.Airport));
        Assert.Equal("Target hex has no seaport", Gap(fixture, near, StrikeTarget.Seaport));
        Assert.Null(AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirStrike(air.Id, fixture.Base, StrikeTarget.Airport)));
    }

    /// <summary>Judges the strike at one kind of infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases above.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The seat's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The match.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="type">What the strike hits.</param>
    private static string? Gap(OrderFixture fixture, HexCell target, StrikeTarget type)
    {
        MatchState bare = fixture.State with { Infrastructure = fixture.State.Infrastructure.SetItem(target, default) };
        return AirRules.Check(fixture.Map, bare, OrderFixture.One, new AirStrike(fixture.Air.Id, target, type));
    }

    /// <summary>An air unit must be based at an intact airport that is not on a Neutral border hex.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the base rule of strikes and drops.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The base texts for a hex without an airport and for a border hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABaseNeedsAnIntactAirport()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = fixture.Land(true);
        MatchState noAirport = fixture.State with { Infrastructure = fixture.State.Infrastructure.SetItem(fixture.Base, new HexInfrastructure(1, 0, 1)) };
        Assert.Equal("Air unit must be based at an intact airport to strike", AirRules.Check(fixture.Map, noAirport, OrderFixture.One, new AirStrike(fixture.Air.Id, near, StrikeTarget.Units)));
        Assert.Equal("Air unit must be based at an intact airport to drop", AirRules.Check(fixture.Map, noAirport, OrderFixture.One, new AirDropOrder(fixture.Air.Id, near)));
        HexCell border = fixture.Map.Hexes.Values.First(hex => hex.Role == HexRole.NeutralBorder).Cell;
        MatchUnit onBorder = fixture.Air with { Cell = border };
        MatchState atBorder = fixture.State with { Units = [.. fixture.State.Units.Select(unit => unit.Id == onBorder.Id ? onBorder : unit)], Infrastructure = fixture.State.Infrastructure.SetItem(border, new HexInfrastructure(0, 1, 0)) };
        Assert.Equal("Air unit must be based at an intact airport to strike", AirRules.Check(fixture.Map, atBorder, OrderFixture.One, new AirStrike(onBorder.Id, border, StrikeTarget.Units)));
    }

    /// <summary>A missing unit and a unit of another seat get the same text.</summary>
    /// <remarks>
    /// <para>Purpose: A seat learns nothing about the units of others.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal refusals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AForeignUnitIsNotFound()
    {
        OrderFixture fixture = OrderFixture.Start(false).WithEnemy(OrderFixture.Start(false).Land(true), UnitType.Air);
        MatchUnit foreign = fixture.State.Units[^1];
        var missing = new UnitId(foreign.Id.Side, UnitType.Air, 999);
        string? other = AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirStrike(foreign.Id, fixture.Base, StrikeTarget.Units));
        Assert.Equal(AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirStrike(missing, fixture.Base, StrikeTarget.Units))?.Replace(UnitLabels.Of(missing), UnitLabels.Of(foreign.Id), StringComparison.Ordinal), other);
        Assert.StartsWith("Unit not found: ", other, StringComparison.Ordinal);
    }

    /// <summary>A drop is checked in the order of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the drop cases: legal on land, refused for water or the own hex, needs infantry aboard.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One text for each broken condition, and null for a legal drop with two infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADropNeedsInfantryAndLandInRange()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = fixture.Land(true);
        Assert.Equal("Air drop needs infantry aboard.", AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, new AirDropOrder(fixture.Air.Id, near)));
        (OrderFixture one, MatchUnit first) = fixture.WithOwn(fixture.Base, UnitType.Infantry, 64);
        (OrderFixture two, MatchUnit second) = one.WithOwn(fixture.Base, UnitType.Infantry, 65);
        MatchState loaded = two.State with { Units = [.. two.State.Units.Select(unit => unit.Id == first.Id || unit.Id == second.Id ? unit with { Carrier = fixture.Air.Id } : unit)] };
        Assert.Null(AirRules.Check(fixture.Map, loaded, OrderFixture.One, new AirDropOrder(fixture.Air.Id, near)));
        Assert.Equal("Air drop cannot target the air unit's own hex.", AirRules.Check(fixture.Map, loaded, OrderFixture.One, new AirDropOrder(fixture.Air.Id, fixture.Base)));
        Assert.Equal("Target hex not on map", AirRules.Check(fixture.Map, loaded, OrderFixture.One, new AirDropOrder(fixture.Air.Id, HexGrid.ResolutionZeroCells()[0])));
        Assert.Equal("Target out of range (air range 3)", AirRules.Check(fixture.Map, loaded, OrderFixture.One, new AirDropOrder(fixture.Air.Id, fixture.Land(false))));
        HexCell sea = fixture.Map.Hexes.Values.First(hex => hex.Cell != fixture.Base && hex.Terrain == AgentWars.Core.Terrain.TerrainKind.Water && HexRange.IsWithin(fixture.Base, hex.Cell, 3)).Cell;
        Assert.Equal("Land units must move to a hex that overlaps a continent or large island.", AirRules.Check(fixture.Map, loaded, OrderFixture.One, new AirDropOrder(fixture.Air.Id, sea)));
        MatchState armorAboard = loaded with { Units = [.. loaded.Units.Select(unit => unit.Id == first.Id ? unit with { Id = new UnitId(first.Id.Side, UnitType.Armor, 64), Carrier = fixture.Air.Id } : unit)] };
        Assert.Equal("Air drop needs infantry aboard.", AirRules.Check(fixture.Map, armorAboard, OrderFixture.One, new AirDropOrder(fixture.Air.Id, near)));
    }
}
