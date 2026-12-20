using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Battles.Movement.BattleHexFixtures;
using static AgentWars.Core.Tests.Battles.Movement.PlannerFixtures;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>The cells a sub-unit may move to in one beat, compared with the planner.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LegalDestinationsTests
{
    /// <summary>A mover on a battle of plains.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>plainsArmorBattle</c>, with the mover's type free.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A battle with one sub-unit, its footprint, its terrain and the mover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The mover's type.</param>
    private static Scene Plains(UnitType type)
    {
        HexCell strategic = HexGrid.CellAt(new LatLng(12, 34), 1);
        HexCell from = HexGrid.CellAt(new LatLng(12.01, 34.01), 4);
        Assert.Equal(strategic, HexGrid.Parent(from, 1));
        ImmutableArray<HexCell> footprint = HexGrid.Children(strategic, 4);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, footprint.Select(cell => (cell, TerrainKind.Plains)));
        var mover = new SubUnit(new SubUnitId(UnitId.TryParse("a1-a1") ?? throw new InvalidDataException("Bad unit"), 1), Owner.Of(new SeatId(2)), type, from);
        return new Scene(BattleFixtures.Bare(mover), terrain, footprint, mover, new MoverFacts([], null));
    }

    /// <summary>A battle, its terrain, its footprint, the mover and the mover's facts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the helpers within the argument limit.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Battle">The battle.</param>
    /// <param name="Terrain">The terrain.</param>
    /// <param name="Footprint">The cells of the battle area.</param>
    /// <param name="Mover">The sub-unit that marches.</param>
    /// <param name="Facts">The mover's weather tags and birth ground.</param>
    private sealed record Scene(Battle Battle, TacticalTerrain Terrain, ImmutableArray<HexCell> Footprint, SubUnit Mover, MoverFacts Facts);

    /// <summary>Lists the legal destinations of the scene's mover.</summary>
    /// <remarks>
    /// <para>Purpose: The collector under test.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The cells in the collector's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    private static List<HexCell> Collect(Scene scene) => LegalDestinations.For(scene.Battle, scene.Terrain, scene.Footprint, scene.Mover, scene.Facts);

    /// <summary>Lists the destinations by trying every cell of the disk with the planner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's brute-force variant for tests: every cell within the budget that the march set holds and the planner reaches this beat.</para>
    /// <para>When to use: To check the collector against the planner.</para>
    /// <para>Expected outcome: The cells in disk order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    private static List<HexCell> BruteForce(Scene scene)
    {
        SubUnit mover = scene.Mover;
        int budget = MarchBudgets.Effective(scene.Battle, scene.Terrain, mover, scene.Battle.SubUnits, mover.Type, scene.Facts.Tags);
        MarchStepContext context = LegalDestinations.ContextFor(scene.Battle, scene.Terrain, scene.Footprint, mover, scene.Facts);
        return [.. HexGrid.Disk(mover.Cell, budget)
            .Where(cell => cell != mover.Cell && context.Set.Contains(cell))
            .Where(cell => MarchPlanner.Plan(context with { Ends = new MarchEnds(mover.Cell, cell) }, budget).ReachableThisTurn)];
    }

    /// <summary>Builds the scene of a straight line of cells with given kinds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>lineBattle</c>.</para>
    /// <para>When to use: By the terrain bonus tests.</para>
    /// <para>Expected outcome: A scene whose mover stands on the first cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each cell of the line.</param>
    /// <param name="type">The mover's type.</param>
    /// <param name="birth">The kind of ground the mover was born on.</param>
    /// <param name="bonus">Whether terrain bonuses are on.</param>
    private static (Scene Scene, ImmutableArray<HexCell> Line) OnLine(TerrainKind[] kinds, UnitType type, TerrainKind birth, bool bonus)
    {
        ImmutableArray<HexCell> line = Line(kinds.Length);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, line.Select((cell, index) => (cell, kinds[index])));
        var mover = new SubUnit(new SubUnitId(UnitId.TryParse("a1-a1") ?? throw new InvalidDataException("Bad unit"), 1), Owner.Of(new SeatId(2)), type, line[0]);
        Battle battle = BattleFixtures.Bare(mover) with { TerrainBonus = bonus };
        return (new Scene(battle, terrain, line, mover, new MoverFacts([], birth)), line);
    }

    /// <summary>Single-source legal moves match brute-force disk membership on plains.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SingleSourceLegalMovesMatchBruteForceDiskMembershipOnPlains()
    {
        Scene scene = Plains(UnitType.Armor);
        List<HexCell> optimized = Collect(scene);

        Assert.Equal([.. BruteForce(scene).Order()], [.. optimized.Order()]);
        Assert.NotEmpty(optimized);
    }

    /// <summary>Every single-source cell is reachable this beat under the planner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryCollectedCellIsReachableThisTurnUnderThePlanner()
    {
        Scene scene = Plains(UnitType.Armor);
        int budget = MarchBudgets.Effective(scene.Battle, scene.Terrain, scene.Mover, scene.Battle.SubUnits, scene.Mover.Type, []);
        MarchStepContext context = LegalDestinations.ContextFor(scene.Battle, scene.Terrain, scene.Footprint, scene.Mover, scene.Facts);

        foreach (HexCell to in Collect(scene))
        {
            Assert.True(MarchPlanner.Plan(context with { Ends = new MarchEnds(scene.Mover.Cell, to) }, budget).ReachableThisTurn, $"expected reachable this beat for {to}");
        }
    }

    /// <summary>Snow on plains holds untagged infantry to one cell, matching the planner, while snow-tagged infantry reach two.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SnowOnPlainsHoldsUntaggedInfantryToOneCellWhileSnowTaggedReachTwo()
    {
        Scene plains = Plains(UnitType.Infantry);
        Battle snowy = plains.Battle with { Weather = WeatherState.Snow, WeatherLevel = BonusLevel.Low };
        Scene untagged = plains with { Battle = snowy };
        Scene tagged = untagged with { Facts = new MoverFacts([WeatherState.Snow], null) };
        int Farthest(Scene scene) => Collect(scene).Max(cell => HexRange.Distance(scene.Mover.Cell, cell) ?? 0);

        Assert.Equal(1, Farthest(untagged));
        Assert.Equal([.. BruteForce(untagged).Order()], [.. Collect(untagged).Order()]);
        Assert.Equal(2, Farthest(tagged));
    }

    /// <summary>An adjacent plains neighbor remains collectable.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAdjacentPlainsNeighborRemainsCollectable()
    {
        HexCell from = HexGrid.CellAt(new LatLng(40, 50), 4);
        HexCell neighbor = FirstNeighbor(from);
        TacticalTerrain terrain = Ground(TerrainKind.Plains, [(from, TerrainKind.Plains), (neighbor, TerrainKind.Plains)]);
        var mover = new SubUnit(new SubUnitId(UnitId.TryParse("a1-a1") ?? throw new InvalidDataException("Bad unit"), 1), Owner.Of(new SeatId(2)), UnitType.Armor, from);
        var scene = new Scene(BattleFixtures.Bare(mover), terrain, [from, neighbor], mover, new MoverFacts([], null));

        Assert.Contains(neighbor, Collect(scene));
    }

    /// <summary>Mountain-born armor lists the mountain stop but nothing beyond it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMountainBornArmorListsTheMountainStopButNothingBeyondIt()
    {
        TerrainKind[] kinds = [TerrainKind.Plains, TerrainKind.Mountain, TerrainKind.Plains];
        (Scene scene, ImmutableArray<HexCell> line) = OnLine(kinds, UnitType.Armor, TerrainKind.Mountain, true);

        Assert.Equal([line[1]], Collect(scene));
        Assert.Equal([line[1]], BruteForce(scene));

        (Scene off, _) = OnLine(kinds, UnitType.Armor, TerrainKind.Mountain, false);

        Assert.Empty(Collect(off));
    }

    /// <summary>A wetlands-born naval lists one wetlands cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWetlandsBornNavalListsOneWetlandsCell()
    {
        (Scene scene, ImmutableArray<HexCell> line) = OnLine([TerrainKind.Water, TerrainKind.Wetlands, TerrainKind.Wetlands], UnitType.Naval, TerrainKind.Wetlands, true);

        Assert.Equal([line[1]], Collect(scene));
    }

    /// <summary>Lets infantry that was unloaded onto a water cell march to the land beside it.</summary>
    /// <remarks>
    /// <para>Purpose: A ship that unloads in a battle puts the unit in the ship's own cell, which can be water. The march set always keeps a unit's own cell, so the unit can leave it for land, and with no land beside it the unit has no legal move.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The land cell is a destination in the first scene, and the second has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryOnAWaterCellMarchesToTheLandBesideItAndHasNoMoveWithoutLand()
    {
        (Scene beside, ImmutableArray<HexCell> line) = OnLine([TerrainKind.Water, TerrainKind.Plains, TerrainKind.Plains], UnitType.Infantry, TerrainKind.Plains, false);
        (Scene alone, _) = OnLine([TerrainKind.Water, TerrainKind.Water, TerrainKind.Water], UnitType.Infantry, TerrainKind.Plains, false);

        Assert.Contains(line[1], Collect(beside));
        Assert.Empty(Collect(alone));
    }
}
