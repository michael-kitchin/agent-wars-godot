using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Cells and side masks for the tests of the battle rules.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>tacticalHexFixtures.ts</c> and <c>tacticalLineFixtures.ts</c>, which pick cells of resolution 4 by place and build straight lines of cells and the masks of a road.</para>
/// <para>When to use: By the tests of the movement and the order checks.</para>
/// <para>Expected outcome: The same cells as the reference's helpers, because the geometry matches h3-js.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleHexFixtures
{
    /// <summary>Gives the battle-resolution cell at a place.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCell</c>.</para>
    /// <para>When to use: To pick a cell for a case.</para>
    /// <para>Expected outcome: The cell of resolution 4 that holds the place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude in degrees.</param>
    /// <param name="longitude">The longitude in degrees.</param>
    public static HexCell Cell(double latitude, double longitude) => HexGrid.CellAt(new LatLng(latitude, longitude), 4);

    /// <summary>Gives the first neighbor in ring order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>firstRingCellDistinctFrom</c>.</para>
    /// <para>When to use: To pick a cell next to another.</para>
    /// <para>Expected outcome: The first cell of the ring that is not the center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="center">The center.</param>
    public static HexCell FirstNeighbor(HexCell center) => RoadRailLinks.Neighbors(center)[0];

    /// <summary>Gives a straight line of cells inside one strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalLine</c>: the first straight path of the length that starts at the center child of the parent at 12, 34 and stays in that parent.</para>
    /// <para>When to use: For marches along a line of known length.</para>
    /// <para>Expected outcome: The cells in order.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no such line exists.</para>
    /// </remarks>
    /// <param name="length">The number of cells.</param>
    public static ImmutableArray<HexCell> Line(int length)
    {
        HexCell parent = HexGrid.CellAt(new LatLng(12, 34), 1);
        HexCell start = HexGrid.CenterChild(parent, 4);
        foreach (HexCell end in HexGrid.Disk(start, length - 1))
        {
            if (HexRange.Distance(start, end) != length - 1)
            {
                continue;
            }

            ImmutableArray<HexCell> line = HexRange.Path(start, end) ?? [];
            if (line.Length == length && line.All(cell => HexGrid.Parent(cell, 1) == parent) && IsStraight(line))
            {
                return line;
            }
        }

        throw new InvalidOperationException($"No straight line of {length} cells inside one parent.");
    }

    /// <summary>Gives the masks of a road that runs along side 0 of each cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>roadOnCells</c>.</para>
    /// <para>When to use: To put a road on cells with no map.</para>
    /// <para>Expected outcome: A mask for each cell with only slot 0 set in the road and none in the railway.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells.</param>
    public static Dictionary<HexCell, TransportMasks> RoadOn(IEnumerable<HexCell> cells) =>
        cells.ToDictionary(cell => cell, cell => new TransportMasks(Slots(cell, slot => slot == 0), Slots(cell, _ => false)));

    /// <summary>Builds a side list of the ring length of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tests build lists with <c>Array.from({ length }, ...)</c>.</para>
    /// <para>When to use: To make masks that fit the cell's ring.</para>
    /// <para>Expected outcome: One flag for each neighbor of the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell whose ring gives the length.</param>
    /// <param name="flag">Tells whether a slot is set.</param>
    public static ImmutableArray<bool> Slots(HexCell cell, Func<int, bool> flag) =>
        [.. Enumerable.Range(0, RoadRailLinks.Neighbors(cell).Length).Select(flag)];

    /// <summary>Finds a three-step detour that goes around the middle cell of a line of three.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>detourAroundMiddle</c>.</para>
    /// <para>When to use: For the beat search cases that compare a stop on the middle cell with a way around it.</para>
    /// <para>Expected outcome: Two cells, so that start, first, second, end is a path of three steps that avoids the middle.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no such detour exists.</para>
    /// </remarks>
    /// <param name="line">A line of three cells.</param>
    public static (HexCell First, HexCell Second) DetourAroundMiddle(ImmutableArray<HexCell> line)
    {
        HexCell start = line[0];
        HexCell middle = line[1];
        HexCell end = line[2];
        foreach (HexCell first in RoadRailLinks.Neighbors(start))
        {
            if (first == middle || HexRange.Distance(first, end) != 2)
            {
                continue;
            }

            foreach (HexCell second in RoadRailLinks.Neighbors(first))
            {
                if (second != middle && second != start && HexRange.Distance(second, end) == 1 && HexRange.Distance(second, start) == 2)
                {
                    return (first, second);
                }
            }
        }

        throw new InvalidOperationException("No three-step detour around the middle cell.");
    }

    /// <summary>Tells whether a line of cells runs straight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isStraight</c>: each cell shares exactly one neighbor with the cell two before it.</para>
    /// <para>When to use: By <see cref="Line"/> only.</para>
    /// <para>Expected outcome: True for a straight line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The cells.</param>
    private static bool IsStraight(ImmutableArray<HexCell> line) =>
        line.Skip(2).Select((cell, index) => (cell, before: HexGrid.Disk(line[index], 1))).All(pair => HexGrid.Disk(pair.cell, 1).Count(near => pair.before.Contains(near)) == 1);
}
