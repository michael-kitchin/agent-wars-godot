using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Builders of small terrains and march contexts for the planner tests.</summary>
/// <remarks>
/// <para>Purpose: Takes the place of the reference's terrain resolver built from a snapshot, so each test says only which cells have which kind, flag or line.</para>
/// <para>When to use: In the march planner, step legality and destination tests.</para>
/// <para>Expected outcome: Plain values with no hidden state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlannerFixtures
{
    /// <summary>Which lines a pair of cells carries.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>'road' | 'rail' | 'both'</c>.</para>
    /// <para>When to use: With <see cref="Paired"/>.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public enum LineMode
    {
        /// <summary>Road only.</summary>
        /// <remarks>
        /// <para>Purpose: A road on the shared edge.</para>
        /// <para>When to use: With <see cref="Paired"/>.</para>
        /// <para>Expected outcome: The rail list stays empty.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        Road,

        /// <summary>Railway only.</summary>
        /// <remarks>
        /// <para>Purpose: A railway on the shared edge.</para>
        /// <para>When to use: With <see cref="Paired"/>.</para>
        /// <para>Expected outcome: The road list stays empty.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        Rail,

        /// <summary>Road and railway.</summary>
        /// <remarks>
        /// <para>Purpose: Both lines on the shared edge.</para>
        /// <para>When to use: With <see cref="Paired"/>.</para>
        /// <para>Expected outcome: Both lists are marked.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        Both,
    }

    /// <summary>Gives a flag for each side of a cell, true toward the named cells.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the reference's <c>Array.from(..., (_, j) =&gt; j === i)</c> over the ordered ring.</para>
    /// <para>When to use: To mark the sides of a cell that carry a line.</para>
    /// <para>Expected outcome: One flag for each neighbor, in ring order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="toward">The neighbors whose sides are marked.</param>
    public static ImmutableArray<bool> Toward(HexCell cell, params HexCell[] toward) =>
        [.. RoadRailLinks.Neighbors(cell).Select(near => toward.Contains(near))];

    /// <summary>Gives a cell a road toward the named neighbors.</summary>
    /// <remarks>
    /// <para>Purpose: A mask with a road and no railway.</para>
    /// <para>When to use: To put a cell's road on a terrain.</para>
    /// <para>Expected outcome: The road flags toward the neighbors and a railway of no flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="toward">The neighbors whose sides carry the road.</param>
    public static TransportMasks Road(HexCell cell, params HexCell[] toward) => new(Toward(cell, toward), Toward(cell));

    /// <summary>Marks the shared edge of two neighbors on both of them.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>pairedTransportSidesForAdjacentHexes</c>.</para>
    /// <para>When to use: For a road or railway that joins two cells.</para>
    /// <para>Expected outcome: A mask for each cell.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the cells are not neighbors.</para>
    /// </remarks>
    /// <param name="from">The first cell.</param>
    /// <param name="to">The second cell.</param>
    /// <param name="mode">Which lines the edge carries.</param>
    public static Dictionary<HexCell, TransportMasks> Paired(HexCell from, HexCell to, LineMode mode)
    {
        if (!RoadRailLinks.Neighbors(from).Contains(to))
        {
            throw new InvalidOperationException("The cells are not neighbors.");
        }

        ImmutableArray<bool> Road(HexCell cell, HexCell other) => mode == LineMode.Rail ? Toward(cell) : Toward(cell, other);
        ImmutableArray<bool> Rail(HexCell cell, HexCell other) => mode == LineMode.Road ? Toward(cell) : Toward(cell, other);
        return new Dictionary<HexCell, TransportMasks>
        {
            [from] = new TransportMasks(Road(from, to), Rail(from, to)),
            [to] = new TransportMasks(Road(to, from), Rail(to, from)),
        };
    }

    /// <summary>Builds a terrain from cell kinds and flags.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for <c>buildTacticalTerrainKindResolverFromSnapshot</c>.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A terrain whose cells without a kind fall back to the enclosing kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The enclosing strategic kind.</param>
    /// <param name="kinds">The kind of each cell that has one.</param>
    /// <param name="lines">The lines of each cell that has any, or null.</param>
    /// <param name="flags">The urban, rubble and seaport cells, or null for none.</param>
    public static TacticalTerrain Ground(TerrainKind parent, IEnumerable<(HexCell Cell, TerrainKind Kind)> kinds, Dictionary<HexCell, TransportMasks>? lines = null, TerrainFlags? flags = null) =>
        new(kinds.ToDictionary(pair => pair.Cell, pair => pair.Kind), parent, flags ?? TerrainFlags.None, lines ?? []);

    /// <summary>Builds terrain flags from cell lists.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: With <see cref="Ground"/>.</para>
    /// <para>Expected outcome: Each list becomes a set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="urban">The urban cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    /// <param name="seaports">The seaport cells.</param>
    public static TerrainFlags Flags(IEnumerable<HexCell>? urban = null, IEnumerable<HexCell>? rubble = null, IEnumerable<HexCell>? seaports = null) =>
        new(new HashSet<HexCell>(urban ?? []), new HashSet<HexCell>(rubble ?? []), new HashSet<HexCell>(seaports ?? []));

    /// <summary>Builds the march context of a test.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the planner the cells, the ends and no weather, with the adjacency of the same cells.</para>
    /// <para>When to use: Before <see cref="MarchPlanner.Plan"/>.</para>
    /// <para>Expected outcome: A context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="type">The type the mover marches as.</param>
    /// <param name="set">The cells the mover may use.</param>
    /// <param name="ends">The start and the goal.</param>
    public static MarchStepContext Context(TacticalTerrain terrain, UnitType type, IEnumerable<HexCell> set, MarchEnds ends)
    {
        var cells = new MarchSet(set);
        return new MarchStepContext(terrain, type, cells, ends, MarchWeather.None, null) { Adjacency = RoadRailLinks.Adjacency(cells.Cells) };
    }

    /// <summary>Plans a march between two cells over a set of cells.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the common call of the tests.</para>
    /// <para>When to use: When a test needs only the plan.</para>
    /// <para>Expected outcome: The planner's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="type">The type the mover marches as.</param>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    /// <param name="budget">The movement points of the beat.</param>
    public static MarchPlan Plan(TacticalTerrain terrain, UnitType type, HexCell from, HexCell to, double budget) =>
        MarchPlanner.Plan(Context(terrain, type, SetOf(from, to), new MarchEnds(from, to)), budget);

    /// <summary>Plans a march over a given set of cells.</summary>
    /// <remarks>
    /// <para>Purpose: For the tests that need a middle cell in the set.</para>
    /// <para>When to use: When the set holds more than the two ends.</para>
    /// <para>Expected outcome: The planner's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="type">The type the mover marches as.</param>
    /// <param name="set">The cells the mover may use.</param>
    /// <param name="ends">The start and the goal.</param>
    /// <param name="budget">The movement points of the beat.</param>
    public static MarchPlan PlanOver(TacticalTerrain terrain, UnitType type, IEnumerable<HexCell> set, MarchEnds ends, double budget) =>
        MarchPlanner.Plan(Context(terrain, type, set, ends), budget);

    /// <summary>Lists the distinct cells given.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test name the ends once and have them as the set.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The cells without repeats, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells.</param>
    public static List<HexCell> SetOf(params HexCell[] cells) => [.. cells.Distinct()];

    /// <summary>Gives the neighbor of a cell that is neither of the given cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>ringM.find((h) =&gt; h !== p)</c>.</para>
    /// <para>When to use: To find a third cell beside a pair.</para>
    /// <para>Expected outcome: The first such neighbor in ring order.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="cell">The cell whose ring is searched.</param>
    /// <param name="not">The cells to skip.</param>
    public static HexCell OtherNeighbor(HexCell cell, params HexCell[] not) =>
        RoadRailLinks.Neighbors(cell).First(near => !not.Contains(near));

    /// <summary>Gives the neighbor of a cell that is not next to another cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>ringM.find((h) =&gt; h !== p &amp;&amp; !ringPNeighbors.has(h))</c>.</para>
    /// <para>When to use: To find the far side of a middle cell.</para>
    /// <para>Expected outcome: The first neighbor of the middle that is neither the near cell nor a neighbor of it.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="middle">The cell whose ring is searched.</param>
    /// <param name="near">The cell the answer must not touch.</param>
    public static HexCell FarSide(HexCell middle, HexCell near)
    {
        ImmutableArray<HexCell> ring = RoadRailLinks.Neighbors(near);
        return RoadRailLinks.Neighbors(middle).First(cell => cell != near && !ring.Contains(cell));
    }
}
