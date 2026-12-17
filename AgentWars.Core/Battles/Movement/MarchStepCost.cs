using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The kind of a march step.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMarchStepClass</c> kinds.</para>
/// <para>When to use: Read from a <see cref="MarchStepClass"/>.</para>
/// <para>Expected outcome: One kind for each step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MarchStepKind
{
    /// <summary>A step with a positive finite price.</summary>
    /// <remarks>
    /// <para>Purpose: The ordinary case.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: The price is in the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Normal,

    /// <summary>A step into ground the unit cannot enter, taken once with the terrain bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Armor born on mountains may enter one mountain cell and stop.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: The mover stops on the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TerrainBonusStop,

    /// <summary>A step that is not allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Blocked ground, rubble or an enemy fortification.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: The search skips it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Blocked,
}

/// <summary>The class and price of one march step.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMarchStepClass</c>.</para>
/// <para>When to use: By the march searches.</para>
/// <para>Expected outcome: The price is meaningful only for a normal step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind.</param>
/// <param name="Cost">The price in movement points, or 0 when the step is not normal.</param>
public readonly record struct MarchStepClass(MarchStepKind Kind, double Cost);

/// <summary>What the march step rules need to know about one march.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMarchStepContext</c>.</para>
/// <para>When to use: Build one for each march check or search.</para>
/// <para>Expected outcome: A value that is not changed during a search.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Terrain">The battle's terrain.</param>
/// <param name="MoveType">The type the unit marches as.</param>
/// <param name="Set">The cells the mover may march over.</param>
/// <param name="Ends">The march's start and goal.</param>
/// <param name="Weather">The weather that applies to the mover.</param>
/// <param name="TerrainBonusCategory">The category of the mover's terrain bonus stop, or null.</param>
/// <param name="Adjacency">The neighbors of each cell of the footprint, or null to use the march set's own neighbors.</param>
public sealed record MarchStepContext(
    TacticalTerrain Terrain,
    UnitType MoveType,
    MarchSet Set,
    MarchEnds Ends,
    MarchWeather Weather,
    TacticalMovementCategory? TerrainBonusCategory)
{
    /// <summary>Gets the neighbors of each footprint cell, when the caller built them once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>footprintNeighbors</c> argument. The legal-destination search passes the whole footprint's adjacency and not the march set's, so a cell another side fortified still counts as a neighbor.</para>
    /// <para>When to use: Set it with an initializer when a search shares one adjacency map.</para>
    /// <para>Expected outcome: Null means the neighbors inside the march set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<HexCell, ImmutableArray<HexCell>>? Adjacency { get; init; }

    /// <summary>Lists the neighbors of a cell for the march searches.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's footprint neighbor lookup.</para>
    /// <para>When to use: By the searches.</para>
    /// <para>Expected outcome: The adjacency of the cell when the context has one (empty for an unknown cell), else the ring of the cell limited to the march set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public ImmutableArray<HexCell> NeighborsOf(HexCell cell) =>
        Adjacency is { } adjacency
            ? adjacency.TryGetValue(cell, out ImmutableArray<HexCell> near) ? near : []
            : [.. RoadRailLinks.Neighbors(cell).Where(Set.Contains)];
}

/// <summary>The price and class of a battle march step.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalMarchStepCost.ts</c>: a naval step costs 1 on navigable cells, a land step by <see cref="LandMarchCosts"/>, and a blocked step may still be a terrain bonus stop.</para>
/// <para>When to use: By the march planner and the reachability search.</para>
/// <para>Expected outcome: Pure functions of the context.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MarchStepCost
{
    /// <summary>Gives the price of a naval step.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalNavalEnterNeighborCost</c>. Urban and rubble cells block, a cell must be navigable, and a step between two seaports needs water or coast on one side.</para>
    /// <para>When to use: In naval searches.</para>
    /// <para>Expected outcome: 1 or infinity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell the step leaves, or null at the start.</param>
    /// <param name="to">The cell the step enters.</param>
    /// <param name="terrain">The battle's terrain.</param>
    public static double NavalEnterCost(HexCell? from, HexCell to, TacticalTerrain terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        if (terrain.Flags.Urban.Contains(to) || terrain.Flags.Rubble.Contains(to) || !EnterCosts.NavalNavigable(terrain, to))
        {
            return double.PositiveInfinity;
        }

        if (terrain.Flags.Seaports.Contains(to) && from is { } origin && terrain.Flags.Seaports.Contains(origin)
            && !EnterCosts.WaterOrCoastal(terrain.KindAt(origin)) && !EnterCosts.WaterOrCoastal(terrain.KindAt(to)))
        {
            return double.PositiveInfinity;
        }

        return 1;
    }

    /// <summary>Tells whether a cell may be entered once with the terrain bonus.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>cellAllowsTerrainBonusStop</c>: not urban, not rubble, not a seaport for a naval unit, and of the bonus category.</para>
    /// <para>When to use: When a step is blocked.</para>
    /// <para>Expected outcome: False when the context has no bonus category.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="to">The cell the step enters.</param>
    public static bool AllowsTerrainBonusStop(MarchStepContext context, HexCell to)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.TerrainBonusCategory is not { } category)
        {
            return false;
        }

        TacticalTerrain terrain = context.Terrain;
        if (terrain.Flags.Urban.Contains(to) || terrain.Flags.Rubble.Contains(to) || (context.MoveType == UnitType.Naval && terrain.Flags.Seaports.Contains(to)))
        {
            return false;
        }

        return terrain.CategoryAt(to) == category;
    }

    /// <summary>Classifies one step of a march.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>classifyTacticalMarchStep</c>.</para>
    /// <para>When to use: In the searches, once for each step.</para>
    /// <para>Expected outcome: Normal with its price when positive and finite, else a terrain bonus stop or blocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="from">The cell the step leaves.</param>
    /// <param name="previous">The cell before it, or null.</param>
    /// <param name="to">The cell the step enters.</param>
    public static MarchStepClass Classify(MarchStepContext context, HexCell from, HexCell? previous, HexCell to)
    {
        ArgumentNullException.ThrowIfNull(context);
        double cost = WithoutBonus(context, from, previous, to);
        if (double.IsFinite(cost) && cost > 0)
        {
            return new MarchStepClass(MarchStepKind.Normal, cost);
        }

        return new MarchStepClass(AllowsTerrainBonusStop(context, to) ? MarchStepKind.TerrainBonusStop : MarchStepKind.Blocked, 0);
    }

    /// <summary>Finds the terrain bonus stops next to the cells a march reached.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>collectTerrainBonusStopsFromReached</c>: every neighbor of a reached cell with budget left that is a bonus stop, in the order found.</para>
    /// <para>When to use: At the end of the reachability search.</para>
    /// <para>Expected outcome: Distinct cells, never the start or an excluded cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="reached">The cells reached, each with the points spent and the cell before it.</param>
    /// <param name="exclude">The cells already listed.</param>
    /// <param name="budget">The movement points of the beat.</param>
    public static List<HexCell> BonusStopsFromReached(MarchStepContext context, IEnumerable<(HexCell Cell, double Spent, HexCell? Previous)> reached, IReadOnlySet<HexCell> exclude, int budget)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(reached);
        ArgumentNullException.ThrowIfNull(exclude);
        GameLog.Trace("Collecting terrain bonus stops with a budget of {0}", budget);
        List<HexCell> stops = [];
        if (context.TerrainBonusCategory is null)
        {
            return stops;
        }

        HashSet<HexCell> added = [];
        foreach ((HexCell cell, double spent, HexCell? previous) in reached)
        {
            if (spent >= budget)
            {
                continue;
            }

            foreach (HexCell near in context.NeighborsOf(cell))
            {
                if (near == context.Ends.Start || exclude.Contains(near) || added.Contains(near))
                {
                    continue;
                }

                if (Classify(context, cell, previous, near).Kind == MarchStepKind.TerrainBonusStop)
                {
                    added.Add(near);
                    stops.Add(near);
                }
            }
        }

        return stops;
    }

    /// <summary>Gives the price of a step before the terrain bonus is considered.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMarchStepCostWithoutBonus</c>.</para>
    /// <para>When to use: By <see cref="Classify"/> only.</para>
    /// <para>Expected outcome: A price, or infinity for air, missiles and refused crossings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The march.</param>
    /// <param name="from">The cell the step leaves.</param>
    /// <param name="previous">The cell before it, or null.</param>
    /// <param name="to">The cell the step enters.</param>
    private static double WithoutBonus(MarchStepContext context, HexCell from, HexCell? previous, HexCell to)
    {
        if (context.MoveType == UnitType.Naval)
        {
            return NavalEnterCost(from, to, context.Terrain);
        }

        if (!EnterCosts.IsLand(context.MoveType) || !LandMarchCosts.Relaxes(context.MoveType, context.Terrain, new LandState(from, previous), to, context.Ends))
        {
            return double.PositiveInfinity;
        }

        return LandMarchCosts.Cost(context.MoveType, from, to, context.Terrain, context.Weather);
    }
}
