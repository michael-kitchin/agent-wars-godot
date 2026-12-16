using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The checks that tell whether a road or a railway joins two battle cells.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalTransportLink.ts</c>. A road or railway on a cell's side lets a march pass at two or three times the speed.</para>
/// <para>When to use: By the march cost, the march planner, the order checks and the placement of a battle.</para>
/// <para>Expected outcome: Pure functions of the masks, the rubble and the cell order of <c>gridDisk</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RoadRailLinks
{
    /// <summary>The multiplier of a step on a road.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>TACTICAL_TRANSPORT_ROAD_BUDGET_MULTIPLIER</c>.</para>
    /// <para>When to use: When the price of a step onto a road cell is set.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RoadMultiplier = 2.0;

    /// <summary>The multiplier of a step on a railway.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>TACTICAL_TRANSPORT_RAIL_BUDGET_MULTIPLIER</c>.</para>
    /// <para>When to use: When the price of a step onto a railway cell is set.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RailMultiplier = 3.0;

    /// <summary>The ordered neighbors of every cell asked so far.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the repeated disk search of a march. It holds no match data, so any match may share it.</para>
    /// <para>When to use: By <see cref="Neighbors"/> only.</para>
    /// <para>Expected outcome: Each value is the cell's ring in h3-js order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ConcurrentDictionary<HexCell, ImmutableArray<HexCell>> Rings = new();

    /// <summary>Lists the neighbors of a cell in the order that the side masks use.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalGridDiskNeighborsOrdered</c>: the cells of <c>gridDisk(cell, 1)</c> without the cell, never sorted.</para>
    /// <para>When to use: Wherever a side mask index is turned into a cell or back.</para>
    /// <para>Expected outcome: Six cells, or five for a pentagon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public static ImmutableArray<HexCell> Neighbors(HexCell cell) =>
        Rings.GetOrAdd(cell, key => [.. HexGrid.Disk(key, 1).Where(near => near != key)]);

    /// <summary>Lists the neighbors of a cell that are part of a footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalNeighborsInFootprint</c>.</para>
    /// <para>When to use: By the march searches, which stay inside the battle area.</para>
    /// <para>Expected outcome: The neighbors in ring order that the footprint holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="footprint">The cells of the battle area.</param>
    public static ImmutableArray<HexCell> NeighborsIn(HexCell cell, IReadOnlySet<HexCell> footprint) =>
        [.. Neighbors(cell).Where(footprint.Contains)];

    /// <summary>Builds the neighbors-in-footprint list of every footprint cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildTacticalFootprintAdjacencyMap</c>, kept by a march session.</para>
    /// <para>When to use: Once for each footprint.</para>
    /// <para>Expected outcome: A map in footprint order, equal to <see cref="NeighborsIn"/> for every cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="footprint">The cells of the battle area, in order.</param>
    public static Dictionary<HexCell, ImmutableArray<HexCell>> Adjacency(IReadOnlyCollection<HexCell> footprint)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        GameLog.Debug("Building the adjacency of {0} battle cells", footprint.Count);
        HashSet<HexCell> set = [.. footprint];
        return footprint.ToDictionary(cell => cell, cell => NeighborsIn(cell, set));
    }

    /// <summary>Finds the slot at which a neighbor sits in a cell's ring.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>neighborSlotIndex</c>.</para>
    /// <para>When to use: To read the side mask toward a neighbor.</para>
    /// <para>Expected outcome: The index, or null when the cells are not adjacent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell whose ring is read.</param>
    /// <param name="to">The neighbor.</param>
    public static int? SlotIndex(HexCell from, HexCell to)
    {
        int index = Neighbors(from).IndexOf(to);
        return index >= 0 ? index : null;
    }

    /// <summary>Tells whether a mask has a road or a railway on any side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportMaskHasAnyRoadOrRail</c>, with its length check.</para>
    /// <para>When to use: To tell a cell on a line from one off it.</para>
    /// <para>Expected outcome: False when either array differs from the ring length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="masks">The cell's masks.</param>
    /// <param name="ringLength">The number of neighbors of the cell.</param>
    public static bool HasAny(TransportMasks masks, int ringLength)
    {
        ArgumentNullException.ThrowIfNull(masks);
        return masks.Road.Length == ringLength && masks.Rail.Length == ringLength && (masks.Road.Contains(true) || masks.Rail.Contains(true));
    }

    /// <summary>Tells whether a step between neighbors may use the line, by the any-side rule.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportMarchAdjacentPairAllowsStep</c>. Both cells need a road or railway on some side, and neither may be rubble.</para>
    /// <para>When to use: By the land march cost and the planner.</para>
    /// <para>Expected outcome: True for adjacent cells that are both on a line and not rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell the step leaves.</param>
    /// <param name="to">The cell the step enters.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool PairAllowsStep(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(rubble);
        if (rubble.Contains(from) || rubble.Contains(to) || !Neighbors(from).Contains(to))
        {
            return false;
        }

        return OnLine(from, lines) && OnLine(to, lines);
    }

    /// <summary>Tells whether the middle cell of three joins both neighbors, by the any-side rule.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportMarchInteriorContinuity</c>.</para>
    /// <para>When to use: By tests and the planner's continuity checks.</para>
    /// <para>Expected outcome: False when the outer cells are the same cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The cell before.</param>
    /// <param name="current">The middle cell.</param>
    /// <param name="next">The cell after.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool InteriorContinuity(HexCell previous, HexCell current, HexCell next, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        previous != next && PairAllowsStep(current, previous, lines, rubble) && PairAllowsStep(current, next, lines, rubble);

    /// <summary>Tells whether the side of a cell toward a neighbor carries a road or railway.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportEdgeActive</c>: only the leaving cell's mask counts.</para>
    /// <para>When to use: By the order checks and tests of the shared edge.</para>
    /// <para>Expected outcome: False for rubble, for cells that are not adjacent and for a mask of the wrong length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell whose side is read.</param>
    /// <param name="to">The neighbor.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool EdgeActive(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        SideFlag(from, to, lines, rubble, masks => [.. masks.Road.Zip(masks.Rail, (road, rail) => road || rail)]);

    /// <summary>Tells whether the side of a cell toward a neighbor carries a road.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportStepRoadActive</c>.</para>
    /// <para>When to use: By the order checks.</para>
    /// <para>Expected outcome: As <see cref="EdgeActive"/>, for the road mask only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell whose side is read.</param>
    /// <param name="to">The neighbor.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool StepRoadActive(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        SideFlag(from, to, lines, rubble, masks => masks.Road);

    /// <summary>Tells whether the side of a cell toward a neighbor carries a railway.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportStepRailActive</c>.</para>
    /// <para>When to use: By the order checks.</para>
    /// <para>Expected outcome: As <see cref="EdgeActive"/>, for the railway mask only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell whose side is read.</param>
    /// <param name="to">The neighbor.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool StepRailActive(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        SideFlag(from, to, lines, rubble, masks => masks.Rail);

    /// <summary>Gives the speed multiplier of a step between neighbors.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportStepSpeedMultiplier</c>: 3 when the leaving cell has a railway on any side, else 2 when it has a road on any side.</para>
    /// <para>When to use: By tests and previews of the march.</para>
    /// <para>Expected outcome: 1 when the pair does not allow the step or the mask has the wrong length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell the step leaves.</param>
    /// <param name="to">The cell the step enters.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static double StepSpeedMultiplier(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble)
    {
        if (!PairAllowsStep(from, to, lines, rubble) || !lines.TryGetValue(from, out TransportMasks? masks))
        {
            return 1;
        }

        int ring = Neighbors(from).Length;
        if (masks.Road.Length != ring || masks.Rail.Length != ring)
        {
            return 1;
        }

        return masks.Rail.Contains(true) ? RailMultiplier : masks.Road.Contains(true) ? RoadMultiplier : 1;
    }

    /// <summary>Tells whether both cells carry the shared edge.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportReciprocalBoundaryActive</c>.</para>
    /// <para>When to use: By the order checks of a march along a line.</para>
    /// <para>Expected outcome: True when <see cref="EdgeActive"/> holds in both directions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The first cell.</param>
    /// <param name="to">The second cell.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool ReciprocalBoundaryActive(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        EdgeActive(from, to, lines, rubble) && EdgeActive(to, from, lines, rubble);

    /// <summary>Tells whether the middle cell marks the sides toward both neighbors.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportInteriorContinuityOnCurr</c>.</para>
    /// <para>When to use: By the order checks of a march along a line.</para>
    /// <para>Expected outcome: False when the outer cells are the same cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The cell before.</param>
    /// <param name="current">The middle cell.</param>
    /// <param name="next">The cell after.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool InteriorContinuityOnCurrent(HexCell previous, HexCell current, HexCell next, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        previous != next && EdgeActive(current, previous, lines, rubble) && EdgeActive(current, next, lines, rubble);

    /// <summary>Tells whether a cell lies on a line that rubble has not cut.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellHasActiveTransportCorridor</c>, which reads the raw side lists and not the masks.</para>
    /// <para>When to use: When a cell counts as strikeable infrastructure.</para>
    /// <para>Expected outcome: False for rubble and for a cell with no marked side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="road">The road sides of the battle's cells.</param>
    /// <param name="rail">The railway sides of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool HasActiveCorridor(HexCell cell, IReadOnlyDictionary<HexCell, ImmutableArray<bool>> road, IReadOnlyDictionary<HexCell, ImmutableArray<bool>> rail, IReadOnlySet<HexCell> rubble)
    {
        ArgumentNullException.ThrowIfNull(road);
        ArgumentNullException.ThrowIfNull(rail);
        ArgumentNullException.ThrowIfNull(rubble);
        if (rubble.Contains(cell))
        {
            return false;
        }

        return (road.TryGetValue(cell, out ImmutableArray<bool> roadSides) && roadSides.Contains(true)) || (rail.TryGetValue(cell, out ImmutableArray<bool> railSides) && railSides.Contains(true));
    }

    /// <summary>Tells whether an infantry or armor unit may be placed on a cell that only a line makes reachable.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalInfantryArmorSpawnAllowedViaTransport</c>.</para>
    /// <para>When to use: By the placement of land units.</para>
    /// <para>Expected outcome: True when some neighbor in the footprint joins the cell by a line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="footprint">The cells of the battle area.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    public static bool SpawnAllowedViaTransport(HexCell cell, IReadOnlySet<HexCell> footprint, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble) =>
        Neighbors(cell).Any(near => footprint.Contains(near) && PairAllowsStep(cell, near, lines, rubble));

    /// <summary>Builds the masks of the footprint cells from raw side lists.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalFootprintTransportOverlayRecords</c>: pads the shorter list with false, skips cells outside the footprint and empty lists.</para>
    /// <para>When to use: When a battle's road and railway sides are read from a map or an export.</para>
    /// <para>Expected outcome: The masks by cell, which is empty when no cell has any side list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="footprint">The cells of the battle area.</param>
    /// <param name="overlays">The cell, road sides and railway sides of each overlay.</param>
    public static Dictionary<HexCell, TransportMasks> FootprintMasks(IReadOnlySet<HexCell> footprint, IEnumerable<(HexCell Cell, ImmutableArray<bool> Road, ImmutableArray<bool> Rail)> overlays)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        ArgumentNullException.ThrowIfNull(overlays);
        var masks = new Dictionary<HexCell, TransportMasks>();
        foreach ((HexCell cell, ImmutableArray<bool> road, ImmutableArray<bool> rail) in overlays)
        {
            int length = Math.Max(road.Length, rail.Length);
            if (!footprint.Contains(cell) || length == 0)
            {
                continue;
            }

            masks[cell] = new TransportMasks(Pad(road, length), Pad(rail, length));
        }

        return masks;
    }

    /// <summary>Tells whether a cell has a road or railway on some side, with a valid mask.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTransportCellHasValidAnySideOverlay</c>.</para>
    /// <para>When to use: By <see cref="PairAllowsStep"/> and the line price.</para>
    /// <para>Expected outcome: False for a cell with no mask or a mask of the wrong length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    public static bool OnLine(HexCell cell, IReadOnlyDictionary<HexCell, TransportMasks> lines) =>
        lines.TryGetValue(cell, out TransportMasks? masks) && HasAny(masks, Neighbors(cell).Length);

    /// <summary>Reads one flag of the leaving cell's mask at the slot of a neighbor.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the lookup of the edge, road and railway checks.</para>
    /// <para>When to use: By those three checks only.</para>
    /// <para>Expected outcome: False for rubble, a missing mask, a non-neighbor or a mask of the wrong length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell whose side is read.</param>
    /// <param name="to">The neighbor.</param>
    /// <param name="lines">The masks of the battle's cells.</param>
    /// <param name="rubble">The rubble cells.</param>
    /// <param name="flags">Picks the flags to read from the masks.</param>
    private static bool SideFlag(HexCell from, HexCell to, IReadOnlyDictionary<HexCell, TransportMasks> lines, IReadOnlySet<HexCell> rubble, Func<TransportMasks, ImmutableArray<bool>> flags)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(rubble);
        if (rubble.Contains(from) || rubble.Contains(to))
        {
            return false;
        }

        ImmutableArray<HexCell> ring = Neighbors(from);
        int slot = ring.IndexOf(to);
        if (slot < 0 || !lines.TryGetValue(from, out TransportMasks? masks) || masks.Road.Length != ring.Length || masks.Rail.Length != ring.Length)
        {
            return false;
        }

        return flags(masks)[slot];
    }

    /// <summary>Pads a side list with false to a length.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a short list stand next to a longer one, as the reference does.</para>
    /// <para>When to use: By <see cref="FootprintMasks"/> only.</para>
    /// <para>Expected outcome: The list itself when long enough.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The list.</param>
    /// <param name="length">The wanted length.</param>
    private static ImmutableArray<bool> Pad(ImmutableArray<bool> sides, int length) =>
        sides.Length >= length ? sides : [.. sides, .. Enumerable.Repeat(false, length - sides.Length)];
}
