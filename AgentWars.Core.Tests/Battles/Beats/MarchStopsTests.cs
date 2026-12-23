using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>First stops of a march, grid distances, head-on contact and the consultation's march checks.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's rules adapter, spatial adapter, head-on and consultation parity tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchStopsTests
{
    /// <summary>Gives the first cell of the ring around a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>firstRingCellDistinctFrom</c>.</para>
    /// <para>When to use: When a test needs a neighboring cell.</para>
    /// <para>Expected outcome: A neighbor that is not the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private static HexCell Neighbor(HexCell cell) => HexGrid.Disk(cell, 1).First(candidate => candidate != cell);

    /// <summary>Builds the planner's question for a march of the first sub-unit of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test ask for a first stop with a budget.</para>
    /// <para>When to use: By the first stop tests.</para>
    /// <para>Expected outcome: A query for the infantry of the battle's first sub-unit's kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    /// <param name="budget">The movement points.</param>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    private static MarchQuery Query(HexCell from, HexCell to, int budget, BattleContext context)
    {
        SubUnit unit = context.Battle.SubUnits[0];
        return new MarchQuery { From = from, To = to, MoveType = unit.Type, Budget = budget, Set = MarchSet.ForMover(context.Battle, context.Cells, unit.Owner, from), Weather = MarchWeather.Of(context.Battle, context.FactsOf(unit).Tags), Bonus = null };
    }


    /// <summary>Grid distance is zero for the same cell and positive between separated cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two spatial adapter tests and the grid steps tests of the rules adapter.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GridDistanceIsZeroForTheSameCellAndPositiveBetweenSeparatedCells()
    {
        BattleWorld world = BattleWorld.Start();
        MapResolutions resolutions = world.Map.Profile.Resolutions;
        HexCell cell = world.Core[0];
        HexCell neighbor = Neighbor(cell);

        Assert.Equal(0, MarchStops.GridDistance(resolutions, cell, cell));
        Assert.True(MarchStops.GridDistance(resolutions, cell, neighbor) > 0);
        Assert.True(MarchStops.Within(resolutions, cell, cell, 0));
        Assert.False(MarchStops.Within(resolutions, cell, neighbor, 0));
        Assert.True(MarchStops.Within(resolutions, cell, neighbor, 1));
    }

    /// <summary>Grid distance refuses a cell of another resolution.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's refusal of cells that are not of the tactical resolution.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GridDistanceRefusesACellOfAnotherResolution()
    {
        BattleWorld world = BattleWorld.Start();

        Assert.Throws<ArgumentException>(() => MarchStops.GridDistance(world.Map.Profile.Resolutions, world.Hex, world.Core[0]));
    }

    /// <summary>First stop stops short when the path is longer than the budget.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a goal two cells away with a budget of one stops short of it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FirstStopStopsShortWhenThePathIsLongerThanTheBudget()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HashSet<HexCell> near = [.. HexGrid.Disk(center, 1)];
        HexCell far = HexGrid.Disk(center, 2).First(cell => cell != center && !near.Contains(cell));
        BattleContext context = world.On(TerrainKind.Plains, 2, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center));

        MarchStop stop = MarchStops.FirstStop(context.Battle, context.Terrain, new MarchPlanCache(), Query(center, far, 1, context));

        Assert.NotEqual(far, stop.Stop);
        Assert.False(stop.ConsumedFullPath);
        Assert.Contains(stop.Stop, HexGrid.Disk(center, 2));
        Assert.Equal([stop.Stop, far], stop.Rest);
    }

    /// <summary>First stop reaches the goal within the budget and gives nothing for an empty budget.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning and its zero-budget guard.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FirstStopReachesTheGoalWithinTheBudgetAndGivesNothingForAnEmptyBudget()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell neighbor = Neighbor(center);
        BattleContext context = world.On(TerrainKind.Plains, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, center));
        var cache = new MarchPlanCache();

        MarchStop reached = MarchStops.FirstStop(context.Battle, context.Terrain, cache, Query(center, neighbor, 2, context));
        MarchStop none = MarchStops.FirstStop(context.Battle, context.Terrain, cache, Query(center, neighbor, 0, context));

        Assert.Equal(neighbor, reached.Stop);
        Assert.True(reached.ConsumedFullPath);
        Assert.Equal([center, neighbor], reached.Prefix);
        Assert.Null(reached.Rest);
        Assert.Equal(center, none.Stop);
        Assert.False(none.ConsumedFullPath);
        Assert.Null(none.Prefix);
    }

    /// <summary>A battle march through a mountain needs a road for armor.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's road mask test in the rules adapter: armor stops before a mountain, and enters it when a road joins the two cells.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleMarchThroughAMountainNeedsARoadForArmor()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell from = world.Center;
        HexCell mountain = Neighbor(from);
        BattleContext context = world.On(TerrainKind.Plains, 2, BattleWorld.Sub(world.Human, UnitType.Armor, 1, from));
        Dictionary<HexCell, TransportMasks> roads = new() { [from] = PlannerFixtures.Road(from, mountain), [mountain] = PlannerFixtures.Road(mountain, from) };
        TacticalTerrain bare = PlannerFixtures.Ground(TerrainKind.Plains, HexGrid.Disk(from, 2).Select(cell => (cell, cell == mountain ? TerrainKind.Mountain : TerrainKind.Plains)));
        TacticalTerrain linked = PlannerFixtures.Ground(TerrainKind.Plains, HexGrid.Disk(from, 2).Select(cell => (cell, cell == mountain ? TerrainKind.Mountain : TerrainKind.Plains)), roads);
        MarchQuery query = Query(from, mountain, 4, context) with { Set = MarchSet.ForMover(context.Battle, context.Cells, context.Battle.SubUnits[0].Owner, from) };

        MarchStop stuck = MarchStops.FirstStop(context.Battle, bare, new MarchPlanCache(), query with { MoveType = UnitType.Armor });
        MarchStop through = MarchStops.FirstStop(context.Battle, linked, new MarchPlanCache(), query with { MoveType = UnitType.Armor });

        Assert.Equal(from, stuck.Stop);
        Assert.Equal(mountain, through.Stop);
        Assert.True(through.ConsumedFullPath);
    }

    /// <summary>Opposed marches that trade cells meet in the rolled cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's head-on test for two sides of a battle: both units end in the cell the draw holds, and the order of the unit that held is dropped.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposedMarchesThatTradeCellsMeetInTheRolledCell()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell a = world.Center;
        HexCell b = Neighbor(a);
        BattleContext context = world.On(TerrainKind.Plains, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, a), BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, b));
        BeatMove first = new(BattleWorld.Id(UnitType.Infantry, 1), b);
        BeatMove second = new(BattleWorld.Id(UnitType.Infantry, 2), a);
        var cache = new MarchPlanCache();

        HeadOnOutcome outcome = BeatHeadOn.WithoutHolders(context, cache, new SideMarch(world.Human, [first]), new SideMarch(world.Ai, [second]), new SeededRandomSources());

        HeadOnPick<SubUnitId> contact = Assert.Single(outcome.Contacts);
        Assert.Equal(contact.Held == a ? [] : [first], outcome.First);
        Assert.Equal(contact.Held == b ? [] : [second], outcome.Second);
    }

    /// <summary>Opposed marches draw the same way twice and by the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the draw is fixed by the seed text: the same battle and beat give the same roll, and the next beat gives its own seed.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposedMarchesDrawTheSameWayTwiceAndByTheBeat()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell a = world.Center;
        HexCell b = Neighbor(a);
        BattleContext context = world.On(TerrainKind.Plains, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, a), BattleWorld.Sub(world.Ai, UnitType.Infantry, 2, b));
        BattleContext later = context with { Battle = context.Battle with { Beat = context.Battle.Beat + 1 } };
        SideMarch first = new(world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), b)]);
        SideMarch second = new(world.Ai, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 2), a)]);

        HeadOnPick<SubUnitId> once = Assert.Single(BeatHeadOn.WithoutHolders(context, new MarchPlanCache(), first, second, new SeededRandomSources()).Contacts);
        HeadOnPick<SubUnitId> again = Assert.Single(BeatHeadOn.WithoutHolders(context, new MarchPlanCache(), first, second, new SeededRandomSources()).Contacts);
        HeadOnPick<SubUnitId> next = Assert.Single(BeatHeadOn.WithoutHolders(later, new MarchPlanCache(), first, second, new SeededRandomSources()).Contacts);

        Assert.Equal(once.Roll, again.Roll);
        Assert.Equal(once.Seed, again.Seed);
        Assert.NotEqual(once.Seed, next.Seed);
    }

    /// <summary>Marches of one side are never a contact.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that two units of one side that cross are not a contact, as in the strategic check.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MarchesOfOneSideAreNeverAContact()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell a = world.Center;
        HexCell b = Neighbor(a);
        BattleContext context = world.On(TerrainKind.Plains, 1, BattleWorld.Sub(world.Human, UnitType.Infantry, 1, a), BattleWorld.Sub(world.Human, UnitType.Infantry, 2, b));
        SideMarch both = new(world.Human, [new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), b), new BeatMove(BattleWorld.Id(UnitType.Infantry, 2), a)]);

        HeadOnOutcome outcome = BeatHeadOn.WithoutHolders(context, new MarchPlanCache(), both, new SideMarch(world.Ai, []), new SeededRandomSources());

        Assert.Empty(outcome.Contacts);
        Assert.Equal(2, outcome.First.Length);
    }

    /// <summary>An opponent march outside the footprint is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's consultation parity test for the footprint gate.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOpponentMarchOutsideTheFootprintIsRefused()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell outside = HexGrid.Disk(center, 40).Last();
        BattleContext context = world.On(TerrainKind.Plains, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center));

        MovementOutcome outcome = MovementOutcomes.ForOpposing(context, new MarchPlanCache(), new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), outside));

        Assert.Equal(MovementBlock.OutsideFootprint, outcome.Block);
    }

    /// <summary>Armor blocked by a mountain neighbor is out of range with a planner reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's consultation parity test for terrain-weighted refusals.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorBlockedByAMountainNeighborIsOutOfRangeWithAPlannerReason()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HexCell mountain = Neighbor(center);
        BattleContext context = world.On(TerrainKind.Plains, 1, BattleWorld.Sub(world.Ai, UnitType.Armor, 1, center));
        context = context with { Terrain = PlannerFixtures.Ground(TerrainKind.Plains, HexGrid.Disk(center, 1).Select(cell => (cell, cell == mountain ? TerrainKind.Mountain : TerrainKind.Plains))) };

        MovementOutcome outcome = MovementOutcomes.ForOpposing(context, new MarchPlanCache(), new BeatMove(BattleWorld.Id(UnitType.Armor, 1), mountain));

        Assert.Equal(MovementBlock.OutOfRange, outcome.Block);
        Assert.False(string.IsNullOrEmpty(outcome.PlannerReason));
    }

    /// <summary>Infantry on urban with a budget of one clamps a distant march to its first leg.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's consultation parity test: a far goal gives a stop that is neither the start nor the goal.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryOnUrbanWithABudgetOfOneClampsADistantMarchToItsFirstLeg()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell center = world.Center;
        HashSet<HexCell> near = [.. HexGrid.Disk(center, 1)];
        HexCell far = HexGrid.Disk(center, 2).First(cell => cell != center && !near.Contains(cell));
        BattleContext context = world.On(TerrainKind.Plains, 2, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, center));
        context = context with { Terrain = PlannerFixtures.Ground(TerrainKind.Plains, HexGrid.Disk(center, 2).Select(cell => (cell, TerrainKind.Plains)), null, new TerrainFlags(ImmutableSortedSet.Create(center), ImmutableSortedSet<HexCell>.Empty, ImmutableSortedSet<HexCell>.Empty)) };

        MovementOutcome outcome = MovementOutcomes.ForOpposing(context, new MarchPlanCache(), new BeatMove(BattleWorld.Id(UnitType.Infantry, 1), far));

        Assert.True(outcome.Ok);
        Assert.NotEqual(center, outcome.Applied);
        Assert.NotEqual(far, outcome.Applied);
        Assert.Contains(outcome.Applied, HexGrid.Disk(center, 2));
    }
}
