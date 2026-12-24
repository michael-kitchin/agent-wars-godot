using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Battles.Movement.BattleHexFixtures;
using static AgentWars.Core.Tests.Battles.Movement.PlannerFixtures;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>The memory of march plans: what it keeps, and when it starts over.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchPlanCacheTests
{
    /// <summary>Builds the question of an infantry march over the given cells.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the calls of the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A query without weather or terrain bonus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    /// <param name="cells">The cells the mover may use.</param>
    /// <param name="budget">The movement points of the beat.</param>
    private static MarchQuery Infantry(HexCell from, HexCell to, IEnumerable<HexCell> cells, double budget) =>
        new() { From = from, To = to, MoveType = UnitType.Infantry, Budget = budget, Set = new MarchSet(cells), Weather = MarchWeather.None, Bonus = null };

    /// <summary>Builds a terrain of plains with the given cell kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the calls of the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A terrain with plains as the enclosing kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each cell that has one.</param>
    private static TacticalTerrain Plains(params (HexCell, TerrainKind)[] kinds) => Ground(TerrainKind.Plains, kinds);

    /// <summary>A terrain edit invalidates the kept plans when the number of cells with a kind is unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATerrainEditInvalidatesTheCacheWhenTheKeyCountIsUnchanged()
    {
        var cache = new MarchPlanCache();
        HexCell center = Cell(33, 44);
        HexCell neighbor = FirstNeighbor(center);
        Battle battle = BattleFixtures.Bare();
        MarchQuery query = Infantry(center, neighbor, [center, neighbor], 2);

        MarchPlan first = cache.Plan(battle, Plains((neighbor, TerrainKind.Mountain)), query);
        MarchPlan second = cache.Plan(battle, Plains((neighbor, TerrainKind.Plains)), query);

        Assert.True(first.Reachable);
        Assert.Equal(2, first.TotalCost);
        Assert.True(second.Reachable);
        Assert.Equal(1, second.TotalCost);
    }

    /// <summary>A beat advance starts the cache over so the planner sees the updated terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnAdvanceStartsTheCacheOverSoThePlannerSeesTheNewTerrain()
    {
        var cache = new MarchPlanCache();
        HexCell center = Cell(35, 46);
        HexCell neighbor = FirstNeighbor(center);
        Battle battle = BattleFixtures.Bare();
        MarchQuery query = Infantry(center, neighbor, [center, neighbor], 2);

        MarchPlan first = cache.Plan(battle, Plains((neighbor, TerrainKind.Mountain)), query);
        MarchPlan second = cache.Plan(battle with { Beat = 2 }, Plains((neighbor, TerrainKind.Plains)), query);

        Assert.Equal(2, first.TotalCost);
        Assert.Equal(1, second.TotalCost);
    }

    /// <summary>A plan comes back the same when it is asked again on unchanged terrain, which is all that a sub-unit moving can change.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlanSurvivesAsAskedAgainOnUnchangedTerrain()
    {
        var cache = new MarchPlanCache();
        HexCell center = Cell(36, 47);
        ImmutableArray<HexCell> ring = RoadRailLinks.Neighbors(center);
        HexCell goal = ring[1];
        HashSet<HexCell> cells = [center, .. ring];
        TacticalTerrain terrain = Plains((goal, TerrainKind.Plains));
        Battle battle = BattleFixtures.Bare();
        MarchQuery query = Infantry(center, goal, cells, 3);

        MarchPlan first = cache.Plan(battle, terrain, query);
        MarchPlan second = cache.Plan(battle, terrain, query);
        MarchPlan third = cache.Plan(battle, terrain, query);

        Assert.Same(first, second);
        Assert.Same(first, third);
        Assert.Equal(1, cache.Count);
    }

    /// <summary>A naval plan is the same whether it is made fresh or from the cache.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANavalPlanDoesNotDependOnTheCacheState()
    {
        var cache = new MarchPlanCache();
        HexCell water = Cell(37, 48);
        HexCell coastal = FirstNeighbor(water);
        TacticalTerrain terrain = Ground(TerrainKind.Water, [(water, TerrainKind.Water), (coastal, TerrainKind.Coastal)], flags: Flags(seaports: [coastal]));
        var query = new MarchQuery { From = water, To = coastal, MoveType = UnitType.Naval, Budget = 2, Set = new MarchSet([water, coastal]), Weather = MarchWeather.None, Bonus = null };

        MarchPlan cached = cache.Plan(BattleFixtures.Bare(), terrain, query);
        MarchPlan fresh = MarchPlanner.Plan(Context(terrain, UnitType.Naval, [water, coastal], new MarchEnds(water, coastal)), 2);

        Assert.Equal(fresh with { Path = null }, cached with { Path = null });
        Assert.Equal(fresh.Path ?? [], cached.Path ?? []);
    }

    /// <summary>An avoid-enemies subset plan does not leave the human's origin cell with an empty adjacency.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAvoidEnemiesSubsetPlanDoesNotLeaveOtherCellsWithEmptyAdjacency()
    {
        var cache = new MarchPlanCache();
        HexCell center = Cell(40, 50);
        ImmutableArray<HexCell> ring = RoadRailLinks.Neighbors(center);
        HexCell humanCell = ring[0];
        HexCell aiFrom = ring[1];
        HexCell aiTo = ring[2];
        HexCell humanNeighbor = ring.FirstOrDefault(cell => cell != humanCell && RoadRailLinks.Neighbors(humanCell).Contains(cell));
        HexCell[] footprint = [center, .. ring];
        TacticalTerrain terrain = Ground(TerrainKind.Plains, footprint.Select(cell => (cell, TerrainKind.Plains)));
        Battle battle = BattleFixtures.Bare() with { Beat = 3 };
        HexCell[] avoid = [.. footprint.Where(cell => cell != humanCell), aiFrom, aiTo];

        MarchPlan aiPlan = cache.Plan(battle, terrain, Infantry(aiFrom, aiTo, avoid, 3));
        MarchPlan humanPlan = cache.Plan(battle, terrain, Infantry(humanCell, humanNeighbor, footprint, 3));

        Assert.True(aiPlan.Reachable);
        Assert.True(humanPlan.Reachable);
        Assert.True((humanPlan.Path?.Length ?? 0) >= 2);
    }

    /// <summary>Cached plans for the same order differ by birth terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CachedPlansForTheSameOrderDifferByBirthTerrain()
    {
        var cache = new MarchPlanCache();
        HexCell center = Cell(91, 17);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Plains((center, TerrainKind.Plains), (neighbor, TerrainKind.Mountain));
        Battle battle = BattleFixtures.Bare() with { TerrainBonus = true };
        var armor = new SubUnit(new SubUnitId(UnitId.TryParse("h1-a1") ?? throw new InvalidDataException("Bad unit"), 1), battle.Parties.Lead, UnitType.Armor, center);
        MarchPlan PlanFor(TerrainKind birth) => cache.Plan(battle, terrain, new MarchQuery { From = center, To = neighbor, MoveType = UnitType.Armor, Budget = 4, Set = new MarchSet([center, neighbor]), Weather = MarchWeather.None, Bonus = MarchBudgets.TerrainBonusCategory(battle, armor, UnitType.Armor, birth) });

        MarchPlan withBonus = PlanFor(TerrainKind.Mountain);

        Assert.True(withBonus.ReachableThisTurn);
        Assert.True(withBonus.UsesTerrainBonus);
        Assert.False(PlanFor(TerrainKind.Plains).Reachable);
    }

    /// <summary>The cache keeps at most 64 plans and drops the least recently used one first.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCacheKeepsAtMostItsLimitOfPlans()
    {
        var cache = new MarchPlanCache();
        HexCell center = Cell(33, 44);
        HexCell neighbor = FirstNeighbor(center);
        TacticalTerrain terrain = Plains((neighbor, TerrainKind.Plains));
        Battle battle = BattleFixtures.Bare();
        MarchQuery Budgeted(int budget) => Infantry(center, neighbor, [center, neighbor], budget);

        MarchPlan first = cache.Plan(battle, terrain, Budgeted(1));
        for (int budget = 2; budget <= MarchPlanCache.MaxEntries; budget++)
        {
            cache.Plan(battle, terrain, Budgeted(budget));
        }

        Assert.Equal(MarchPlanCache.MaxEntries, cache.Count);

        cache.Plan(battle, terrain, Budgeted(1));
        cache.Plan(battle, terrain, Budgeted(MarchPlanCache.MaxEntries + 1));

        Assert.Equal(MarchPlanCache.MaxEntries, cache.Count);
        Assert.Same(first, cache.Plan(battle, terrain, Budgeted(1)));
    }
}
