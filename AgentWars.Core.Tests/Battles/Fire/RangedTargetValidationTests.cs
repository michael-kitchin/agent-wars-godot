using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Air;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests the check of a ranged target for a group of shooters.</summary>
/// <remarks>
/// <para>Purpose: Ports the four cases of the reference's <c>tacticalGroupRangedTargetValidation.test.ts</c> and adds the refusals in the order that its code gives them.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RangedTargetValidationTests
{
    /// <summary>Accepts naval fire at an adjacent enemy on clear plains.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "accepts opponent naval ranged to adjacent human on clear plains".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalFireAtAnAdjacentEnemyOnClearPlainsIsAccepted()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell near = FireFixtures.Ring(world, at, 1)[0];
        BattleContext context = FireFixtures.Over(world.With(BattleWorld.Sub(world.Ai, UnitType.Naval, 11, at), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, near)), FireFixtures.Terrain([]));

        Assert.True(RangedTargetValidation.Validate(context, [BattleWorld.Id(UnitType.Naval, 11)], near, world.Ai).IsValid);
    }

    /// <summary>Refuses naval fire over mountains.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "rejects opponent naval when mountain LOS blocks".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The refusal names the line of sight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalFireOverMountainsIsRefused()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell far = FireFixtures.Ring(world, at, 2)[0];
        BattleContext context = FireFixtures.Over(
            world.With(BattleWorld.Sub(world.Ai, UnitType.Naval, 11, at), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, far)),
            FireFixtures.Terrain(world.Cells.Select(cell => (cell, TerrainKind.Mountain))));

        BattleCheck check = RangedTargetValidation.Validate(context, [BattleWorld.Id(UnitType.Naval, 11)], far, world.Ai);

        Assert.Contains("Line of sight blocked by mountains", check.Reason, StringComparison.Ordinal);
    }

    /// <summary>Accepts infantry fire at an empty urban cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "accepts infantry shot at empty urban cell from snapshot flags".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryFireAtAnEmptyUrbanCellIsAccepted()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell urban = FireFixtures.Ring(world, at, 1).First(world.Core.Contains);
        BattleContext context = FireFixtures.Over(world.With(BattleWorld.Sub(world.Human, UnitType.Infantry, 1, at)), FireFixtures.Terrain([]));
        context = context with { Battle = context.Battle with { Urban = [urban] } };

        Assert.True(RangedTargetValidation.Validate(context, [BattleWorld.Id(UnitType.Infantry, 1)], urban, world.Human).IsValid);
        Assert.Equal(RangedTargetValidation.NothingToHit, RangedTargetValidation.Validate(context, [BattleWorld.Id(UnitType.Infantry, 1)], FireFixtures.Ring(world, at, 1).First(cell => cell != urban && world.Core.Contains(cell)), world.Human).Reason);
    }

    /// <summary>Accepts infantry fire at a cell that holds only a road or railway.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "accepts infantry shot at road-only strikeable cell". The corridor comes from the map's own sides, because the port reads them there.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryFireAtARoadOnlyStrikeableCellIsAccepted()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell corridor) = StrikeableInfrastructureTests.FindCorridor(world);
        HexCell from = found.Area.Core.First(cell => cell != corridor && HexRange.Distance(cell, corridor) == 1);
        BattleContext context = FireFixtures.Over(found with { Battle = found.Battle with { SubUnits = [BattleWorld.Sub(world.Human, UnitType.Infantry, 1, from)] } }, FireFixtures.Terrain([]));

        Assert.True(RangedTargetValidation.Validate(context, [BattleWorld.Id(UnitType.Infantry, 1)], corridor, world.Human).IsValid);
    }

    /// <summary>Refuses a target off the battle, a unit of another side, and a target out of range.</summary>
    /// <remarks>
    /// <para>Purpose: The first three refusals of the reference's code, in its order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's sentences, with the label of the unit where it has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusalNamesTheFirstProblemWithTheUnitLabel()
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        BattleContext context = FireFixtures.Over(world.With(BattleWorld.Sub(world.Human, UnitType.Infantry, 1, at), BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, FireFixtures.Ring(world, at, 3)[0])), FireFixtures.Terrain([]));
        SubUnitId mine = BattleWorld.Id(UnitType.Infantry, 1);
        string label = BattleLabels.Of(mine);
        HexCell outside = BattleArea.For(world.Map, world.Map.Hexes.Keys.Last()).Core[0];

        Assert.Equal(RangedTargetValidation.OutsideBattle, RangedTargetValidation.Validate(context, [mine], outside, world.Human).Reason);
        Assert.Equal($"{label}: Unit not in tactical battle.", RangedTargetValidation.Validate(context, [mine], FireFixtures.Ring(world, at, 3)[0], world.Ai).Reason);
        Assert.Equal($"{label}: Target out of range.", RangedTargetValidation.Validate(context, [mine], FireFixtures.Ring(world, at, 3)[0], world.Human).Reason);
    }
}
