using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests of the air and ranged phase of a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalRangedCargoRemoval.test.ts</c> and covers the order of the phase, the dice logs and the parent sync.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirRangedPhaseTests
{
    /// <summary>Gives the uniform draw that rolls a die face.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the faces of the scripts as the reference's fixtures do.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A value that rolls the face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static double Face(int face) => (face - 0.5) / CombatValues.DieSides;

    /// <summary>Gives a sub-unit with a slot of its parent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts sibling sub-units under one parent.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SubUnit Slot(Owner owner, UnitType type, int number, int slot, HexCell cell, SubUnitId? carrier = null) =>
        new(new SubUnitId(BattleWorld.Id(type, number).Parent, slot), owner, type, cell) { EmbarkedOn = carrier };

    /// <summary>Removes the infantry aboard an air unit that ranged fire destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cargo removal case: the cargo is lost, listed and credited to the same killers.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The air unit and its infantry are gone, and their siblings stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedFireThatDestroysAnAirUnitRemovesItsEmbarkedInfantry()
    {
        var world = BattleWorld.Start();
        HexCell carrierCell = world.Center;
        HexCell shooterCell = FireFixtures.Ring(world, carrierCell, 1)[0];
        SubUnit air = Slot(world.Human, UnitType.Air, 1, 1, carrierCell);
        SubUnit airSibling = Slot(world.Human, UnitType.Air, 1, 2, shooterCell);
        SubUnit infantry = Slot(world.Human, UnitType.Infantry, 1, 1, carrierCell, air.Id);
        SubUnit infantrySibling = Slot(world.Human, UnitType.Infantry, 1, 2, shooterCell);
        SubUnit armor = Slot(world.Ai, UnitType.Armor, 1, 1, shooterCell);
        SubUnit armorSibling = Slot(world.Ai, UnitType.Armor, 1, 2, shooterCell);
        BattleContext context = FireFixtures.Over(world.With(air, airSibling, infantry, infantrySibling, armor, armorSibling), FireFixtures.Terrain([]));
        var orders = new AirRangedOrders([], [new BeatFire(armor.Id, carrierCell)], []);

        AirRangedResult result = AirRangedPhase.Run(context, orders, world.Ai, new ScriptedRandomSource(Face(1), Face(20), Face(20), Face(20)));

        Assert.DoesNotContain(result.Battle.SubUnits, unit => unit.Id == air.Id || unit.Id == infantry.Id);
        Assert.Contains(result.Removed, unit => unit.Id == air.Id);
        Assert.Contains(result.Removed, unit => unit.Id == infantry.Id);
        BattleKill[] edges = [.. result.KillsByDirectFire, .. result.KillsByReturnFire];
        BattleKill carrierKill = edges.First(edge => edge.Victim == air.Id);
        BattleKill cargoKill = edges.First(edge => edge.Victim == infantry.Id);
        Assert.Equal(carrierKill.Killers, cargoKill.Killers);
        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == airSibling.Id);
        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == infantrySibling.Id);
    }

    /// <summary>Sorts strikes by the attacker's cell and then by unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's strike order.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A new list in cell order, ties by unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StrikesSortByAttackerCellThenUnit()
    {
        var world = BattleWorld.Start();
        HexCell low = world.Core.Min();
        HexCell high = world.Core.Max();
        SubUnit first = BattleWorld.Sub(world.Human, UnitType.Air, 1, high);
        SubUnit second = BattleWorld.Sub(world.Human, UnitType.Air, 2, low);
        SubUnit third = BattleWorld.Sub(world.Human, UnitType.Air, 3, low);
        BeatStrike[] strikes = [new(first.Id, low, StrikeTarget.Units), new(third.Id, low, StrikeTarget.Units), new(second.Id, low, StrikeTarget.Units)];

        ImmutableArray<BeatStrike> sorted = AirRangedPhase.Sorted(strikes, [first, second, third]);

        Assert.Equal([second.Id, third.Id, first.Id], sorted.Select(strike => strike.Unit));
    }

    /// <summary>Logs the air dice and the ranged dice apart on one stream.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two dice logs share one draw order: strikes first, then ranged fire.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The strike die is in the air log and the shots are in the ranged log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirAndRangedDiceAreLoggedApartInDrawOrder()
    {
        var world = BattleWorld.Start();
        HexCell target = FireFixtures.Ring(world, world.Center, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, world.Center);
        SubUnit gun = BattleWorld.Sub(world.Human, UnitType.Armor, 2, world.Center);
        SubUnit enemy = BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, target);
        BattleContext context = FireFixtures.Over(world.With(air, gun, enemy), FireFixtures.Terrain([]));
        var orders = new AirRangedOrders([new BeatStrike(air.Id, target, StrikeTarget.Units)], [new BeatFire(gun.Id, target)], []);

        AirRangedResult result = AirRangedPhase.Run(context, orders, null, new ScriptedRandomSource(Face(20)));

        Assert.Equal(1, result.AirStrikeAttempts);
        Assert.Equal(DieRollKind.AirStrike, result.AirDice[0].Kind);
        Assert.Equal(DieRollKind.Ranged, result.RangedDice[0].Kind);
        Assert.Equal([target], result.StrikeCells);
        Assert.Single(result.StrikeMoves);
        Assert.True(result.ShotLines.Length > 0);
    }

    /// <summary>Deletes a strategic unit when its last sub-unit is lost.</summary>
    /// <remarks>
    /// <para>Purpose: The reference syncs the roster after the phase.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The destroyed parent is listed and leaves the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AParentWithNoSubUnitLeftIsDeletedFromTheRoster()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        HexCell shooterCell = FireFixtures.Ring(world, cell, 1)[0];
        SubUnit victim = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, cell);
        SubUnit gun = BattleWorld.Sub(world.Ai, UnitType.Armor, 11, shooterCell);
        BattleContext context = FireFixtures.Over(world.With(victim, gun), FireFixtures.Terrain([]));
        MatchUnit parent = context.State.Units.First(unit => unit.Id == victim.Parent);

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([], [new BeatFire(gun.Id, cell)], []), world.Ai, new ScriptedRandomSource(Face(1), Face(20)));

        Assert.Empty(result.Battle.SubUnits.Where(unit => unit.Id == victim.Id));
        Assert.Contains(result.DestroyedParents, unit => unit.Id == parent.Id);
        Assert.DoesNotContain(result.State.Units, unit => unit.Id == parent.Id);
    }

    /// <summary>Spends a hit on a fortified cell of the controller.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's soak applies to ranged hits on units of the side that holds the hex.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The defender survives, the fortification is gone and the cell is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedCellOfTheControllerSoaksARangedHit()
    {
        var world = BattleWorld.Start();
        HexCell cell = world.Center;
        HexCell shooterCell = FireFixtures.Ring(world, cell, 1)[0];
        SubUnit defender = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, cell);
        SubUnit gun = BattleWorld.Sub(world.Ai, UnitType.Armor, 11, shooterCell);
        BattleContext context = FireFixtures.Over(world.With(defender, gun), FireFixtures.Terrain([]));
        MatchState state = context.State with
        {
            Control = context.State.Control.SetItem(context.Battle.Hex, world.Human),
            FortifiedCells = context.State.FortifiedCells.SetItem(context.Battle.Hex, [cell]),
        };

        AirRangedResult result = AirRangedPhase.Run(context with { State = state }, new AirRangedOrders([], [new BeatFire(gun.Id, cell)], []), world.Ai, new ScriptedRandomSource(Face(1), Face(20)));

        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == defender.Id);
        Assert.Empty(result.State.FortifiedCells[context.Battle.Hex]);
        Assert.Equal(cell, result.Fortifications.Single().Cell);
    }
}
