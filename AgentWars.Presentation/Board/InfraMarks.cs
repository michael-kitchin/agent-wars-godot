using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Board;

/// <summary>Finds the infrastructure marks of a board.</summary>
/// <remarks>
/// <para>Purpose: The normal view draws an airplane or an anchor on each explored hex that has an airport or a seaport. The close view draws them on their own cells, a yellow disk on each other city cell, and rubble where infrastructure was lost. Fortification ticks are not part of this.</para>
/// <para>When to use: When a view is shown, and when the layer is built again.</para>
/// <para>Expected outcome: Plain values that the layer turns into nodes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class InfraMarks
{
    /// <summary>Lists the hexes that get an airplane or an anchor in the normal view.</summary>
    /// <remarks>
    /// <para>Purpose: Only explored hexes show glyphs, and they show the printed infrastructure, as the reference does.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: One entry for each explored hex with an airport or a seaport.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public static ImmutableArray<StrategicInfra> Strategic(MapBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        return
        [
            .. board.Marks
                .Where(marks => (marks.Start.Airports > 0 || marks.Start.Seaports > 0) && board.IsExplored(marks.Cell))
                .Select(marks => new StrategicInfra(marks.Cell, marks.Start.Airports > 0, marks.Start.Seaports > 0)),
        ];
    }

    /// <summary>Lists the marks of the close view.</summary>
    /// <remarks>
    /// <para>Purpose: An airport or seaport cell gets its glyph. A city cell without either gets the yellow disk. Lost infrastructure shows as rubble on the first cells of its kind, in cell order, because the view says how many were lost and not which.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: Marks for the cells of explored hexes that have infrastructure.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null board.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public static ImmutableArray<InfraMark> Close(MapBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        ImmutableArray<InfraMark>.Builder marks = ImmutableArray.CreateBuilder<InfraMark>();
        foreach (HexMarks hex in board.Marks)
        {
            if (!board.IsExplored(hex.Cell) || (hex.Start.UrbanCells == 0 && hex.Start.Airports == 0 && hex.Start.Seaports == 0))
            {
                continue;
            }

            int lostCities = hex.Start.UrbanCells - hex.Now.UrbanCells;
            int lostAirports = hex.Start.Airports - hex.Now.Airports;
            int lostSeaports = hex.Start.Seaports - hex.Now.Seaports;
            foreach (HexCell cell in board.Map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Order())
            {
                if (!board.Map.TacticalCells.TryGetValue(cell, out TacticalCell tactical))
                {
                    continue;
                }

                if (tactical.IsAirport || tactical.IsSeaport)
                {
                    bool lost = (tactical.IsAirport && lostAirports-- > 0) || (tactical.IsSeaport && !tactical.IsAirport && lostSeaports-- > 0);
                    marks.Add(new InfraMark(hex.Cell, cell, lost ? InfraKind.Rubble : tactical.IsAirport ? InfraKind.Airport : InfraKind.Seaport));
                    if (tactical.IsAirport && tactical.IsSeaport && !lost)
                    {
                        marks.Add(new InfraMark(hex.Cell, cell, InfraKind.Seaport));
                    }
                }
                else if (tactical.IsUrban)
                {
                    marks.Add(new InfraMark(hex.Cell, cell, lostCities-- > 0 ? InfraKind.Rubble : InfraKind.City));
                }
            }
        }

        return marks.ToImmutable();
    }
}
