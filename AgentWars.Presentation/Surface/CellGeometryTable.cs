using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>The numbers that the shader needs to space the dashes of a home line evenly around a hex.</summary>
/// <remarks>
/// <para>Purpose: Each cell has four floats: the center of the hex in map coordinates (0 to 1 across and down), the length of its outline in world units, and a zero. The shader measures the angle of a pixel around the center and cuts the outline into a whole number of dashes, so the dashes stay put as the camera moves and need no guess of the direction of the edge.</para>
/// <para>When to use: Once when a map loads, for the cells of the surface.</para>
/// <para>Expected outcome: <c>(cells.Count + 1) * 4</c> floats, with the ground off the map as the zeros of column 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CellGeometryTable
{
    /// <summary>Encodes the center and outline length of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: The table behind the shader's <c>cell_geometry</c> texture.</para>
    /// <para>When to use: When a map loads.</para>
    /// <para>Expected outcome: Floats in cell order, so that cell number n starts at <c>n * 4</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="cells">The cells in cell order.</param>
    public static float[] Encode(SurfaceFrame frame, ImmutableArray<HexCell> cells)
    {
        float[] table = new float[(cells.Length + 1) * 4];
        double unitsPerTexel = frame.TexelSize * frame.UnitsPerPlane;
        for (int index = 0; index < cells.Length; index++)
        {
            TexelPoint center = frame.TexelAt(HexGrid.Center(cells[index]));
            ImmutableArray<LatLng> ring = HexGrid.Boundary(cells[index]);
            double perimeter = 0.0;
            TexelPoint previous = frame.TexelAt(ring[^1]);
            foreach (LatLng corner in ring)
            {
                TexelPoint at = frame.TexelAt(corner);
                double across = at.Column - previous.Column;
                if (frame.Wraps)
                {
                    across -= Math.Round(across / frame.Columns) * frame.Columns;
                }

                perimeter += Math.Sqrt((across * across) + Math.Pow(at.Row - previous.Row, 2));
                previous = at;
            }

            int at4 = (index + 1) * 4;
            table[at4] = (float)(center.Column / frame.Columns);
            table[at4 + 1] = (float)(center.Row / frame.Rows);
            table[at4 + 2] = (float)(perimeter * unitsPerTexel);
        }

        return table;
    }
}
