using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Battles.Movement.BattleHexFixtures;
using static AgentWars.Core.Tests.Battles.Movement.PlannerFixtures;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>The terrain bonus stops of a march: a stop ends a beat, and a stop is used only when it arrives in fewer beats.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchBeatSearchTests
{
    /// <summary>Plans a march along cells with the given kinds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>planOver</c> of the beat search tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The planner's answer for the first to the goal cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells. The first is the start and the last the goal unless one is given.</param>
    /// <param name="kinds">The kind of each cell.</param>
    /// <param name="type">The type the mover marches as.</param>
    /// <param name="budget">The movement points of a beat.</param>
    /// <param name="options">The bonus category, the goal and the roads.</param>
    private static MarchPlan Over(IReadOnlyList<HexCell> cells, TerrainKind[] kinds, UnitType type, double budget, Options options)
    {
        TacticalTerrain terrain = Ground(TerrainKind.Plains, cells.Select((cell, index) => (cell, kinds[index])), options.Roads);
        var context = Context(terrain, type, cells, new MarchEnds(cells[0], options.Goal ?? cells[^1])) with { TerrainBonusCategory = options.Category };
        return MarchPlanner.Plan(context, budget);
    }

    /// <summary>The optional arguments of a plan.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="PlanOver"/> within its argument limit.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Category">The terrain bonus category, or null.</param>
    /// <param name="Goal">The goal, or null for the last cell.</param>
    /// <param name="Roads">The lines of the cells, or null.</param>
    private sealed record Options(TacticalMovementCategory? Category, HexCell? Goal = null, Dictionary<HexCell, TransportMasks>? Roads = null);

    /// <summary>Asserts that two plans say the same.</summary>
    /// <remarks>
    /// <para>Purpose: A record of plans does not compare its paths by cells.</para>
    /// <para>When to use: Where the reference compares two plans deeply.</para>
    /// <para>Expected outcome: Passes when every field and every cell of the paths equal.</para>
    /// <para>Exceptions: Fails the test otherwise.</para>
    /// </remarks>
    /// <param name="expected">The plan expected.</param>
    /// <param name="actual">The plan found.</param>
    private static void AssertSamePlan(MarchPlan expected, MarchPlan actual)
    {
        Assert.Equal(expected with { Path = null }, actual with { Path = null });
        Assert.Equal(expected.Path ?? [], actual.Path ?? []);
    }

    /// <summary>Mountain-born armor enters an adjacent mountain this beat and stops there.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMountainBornArmorEntersAnAdjacentMountainThisBeatAndStopsThere()
    {
        ImmutableArray<HexCell> cells = Line(2);
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Mountain];
        MarchPlan plan = Over(cells, kinds, UnitType.Armor, 4, new Options(TacticalMovementCategory.Mountains));

        Assert.True(plan.ReachableThisTurn);
        Assert.Equal(cells, plan.Path);
        Assert.Equal(cells[1], plan.StopCell);
        Assert.True(plan.ConsumedFullPath);
        Assert.Equal(4, plan.TotalCost);
        Assert.True(plan.UsesTerrainBonus);

        MarchPlan off = Over(cells, kinds, UnitType.Armor, 4, new Options(null));

        Assert.False(off.Reachable);
    }

    /// <summary>Each mountain stop ends a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachMountainStopEndsABeat()
    {
        ImmutableArray<HexCell> three = Line(3);
        MarchPlan across = Over(three, [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Plains], UnitType.Armor, 4, new Options(TacticalMovementCategory.Mountains));

        Assert.False(across.ReachableThisTurn);
        Assert.Equal(three[1], across.StopCell);
        Assert.Equal(2, Math.Ceiling(across.TotalCost / 4));

        ImmutableArray<HexCell> four = Line(4);
        MarchPlan twoMountains = Over(four, [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Mountain, TerrainKind.Plains], UnitType.Armor, 4, new Options(TacticalMovementCategory.Mountains));

        Assert.Equal(four[1], twoMountains.StopCell);
        Assert.Equal(3, Math.Ceiling(twoMountains.TotalCost / 4));
    }

    /// <summary>A road through mountains keeps its normal route.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARoadThroughMountainsKeepsItsNormalRoute()
    {
        ImmutableArray<HexCell> cells = Line(5);
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Mountain, TerrainKind.Mountain, TerrainKind.Plains];
        Dictionary<HexCell, TransportMasks> roads = RoadOn(cells);
        MarchPlan withBonus = Over(cells, kinds, UnitType.Armor, 4, new Options(TacticalMovementCategory.Mountains, null, roads));

        Assert.True(withBonus.Reachable);
        Assert.False(withBonus.UsesTerrainBonus);
        AssertSamePlan(Over(cells, kinds, UnitType.Armor, 4, new Options(null, null, roads)), withBonus);
    }

    /// <summary>A detour that arrives in as many beats is kept.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADetourThatArrivesInAsManyBeatsIsKept()
    {
        ImmutableArray<HexCell> line = Line(3);
        (HexCell first, HexCell second) = DetourAroundMiddle(line);
        HexCell[] cells = [.. line, first, second];
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Plains, TerrainKind.Plains, TerrainKind.Plains];
        var options = new Options(TacticalMovementCategory.Mountains, line[2]);
        MarchPlan withBonus = Over(cells, kinds, UnitType.Armor, 2, options);

        Assert.False(withBonus.UsesTerrainBonus);
        AssertSamePlan(Over(cells, kinds, UnitType.Armor, 2, options with { Category = null }), withBonus);
        Assert.Equal([line[0], first, second, line[2]], withBonus.Path);
    }

    /// <summary>A stop replaces a detour that takes more beats.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStopReplacesADetourThatTakesMoreBeats()
    {
        ImmutableArray<HexCell> line = Line(3);
        (HexCell first, HexCell second) = DetourAroundMiddle(line);
        HexCell[] cells = [.. line, first, second];
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Plains, TerrainKind.Forest, TerrainKind.Forest];
        MarchPlan plan = Over(cells, kinds, UnitType.Armor, 2, new Options(TacticalMovementCategory.Mountains, line[2]));

        Assert.True(plan.UsesTerrainBonus);
        Assert.Equal(line, plan.Path);
        Assert.Equal(line[1], plan.StopCell);
        Assert.Equal(2, Math.Ceiling(plan.TotalCost / 2));
    }

    /// <summary>Wetlands-born naval enters one wetlands cell per beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWetlandsBornNavalEntersOneWetlandsCellPerBeat()
    {
        ImmutableArray<HexCell> cells = Line(3);
        TerrainKind[] kinds = [TerrainKind.Water, TerrainKind.Wetlands, TerrainKind.Wetlands];
        MarchPlan first = Over(cells, kinds, UnitType.Naval, 3, new Options(TacticalMovementCategory.Wetlands, cells[1]));

        Assert.True(first.ReachableThisTurn);
        Assert.True(first.UsesTerrainBonus);

        MarchPlan second = Over(cells, kinds, UnitType.Naval, 3, new Options(TacticalMovementCategory.Wetlands));

        Assert.False(second.ReachableThisTurn);
        Assert.Equal(cells[1], second.StopCell);
        Assert.Equal(2, Math.Ceiling(second.TotalCost / 3));
        Assert.False(Over(cells, kinds, UnitType.Naval, 3, new Options(null, cells[1])).Reachable);
    }

    /// <summary>Infantry and plains-born naval gain no birth-terrain step.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryAndPlainsBornNavalGainNoBirthTerrainStep()
    {
        ImmutableArray<HexCell> wetlands = Line(3);
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Wetlands, TerrainKind.Plains];
        AssertSamePlan(Over(wetlands, kinds, UnitType.Infantry, 2, new Options(null)), Over(wetlands, kinds, UnitType.Infantry, 2, new Options(TacticalMovementCategory.Wetlands)));

        ImmutableArray<HexCell> plains = Line(2);
        TacticalMovementCategory? navalBirth = MarchBudgets.TerrainBonusCategory(true, UnitType.Naval, TerrainKind.Plains);

        Assert.False(Over(plains, [TerrainKind.Water, TerrainKind.Plains], UnitType.Naval, 3, new Options(navalBirth)).Reachable);
    }

    /// <summary>Leaving a road onto off-road birth terrain ends the beat, and the road cells before it do not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LeavingARoadOntoOffRoadBirthTerrainEndsTheBeat()
    {
        ImmutableArray<HexCell> cells = Line(4);
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Mountain, TerrainKind.Plains];
        Dictionary<HexCell, TransportMasks> roads = RoadOn(cells.Take(2));
        var bonus = new Options(TacticalMovementCategory.Mountains, cells[1], roads);
        MarchPlan ontoRoad = Over(cells, kinds, UnitType.Armor, 4, bonus);

        Assert.True(ontoRoad.ReachableThisTurn);
        Assert.False(ontoRoad.UsesTerrainBonus);

        MarchPlan offRoad = Over(cells, kinds, UnitType.Armor, 4, bonus with { Goal = cells[2] });

        Assert.True(offRoad.ReachableThisTurn);
        Assert.True(offRoad.UsesTerrainBonus);
        Assert.Equal(cells[2], offRoad.StopCell);
        Assert.False(Over(cells, kinds, UnitType.Armor, 4, new Options(null, cells[2], roads)).Reachable);

        MarchPlan beyond = Over(cells, kinds, UnitType.Armor, 4, new Options(TacticalMovementCategory.Mountains, null, roads));

        Assert.Equal(cells[2], beyond.StopCell);
        Assert.Equal(2, Math.Ceiling(beyond.TotalCost / 4));
    }
}
