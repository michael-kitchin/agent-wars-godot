using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>Builds the coarse picture of a map's weather.</summary>
/// <remarks>
/// <para>Purpose: Effects that hang over the ground read weather by place and not by cell, with soft edges, and cloud fades out before the border of its area. A grid a quarter of the surface's resolution is enough for both.</para>
/// <para>When to use: On a worker, when the weather of a map changes.</para>
/// <para>Expected outcome: A <see cref="WeatherGridImage"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WeatherGrid
{
    /// <summary>The surface texels across one grid texel.</summary>
    public const int Factor = 4;

    /// <summary>Builds the grid.</summary>
    /// <remarks>
    /// <para>Purpose: Each grid texel takes the weather of the cell at the middle of its block. The grid covers exactly the map, so it is read with the map's texture coordinates. The alpha is the distance to the nearest texel with neither rain nor snow, as a share of <see cref="WeatherLook.CloudFadeWidth"/>, so two cloudy hexes join with no fade.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: Rain, snow and heat as 0 or 255, off the map mild, and the chunks that hold cloud.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="surface">The surface, for cell numbers.</param>
    /// <param name="byCell">The weather of each cell, in the order of the surface's cells.</param>
    /// <param name="split">The terrain's chunks across and down.</param>
    public static WeatherGridImage Build(MapSurface surface, IReadOnlyList<WeatherState> byCell, int split)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(byCell);
        ArgumentOutOfRangeException.ThrowIfLessThan(split, 1);
        SurfaceFrame frame = surface.Frame;
        int columns = (frame.Columns + Factor - 1) / Factor;
        int rows = (frame.Rows + Factor - 1) / Factor;
        byte[] rgba = new byte[columns * rows * 4];
        float[] depth = new float[columns * rows];
        bool[] chunks = new bool[split * split];
        for (int row = 0; row < rows; row++)
        {
            int y = (int)((row + 0.5) * frame.Rows / rows);
            for (int column = 0; column < columns; column++)
            {
                int number = surface.CellNumberAt((int)((column + 0.5) * frame.Columns / columns), y);
                WeatherState state = number == 0 ? WeatherState.Mild : byCell[number - 1];
                int texel = (row * columns) + column;
                if (state != WeatherState.Mild)
                {
                    rgba[(texel * 4) + (int)state - 1] = byte.MaxValue;
                }

                bool cloudy = state is WeatherState.Rain or WeatherState.Snow;
                depth[texel] = cloudy ? float.MaxValue : 0f;
                if (cloudy)
                {
                    Mark(chunks, split, (column, columns), (row, rows));
                }
            }
        }

        ChamferSweep.Run(depth, new ChamferGrid(columns, rows, frame.Wraps, (float)(frame.WorldWidth / columns), (float)(frame.WorldDepth / rows)));
        for (int texel = 0; texel < depth.Length; texel++)
        {
            rgba[(texel * 4) + 3] = (byte)Math.Round(Math.Clamp(depth[texel] / WeatherLook.CloudFadeWidth, 0.0, 1.0) * 255.0);
        }

        return new WeatherGridImage(columns, rows, rgba, [.. chunks]);
    }

    /// <summary>Marks every chunk that a grid texel overlaps.</summary>
    /// <remarks>
    /// <para>Purpose: A texel on a chunk's edge lies in both chunks.</para>
    /// <para>When to use: For each cloudy texel.</para>
    /// <para>Expected outcome: The chunks marked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chunks">The marks, by column times the split plus row.</param>
    /// <param name="split">The chunks across and down.</param>
    /// <param name="across">The texel's column and the grid's width.</param>
    /// <param name="down">The texel's row and the grid's height.</param>
    private static void Mark(bool[] chunks, int split, (int Index, int Count) across, (int Index, int Count) down)
    {
        for (int column = across.Index * split / across.Count; column <= (((across.Index + 1) * split) - 1) / across.Count; column++)
        {
            for (int row = down.Index * split / down.Count; row <= (((down.Index + 1) * split) - 1) / down.Count; row++)
            {
                chunks[(column * split) + row] = true;
            }
        }
    }
}
