using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>Says which edges of each hex glow with its side's color.</summary>
/// <remarks>
/// <para>Purpose: A side's color glows inward along the edges of its territory, so the outline of a whole territory reads at a glance. An edge glows when the hex is known to belong to a seat and the hex across is not known to belong to the same seat, which includes an unclaimed or unknown hex, a hex of Neutral and the edge of the map. Neutral's own hexes do not glow.</para>
/// <para>When to use: When a board is drawn.</para>
/// <para>Expected outcome: One byte for each cell number, with a bit for each glowing edge.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BorderGlow
{
    /// <summary>Gives the glowing edges of every cell.</summary>
    /// <param name="table">The edges of the map's cells.</param>
    /// <param name="controllerOf">The known controller of a cell, or null.</param>
    /// <returns><c>table.Cells.Length + 1</c> bytes, with 0 for the ground off the map.</returns>
    public static byte[] Masks(CellEdgeTable table, Func<HexCell, Owner?> controllerOf)
    {
        Owner?[] controllers = [null, .. table.Cells.Select(controllerOf)];
        byte[] masks = new byte[controllers.Length];
        for (int number = 1; number < controllers.Length; number++)
        {
            if (controllers[number] is not { Seat: not null } owner)
            {
                continue;
            }

            for (int edge = 0; edge < table.EdgeCount(number); edge++)
            {
                int across = table.Edge(number, edge).Neighbor;
                if (across < 0 || controllers[across] != owner)
                {
                    masks[number] |= (byte)(1 << edge);
                }
            }
        }

        return masks;
    }
}
