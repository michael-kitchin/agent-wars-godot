using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests of the order of the strategic phases in a battle beat, as the air and ranged phase runs them.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>tacticalStrategicOrderingAlignment.test.ts</c> that the other air tests do not already cover: the playback rows with no air order, an infrastructure shot that misses and one that hits, a strike that leaves siblings, the counter-fire of an urban strike, anti-air from infantry, and the air cover of the struck cell.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirOrderingAlignmentTests
{
    /// <summary>Gives the uniform draw of a die face.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalUniformForCombatDieFace</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A draw in the first half of the face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="face">The face from 1 to 20.</param>
    private static double Face(int face) => AirRangedPhaseTests.Face(face);

    /// <summary>Finds an urban cell that is neither an airport nor a seaport, with a neighbor to shoot from.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first row of <c>res_t_feature_overrides</c> that is urban and not rubble.</para>
    /// <para>When to use: By the cases that strike or shoot at infrastructure.</para>
    /// <para>Expected outcome: A context on that hex, the urban cell and a neighbor in the footprint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    private static (BattleContext Context, HexCell Urban, HexCell Neighbor) UrbanScene(BattleWorld world)
    {
        (BattleContext found, HexCell urban) = RangedRubbleTests.Find(world, (_, cell) => cell.IsUrban && !cell.IsAirport && !cell.IsSeaport);
        HexCell neighbor = found.Cells.First(cell => cell != urban && HexRange.Distance(urban, cell) == 1);
        return (FireFixtures.Over(found, FireFixtures.Terrain(found.Cells.Select(cell => (cell, TerrainKind.Plains)))), urban, neighbor);
    }

    /// <summary>Leaves the air playback lists empty when there is no air order.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged phase with no strike keeps the strike moves, cells and removals empty.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No attempt and no list entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoAirOrdersLeaveTheAirPlaybackEmpty()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban, HexCell neighbor) = UrbanScene(world);
        SubUnit gun = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, neighbor);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [gun] } };

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([], [new BeatFire(gun.Id, urban)], []), world.Human, new ScriptedRandomSource(Face(20)));

        Assert.Equal(0, result.AirStrikeAttempts);
        Assert.Empty(result.StrikeMoves);
        Assert.Empty(result.StrikeCells);
        Assert.Empty(result.AirPhaseRemoved);
    }

    /// <summary>Leaves an urban cell standing when the infrastructure shot misses.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's infra-only miss case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No rubble in the state and no event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnInfrastructureShotThatMissesLeavesTheCellUrban()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban, HexCell neighbor) = UrbanScene(world);
        SubUnit gun = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, neighbor);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [gun] } };

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([], [new BeatFire(gun.Id, urban)], []), world.Human, new ScriptedRandomSource(Face(20)));

        Assert.False(result.State.Rubble.ContainsKey(urban));
        Assert.Empty(result.Infrastructure);
    }

    /// <summary>Turns an urban cell to rubble when the infrastructure shot hits.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's infra-only hit case, with no air unit removed.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cell is rubble, one event is reported and the hex has one urban cell fewer than before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnInfrastructureShotThatHitsTurnsTheCellToRubble()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban, HexCell neighbor) = UrbanScene(world);
        SubUnit gun = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, neighbor);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [gun] } };
        int before = CellFeatures.Count(context.Map, context.State, context.Battle.Hex).UrbanCells;

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([], [new BeatFire(gun.Id, urban)], []), world.Human, new ScriptedRandomSource(Face(1)));

        Assert.NotEmpty(result.Infrastructure);
        Assert.Empty(result.AirPhaseRemoved);
        Assert.True(result.State.Rubble.ContainsKey(urban));
        Assert.Equal(before - 1, CellFeatures.Count(context.Map, result.State, context.Battle.Hex).UrbanCells);
    }

    /// <summary>Counts an urban air strike in the hex's urban cells and in one playback row for each attempt.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's urban strike case after the rollup.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One urban cell fewer, an event, one move for the attempt and the struck cell in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUrbanStrikeLowersTheUrbanCountAndGivesOnePlaybackRow()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban, _) = UrbanScene(world);
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, urban);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [air] } };
        int before = CellFeatures.Count(context.Map, context.State, context.Battle.Hex).UrbanCells;

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([new BeatStrike(air.Id, urban, StrikeTarget.Urban)], [], []), world.Human, new ScriptedRandomSource(0.15, 0.95));

        Assert.NotEmpty(result.Infrastructure);
        Assert.Equal(before - 1, CellFeatures.Count(context.Map, result.State, context.Battle.Hex).UrbanCells);
        Assert.Equal(result.AirStrikeAttempts, result.StrikeMoves.Length);
        Assert.Contains(urban, result.StrikeCells);
    }

    /// <summary>Removes one sub-unit of a parent and keeps its sibling.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sibling case: a strike hits, the sibling's anti-air misses.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One armor sub-unit survives and there is one air strike kill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikeRemovesOneSubUnitWhenSiblingsRemain()
    {
        var world = BattleWorld.Start();
        HexCell target = FireFixtures.Ring(world, world.Center, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, world.Center);
        SubUnit first = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, target);
        SubUnit second = new(new SubUnitId(first.Id.Parent, 2), world.Ai, UnitType.Armor, target);
        BattleContext context = FireFixtures.Over(world.With(air, first, second), FireFixtures.Terrain([]));

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([new BeatStrike(air.Id, target, StrikeTarget.Units)], [], []), world.Human, new ScriptedRandomSource(Face(1), Face(20)));

        Assert.Single(result.Battle.SubUnits.Where(unit => unit.Parent == first.Parent));
        Assert.Equal(2, result.Battle.SubUnits.Length);
        Assert.Single(result.KillsByAirStrike);
    }

    /// <summary>Removes the striker with the counter-fire of an urban cell and writes no air strike kill row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's infrastructure counterattack case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The air unit is removed, no kill row names it and it is on the air playback list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCounterFireOfAnUrbanCellRemovesTheStrikerWithNoKillRow()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban, HexCell neighbor) = UrbanScene(world);
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, neighbor);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [air] } };

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([new BeatStrike(air.Id, urban, StrikeTarget.Urban)], [], []), world.Human, new ScriptedRandomSource(Face(1), Face(1)));

        Assert.Empty(result.KillsByAirStrike);
        Assert.Contains(result.Removed, unit => unit.Id == air.Id);
        Assert.Equal([air.Id], result.AirPhaseRemoved.Select(unit => unit.Id));
    }

    /// <summary>Lets infantry in the struck cell shoot at the striker.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's anti-air case: a missed strike still draws an anti-air die, and the dice are logged in that order on the target cell.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The striker falls to the infantry, which survives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryInTheTargetCellCanShootAtAStrikingAirUnit()
    {
        var world = BattleWorld.Start();
        HexCell target = world.Center;
        HexCell home = FireFixtures.Ring(world, target, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, home);
        SubUnit sibling = new(new SubUnitId(air.Id.Parent, 2), world.Human, UnitType.Air, home);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, target);
        BattleContext context = FireFixtures.Over(world.With(air, sibling, infantry), FireFixtures.Terrain([]));

        AirRangedResult result = AirRangedPhase.Run(context, new AirRangedOrders([new BeatStrike(air.Id, target, StrikeTarget.Units)], [], []), world.Human, new ScriptedRandomSource(Face(20), Face(1)));

        Assert.Empty(result.KillsByAirStrike);
        BattleKill kill = Assert.Single(result.KillsByReturnFire);
        Assert.Equal(air.Id, kill.Victim);
        Assert.Equal([infantry.Id], kill.Killers);
        Assert.Contains(result.Removed, unit => unit.Id == air.Id);
        Assert.Equal([air.Id], result.AirPhaseRemoved.Select(unit => unit.Id));
        Assert.Equal([(DieRollKind.AirStrike, 20, target), (DieRollKind.AntiAir, 1, target)], result.AirDice.Select(roll => (roll.Kind, roll.Face, roll.Cell)));
        Assert.Contains(result.Battle.SubUnits, unit => unit.Id == infantry.Id);
    }

    /// <summary>Gives forest air cover against a strike roll of 10 that hits on plains.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cover case: the air attack of 10 loses one to forest.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A miss on forest and a kill on plains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForestAirCoverTurnsATenIntoAMissThatHitsOnPlains()
    {
        var world = BattleWorld.Start();
        HexCell target = world.Center;
        HexCell home = FireFixtures.Ring(world, target, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, home);
        SubUnit infantry = BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, target);
        var orders = new AirRangedOrders([new BeatStrike(air.Id, target, StrikeTarget.Units)], [], []);
        BattleContext plains = FireFixtures.Over(world.With(air, infantry), FireFixtures.Terrain(world.Cells.Select(cell => (cell, TerrainKind.Plains))));
        BattleContext forest = FireFixtures.Over(world.With(air, infantry), FireFixtures.Terrain(world.Cells.Select(cell => (cell, cell == target ? TerrainKind.Forest : TerrainKind.Plains))));

        AirRangedResult inForest = AirRangedPhase.Run(forest, orders, world.Human, new ScriptedRandomSource(Face(10), Face(20)));
        AirRangedResult onPlains = AirRangedPhase.Run(plains, orders, world.Human, new ScriptedRandomSource(Face(10)));

        Assert.Empty(inForest.KillsByAirStrike);
        Assert.Empty(inForest.KillsByReturnFire);
        Assert.Equal([infantry.Id], onPlains.KillsByAirStrike.Select(kill => kill.Victim));
        Assert.Empty(onPlains.KillsByReturnFire);
    }
}
