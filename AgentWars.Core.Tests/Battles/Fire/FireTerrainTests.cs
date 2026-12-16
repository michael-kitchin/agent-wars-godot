using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests the terrain rules of ranged fire in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the ranged cases of the reference's <c>tacticalTerrainCombatModifiers.test.ts</c>: the range cap, mountain line of sight with and without a pentagon, and the land and water of the briefing. Its three march budget cases are in <c>MarchBudgetsTests</c>.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FireTerrainTests
{
    private static readonly HexCell A = BattleHexFixtures.Cell(44, 54);

    /// <summary>Reads the flags of rubble on plains.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's rubble flag case: a rubble cell stays urban-or-rubble even when its kind is plains, and is not urban.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Rubble counts, urban does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleOnPlainsCountsAsUrbanOrRubble()
    {
        TacticalTerrain terrain = FireFixtures.Terrain([(A, TerrainKind.Plains)], PlannerFixtures.Flags(rubble: [A]));

        Assert.True(FireTerrain.IsUrbanOrRubble(terrain, A));
        Assert.DoesNotContain(A, terrain.Flags.Urban);
    }

    /// <summary>Reads the ranged cap of armor in a forest.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's forest cap case: armor reaches one cell, naval keeps its ten.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 1 and 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorInForestCapsRangedRangeToOne()
    {
        TacticalTerrain terrain = FireFixtures.Terrain([(A, TerrainKind.Forest)]);

        Assert.Equal(1, FireTerrain.MaxRange(terrain, UnitType.Armor, A));
        Assert.Equal(10, FireTerrain.MaxRange(terrain, UnitType.Naval, A));
    }

    /// <summary>Reads the ranges on a road and a railway.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's road and rail case: a line on a cell leaves the printed ranges as they are.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Armor 5, naval 10, infantry 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARoadOrRailKeepsTheRangedBaselines()
    {
        HexCell road = BattleHexFixtures.Cell(60, 70);
        HexCell rail = BattleHexFixtures.Cell(60, 71);
        var lines = new Dictionary<HexCell, TransportMasks>
        {
            [road] = new TransportMasks(BattleHexFixtures.Slots(road, _ => true), BattleHexFixtures.Slots(road, _ => false)),
            [rail] = new TransportMasks(BattleHexFixtures.Slots(rail, _ => false), BattleHexFixtures.Slots(rail, _ => true)),
        };
        TacticalTerrain terrain = PlannerFixtures.Ground(TerrainKind.Plains, [(road, TerrainKind.Desert), (rail, TerrainKind.Desert)], lines);

        Assert.Equal(BattleRanges.Ranged(UnitType.Armor), FireTerrain.MaxRange(terrain, UnitType.Armor, road));
        Assert.Equal(BattleRanges.Ranged(UnitType.Naval), FireTerrain.MaxRange(terrain, UnitType.Naval, road));
        Assert.Equal(BattleRanges.Ranged(UnitType.Infantry), FireTerrain.MaxRange(terrain, UnitType.Infantry, rail));
    }

    /// <summary>Reads the cap on forest, urban and rubble cells that also carry a road.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that the three kinds of cell still cap infantry and armor.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every cap is 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForestUrbanAndRubbleStillCapInfantryAndArmor()
    {
        HexCell forest = BattleHexFixtures.Cell(62, 70);
        HexCell urban = BattleHexFixtures.Cell(62, 71);
        HexCell rubble = BattleHexFixtures.Cell(63, 70);
        TacticalTerrain terrain = FireFixtures.Terrain(
            [(forest, TerrainKind.Forest), (urban, TerrainKind.Plains), (rubble, TerrainKind.Plains)],
            PlannerFixtures.Flags(urban: [urban], rubble: [rubble]));

        Assert.Equal(1, FireTerrain.MaxRange(terrain, UnitType.Armor, forest));
        Assert.Equal(1, FireTerrain.MaxRange(terrain, UnitType.Armor, urban));
        Assert.Equal(1, FireTerrain.MaxRange(terrain, UnitType.Infantry, rubble));
    }

    /// <summary>Reads the line to an adjacent mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that a mountain target does not block a shot at it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Nobody is blocked and the trace holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAdjacentMountainTargetDoesNotBlock()
    {
        HexCell b = BattleHexFixtures.FirstNeighbor(A);
        TacticalTerrain terrain = FireFixtures.Terrain([(A, TerrainKind.Plains), (b, TerrainKind.Mountain)]);

        Assert.Equal(2, HexRange.Path(A, b)?.Length);
        Assert.All([UnitType.Naval, UnitType.Armor, UnitType.Infantry], type => Assert.False(FireTerrain.MountainLine(terrain, A, b, type).Blocked));
        Assert.False(FireTerrain.MountainLine(terrain, A, b, UnitType.Armor).TraceFailed);
    }

    /// <summary>Reads the line from a mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that armor on a mountain may fire at an adjacent plain.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Not blocked, trace held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorOnAMountainCanFireAtAnAdjacentPlain()
    {
        HexCell b = BattleHexFixtures.FirstNeighbor(A);
        TacticalTerrain terrain = FireFixtures.Terrain([(A, TerrainKind.Mountain), (b, TerrainKind.Plains)]);

        LineOfSight line = FireTerrain.MountainLine(terrain, A, b, UnitType.Armor);

        Assert.False(line.TraceFailed);
        Assert.False(line.Blocked);
    }

    /// <summary>Finds a cell two steps from a start with a cell strictly between.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>pathWithMiddleCell</c>.</para>
    /// <para>When to use: By the cases of a mountain between two cells.</para>
    /// <para>Expected outcome: The middle and the target cell.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="origin">The first cell.</param>
    private static (HexCell Middle, HexCell Target) WithMiddle(HexCell origin)
    {
        foreach (HexCell target in HexGrid.Disk(origin, 2))
        {
            if (HexRange.Path(origin, target) is { Length: >= 3 } path && path[0] == origin && path[^1] == target)
            {
                return (path[1], target);
            }
        }

        throw new InvalidOperationException("No path with an intervening cell.");
    }

    /// <summary>Reads a mountain between two cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that a mountain between blocks armor, naval and air but not infantry.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Blocked for three types, free for infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMountainBetweenBlocksArmorNavalAndAirButNotInfantry()
    {
        HexCell origin = BattleHexFixtures.Cell(47, 57);
        (HexCell middle, HexCell target) = WithMiddle(origin);
        TacticalTerrain terrain = FireFixtures.Terrain([(origin, TerrainKind.Plains), (middle, TerrainKind.Mountain), (target, TerrainKind.Plains)]);

        Assert.True(FireTerrain.MountainLine(terrain, origin, target, UnitType.Armor).Blocked);
        Assert.True(FireTerrain.MountainLine(terrain, origin, target, UnitType.Naval).Blocked);
        Assert.True(FireTerrain.MountainLine(terrain, origin, target, UnitType.Air).Blocked);
        Assert.False(FireTerrain.MountainLine(terrain, origin, target, UnitType.Infantry).Blocked);
    }

    /// <summary>Reads clear terrain across a pentagon.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that clear ground stays shootable when H3's line crosses an icosahedron face.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No failed trace and no block, for air, armor and naval.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClearTerrainStaysShootableAcrossAFaceBoundary()
    {
        (_, FireFixtures.CrossingPair pair) = FireFixtures.Crossing();
        TacticalTerrain terrain = FireFixtures.Terrain(pair.Area.Cells.Select(cell => (cell, TerrainKind.Plains)));

        foreach (UnitType type in new[] { UnitType.Air, UnitType.Armor, UnitType.Naval })
        {
            LineOfSight line = FireTerrain.MountainLine(terrain, pair.Origin, pair.Crossing, type);
            Assert.False(line.TraceFailed, $"{type} trace failed");
            Assert.False(line.Blocked, $"{type} blocked");
        }
    }

    /// <summary>Reads a mountain between the cells of a pentagon pair.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that a mountain still blocks across a face boundary.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Blocked for naval, with the trace held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMountainStillBlocksAcrossAFaceBoundary()
    {
        (_, FireFixtures.CrossingPair pair) = FireFixtures.Crossing();
        ImmutableArray<HexCell> path = HexRange.Path(pair.Origin, pair.Crossing) ?? throw new InvalidOperationException("No path.");
        Assert.True(path.Length >= 3, "The pair needs an intervening cell.");
        TacticalTerrain terrain = FireFixtures.Terrain(pair.Area.Cells.Select(cell => (cell, cell == path[1] ? TerrainKind.Mountain : TerrainKind.Plains)));

        LineOfSight line = FireTerrain.MountainLine(terrain, pair.Origin, pair.Crossing, UnitType.Naval);

        Assert.False(line.TraceFailed);
        Assert.True(line.Blocked);
    }

    /// <summary>Reads land and water for the briefing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that wetlands and coast are land even when the hex is ocean.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Land, land, water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WetlandsAndCoastAreLandEvenInAWaterHex()
    {
        HexCell wetlands = BattleHexFixtures.Cell(12, 34);
        HexCell[] ring = [.. HexGrid.Disk(wetlands, 1).Where(cell => cell != wetlands)];
        TacticalTerrain terrain = PlannerFixtures.Ground(TerrainKind.Water, [(wetlands, TerrainKind.Wetlands), (ring[0], TerrainKind.Water), (ring[1], TerrainKind.Coastal)]);

        Assert.False(FireTerrain.IsWater(terrain, wetlands));
        Assert.False(FireTerrain.IsWater(terrain, ring[1]));
        Assert.True(FireTerrain.IsWater(terrain, ring[0]));
    }

    /// <summary>Reads a direct shot through a mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case that a naval shot is refused through an intervening mountain.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Refused for naval, allowed with no mountain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADirectShotIsRefusedThroughAMountain()
    {
        HexCell origin = BattleHexFixtures.Cell(45, 55);
        (HexCell middle, HexCell target) = WithMiddle(origin);
        HashSet<HexCell> footprint = [origin, middle, target];
        TacticalTerrain blocked = FireFixtures.Terrain([(origin, TerrainKind.Plains), (middle, TerrainKind.Mountain), (target, TerrainKind.Plains)]);
        TacticalTerrain clear = FireFixtures.Terrain([(origin, TerrainKind.Plains), (middle, TerrainKind.Plains), (target, TerrainKind.Plains)]);

        Assert.False(FireTerrain.DirectShotPasses(blocked, footprint, UnitType.Naval, origin, target));
        Assert.True(FireTerrain.DirectShotPasses(clear, footprint, UnitType.Naval, origin, target));
        Assert.False(FireTerrain.DirectShotPasses(clear, new HashSet<HexCell> { origin }, UnitType.Naval, origin, target));
    }
}
