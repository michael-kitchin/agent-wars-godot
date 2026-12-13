using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks the refusals of ranged attacks and missile launches.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's fortified-target and missile validation cases and adds the weapon cases.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each refusal has the reference's text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FireRulesTests
{
    /// <summary>A ranged attack is refused for each broken condition.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the texts and their order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One text for each broken condition.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARangedAttackIsRefusedForEachBrokenCondition()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = fixture.Map.Hexes.Keys.First(cell => cell != fixture.Base && HexRange.IsWithin(fixture.Base, cell, 1));
        HexCell far = fixture.Land(false);
        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);
        (OrderFixture both, MatchUnit infantry) = withArmor.WithOwn(fixture.Base, UnitType.Infantry, 64);

        Assert.Equal("Air units use Strike mode, not ranged attack mode", FireRules.Check(both.Map, both.State, OrderFixture.One, new RangedAttack(fixture.Air.Id, near)));
        Assert.Equal("infantry has no ranged attack (melee only)", FireRules.Check(both.Map, both.State, OrderFixture.One, new RangedAttack(infantry.Id, near)));
        Assert.Equal("Target hex not on map", FireRules.Check(both.Map, both.State, OrderFixture.One, new RangedAttack(armor.Id, HexGrid.ResolutionZeroCells()[0])));
        Assert.Equal("Target out of range (armor range 1)", FireRules.Check(both.Map, both.State, OrderFixture.One, new RangedAttack(armor.Id, far)));
        Assert.Equal("Target hex has no enemy units", FireRules.Check(both.Map, both.State, OrderFixture.One, new RangedAttack(armor.Id, near)));
        OrderFixture enemy = both.WithEnemy(near);
        Assert.Null(FireRules.Check(enemy.Map, enemy.State, OrderFixture.One, new RangedAttack(armor.Id, near)));
    }

    /// <summary>An empty enemy fortified hex is a legal target and an unfortified one is not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fortified ranged target case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for a hex held by Neutral or another seat with fortified cells, and a refusal otherwise or for the seat's own fortified hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyEnemyFortifiedHexIsALegalTarget()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);
        HexCell near = fixture.Map.Hexes.Keys.First(cell => cell != fixture.Base && HexRange.IsWithin(fixture.Base, cell, 1));
        var order = new RangedAttack(armor.Id, near);
        MatchState held = withArmor.State with { Control = withArmor.State.Control.SetItem(near, Owner.Neutral) };
        Assert.Equal("Target hex has no enemy units", FireRules.Check(withArmor.Map, held, OrderFixture.One, order));
        MatchState fortified = held with { FortifiedCells = held.FortifiedCells.SetItem(near, [near]) };
        Assert.Null(FireRules.Check(withArmor.Map, fortified, OrderFixture.One, order));
        MatchState own = fortified with { Control = fortified.Control.SetItem(near, Owner.Of(OrderFixture.One)) };
        Assert.Equal("Target hex has no enemy units", FireRules.Check(withArmor.Map, own, OrderFixture.One, order));
    }

    /// <summary>A passenger at sea cannot fire.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the text for embarked units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's text for armor in an air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmbarkedUnitCannotFire()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);
        MatchState aboard = withArmor.State with { Units = [.. withArmor.State.Units.Select(unit => unit.Id == armor.Id ? unit with { Carrier = fixture.Air.Id } : unit)] };
        HexCell near = fixture.Map.Hexes.Keys.First(cell => cell != fixture.Base && HexRange.IsWithin(fixture.Base, cell, 1));
        Assert.Equal("Embarked land units cannot attack while at sea.", FireRules.Check(fixture.Map, aboard, OrderFixture.One, new RangedAttack(armor.Id, near)));
    }

    /// <summary>A launch returns each reason and accepts an explored hex in range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missile validation case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The four texts, and null for a hex in range, which fog off counts as explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchReturnsEachReason()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (OrderFixture withMissile, MatchUnit missile) = fixture.WithOwn(fixture.Base, UnitType.Missile, 66);
        int range = fixture.Map.Profile.Rules.MissileRangeHexes;
        HexCell near = fixture.Land(true);
        HexCell far = fixture.Map.Hexes.Keys.First(cell => !HexGrid.Disk(fixture.Base, range).Contains(cell));
        Assert.Equal("Only missiles can launch.", FireRules.Check(fixture.Map, fixture.State, OrderFixture.One, new MissileLaunch(fixture.Air.Id, near)));
        Assert.Equal("That target is not on the map.", FireRules.Check(withMissile.Map, withMissile.State, OrderFixture.One, new MissileLaunch(missile.Id, HexGrid.ResolutionZeroCells()[0])));
        Assert.Equal($"That target is more than {range} hexes from the missile.", FireRules.Check(withMissile.Map, withMissile.State, OrderFixture.One, new MissileLaunch(missile.Id, far)));
        Assert.Null(FireRules.Check(withMissile.Map, withMissile.State, OrderFixture.One, new MissileLaunch(missile.Id, near)));
        Assert.Null(FireRules.Check(withMissile.Map, withMissile.State, OrderFixture.One, new MissileLaunch(missile.Id, fixture.Base)));
    }

    /// <summary>With fog on, a launch at an unexplored hex is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the explored rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unexplored text for a hex within range that the seat has no intel on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchAtAnUnexploredHexIsRefused()
    {
        OrderFixture fixture = OrderFixture.Start(true);
        (OrderFixture withMissile, MatchUnit missile) = fixture.WithOwn(fixture.Base, UnitType.Missile, 66);
        var view = AgentWars.Core.Fog.SeatPerspective.For(fixture.Map, withMissile.State, OrderFixture.One);
        HexCell hidden = HexGrid.Disk(fixture.Base, fixture.Map.Profile.Rules.MissileRangeHexes).First(cell => fixture.Map.Hexes.ContainsKey(cell) && !view.Explored.Contains(cell));
        Assert.Equal("A missile can only target a hex its side has explored.", FireRules.Check(withMissile.Map, withMissile.State, OrderFixture.One, new MissileLaunch(missile.Id, hidden)));
    }

    /// <summary>Weapon ranges match the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the range table and checks that the range test agrees with disk membership away from pentagons.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0, 1, 2, 3 and 0, and equal answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WeaponRangesMatchTheReference()
    {
        Assert.Equal([0, 1, 2, 3, 0], new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile }.Select(AgentWars.Core.Combat.CombatValues.WeaponRange));
        OrderFixture fixture = OrderFixture.Start(false);
        ImmutableArray<HexCell> disk = HexGrid.Disk(fixture.Base, 3);
        foreach (HexCell cell in fixture.Map.Hexes.Keys.Take(300))
        {
            Assert.Equal(disk.Contains(cell), HexRange.IsWithin(fixture.Base, cell, 3));
        }
    }
}
