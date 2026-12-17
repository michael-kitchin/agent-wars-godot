using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Tests the class of one battle march step under the terrain bonus.</summary>
/// <remarks>
/// <para>Purpose: Ports the 3 cases of the reference's <c>tacticalMarchStepCost.test.ts</c>.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchStepCostTests
{
    /// <summary>Classifies the step into the second cell of a two-cell line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>classifyInto</c>: the start is plains, or water for a naval unit, and the destination has the kind and flags of the case.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The class of the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The destination's kind.</param>
    /// <param name="moveType">The unit type that moves.</param>
    /// <param name="category">The terrain bonus category, or null.</param>
    /// <param name="flags">The urban, rubble and seaport cells, in terms of the destination.</param>
    /// <param name="road">Whether both cells carry a road.</param>
    private static MarchStepClass ClassifyInto(TerrainKind kind, UnitType moveType, TacticalMovementCategory? category, Func<HexCell, TerrainFlags> flags, bool road = false)
    {
        ImmutableArray<HexCell> line = BattleHexFixtures.Line(2);
        HexCell from = line[0];
        HexCell to = line[1];
        var kinds = new Dictionary<HexCell, TerrainKind> { [from] = moveType == UnitType.Naval ? TerrainKind.Water : TerrainKind.Plains, [to] = kind };
        var terrain = new TacticalTerrain(kinds, TerrainKind.Plains, flags(to), road ? BattleHexFixtures.RoadOn(line) : new Dictionary<HexCell, TransportMasks>());
        var context = new MarchStepContext(terrain, moveType, new MarchSet(line), new MarchEnds(from, to), MarchWeather.None, category);
        return MarchStepCost.Classify(context, from, null, to);
    }

    /// <summary>Gives flags with one destination cell in one set.</summary>
    /// <remarks>
    /// <para>Purpose: Short flags for the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A function from the destination to flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="urban">Whether the destination is urban.</param>
    /// <param name="rubble">Whether the destination is rubble.</param>
    /// <param name="seaport">Whether the destination is a seaport.</param>
    private static Func<HexCell, TerrainFlags> Flags(bool urban = false, bool rubble = false, bool seaport = false) =>
        to => new TerrainFlags(urban ? [to] : ImmutableSortedSet<HexCell>.Empty, rubble ? [to] : ImmutableSortedSet<HexCell>.Empty, seaport ? [to] : ImmutableSortedSet<HexCell>.Empty);

    /// <summary>An off-road mountain step is a stop with the bonus and blocked without it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A terrain bonus stop, then blocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOffRoadMountainStepIsAStopWithTheBonusAndBlockedWithout()
    {
        Assert.Equal(MarchStepKind.TerrainBonusStop, ClassifyInto(TerrainKind.Mountain, UnitType.Armor, TacticalMovementCategory.Mountains, Flags()).Kind);
        Assert.Equal(MarchStepKind.Blocked, ClassifyInto(TerrainKind.Mountain, UnitType.Armor, null, Flags()).Kind);
    }

    /// <summary>Road and urban steps keep their price, and rubble stays blocked.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A normal step at one over the road multiplier, a normal urban step and a blocked rubble step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RoadAndUrbanStepsKeepTheirPriceAndRubbleStaysBlocked()
    {
        MarchStepClass road = ClassifyInto(TerrainKind.Mountain, UnitType.Armor, TacticalMovementCategory.Mountains, Flags(), road: true);

        Assert.Equal(new MarchStepClass(MarchStepKind.Normal, 1 / RoadRailLinks.RoadMultiplier), road);
        Assert.Equal(MarchStepKind.Normal, ClassifyInto(TerrainKind.Mountain, UnitType.Armor, TacticalMovementCategory.Mountains, Flags(urban: true)).Kind);
        Assert.Equal(MarchStepKind.Blocked, ClassifyInto(TerrainKind.Mountain, UnitType.Armor, TacticalMovementCategory.Mountains, Flags(rubble: true)).Kind);
    }

    /// <summary>A naval unit stops only on plain wetlands cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A stop on wetlands, a normal step of 1 onto a seaport, and blocked onto an urban cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANavalUnitStopsOnlyOnPlainWetlandsCells()
    {
        Assert.Equal(new MarchStepClass(MarchStepKind.TerrainBonusStop, 0), ClassifyInto(TerrainKind.Wetlands, UnitType.Naval, TacticalMovementCategory.Wetlands, Flags()));
        Assert.Equal(new MarchStepClass(MarchStepKind.Normal, 1), ClassifyInto(TerrainKind.Wetlands, UnitType.Naval, TacticalMovementCategory.Wetlands, Flags(seaport: true)));
        Assert.Equal(MarchStepKind.Blocked, ClassifyInto(TerrainKind.Wetlands, UnitType.Naval, TacticalMovementCategory.Wetlands, Flags(urban: true)).Kind);
    }
}
