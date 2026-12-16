namespace AgentWars.Presentation.Surface;

/// <summary>Works out how far each stretch of water is from land, on a coarse grid.</summary>
/// <remarks>
/// <para>Purpose: The sea within a quarter of a hex of land is drawn lighter. The shader needs the distance to land at each pixel, so the grid holds it, in world units, capped at the band's width and scaled to 0 to 255. Land is 0. The grid is coarse (a factor of 4 on the surface) because the global map has about 3 million coarse texels, which are built on the loading worker, and the texture is read with linear filtering. A coarse texel is land when any of its texels has a water share below 128. A two-pass chamfer distance with the texel's world size gives the distance, and on a map that wraps the passes run over the columns twice so that distances cross the seam.</para>
/// <para>When to use: Once, on the loading worker, after the surface is built.</para>
/// <para>Expected outcome: Water next to land is about one coarse texel from it, and water far from land is the cap.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ShoreDistanceGrid
{
    /// <summary>The water share below which a texel counts as land.</summary>
    private const int LandBelow = 128;

    /// <summary>Builds the grid.</summary>
    /// <remarks>
    /// <para>Purpose: The one entry point of the class.</para>
    /// <para>When to use: Once for each surface.</para>
    /// <para>Expected outcome: One byte for each coarse texel, row by row, with the grid's size in the outputs.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null surface, <see cref="ArgumentOutOfRangeException"/> for a factor or width that is not positive.</para>
    /// </remarks>
    /// <param name="surface">The surface, which gives the water share and the world's size.</param>
    /// <param name="factor">How many texels of the surface make one coarse texel along each side.</param>
    /// <param name="widthWorld">The distance at which the value is capped, in world units.</param>
    /// <param name="columns">The number of coarse columns.</param>
    /// <param name="rows">The number of coarse rows.</param>
    public static byte[] Build(MapSurface surface, int factor, double widthWorld, out int columns, out int rows)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentOutOfRangeException.ThrowIfLessThan(factor, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(widthWorld, 0.0);
        SurfaceFrame frame = surface.Frame;
        columns = (frame.Columns + factor - 1) / factor;
        rows = (frame.Rows + factor - 1) / factor;
        double stepX = frame.WorldWidth / columns;
        double stepZ = frame.WorldDepth / rows;
        double diagonal = Math.Sqrt((stepX * stepX) + (stepZ * stepZ));
        float[] distance = new float[columns * rows];
        ReadOnlySpan<byte> cover = surface.Cover.Span;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                bool land = false;
                for (int y = row * factor; y < Math.Min(frame.Rows, (row + 1) * factor) && !land; y++)
                {
                    for (int x = column * factor; x < Math.Min(frame.Columns, (column + 1) * factor) && !land; x++)
                    {
                        land = cover[((y * frame.Columns) + x) * 2] < LandBelow;
                    }
                }

                distance[(row * columns) + column] = land ? 0f : float.MaxValue;
            }
        }

        int passes = frame.Wraps ? 2 : 1;
        for (int pass = 0; pass < passes; pass++)
        {
            Sweep(distance, columns, rows, frame.Wraps, (float)stepX, (float)stepZ, (float)diagonal, forward: true);
            Sweep(distance, columns, rows, frame.Wraps, (float)stepX, (float)stepZ, (float)diagonal, forward: false);
        }

        byte[] bytes = new byte[distance.Length];
        for (int index = 0; index < bytes.Length; index++)
        {
            bytes[index] = (byte)Math.Round(Math.Clamp(distance[index] / widthWorld, 0.0, 1.0) * 255.0);
        }

        return bytes;
    }

    /// <summary>Runs one pass of the distance over the grid.</summary>
    /// <remarks>
    /// <para>Purpose: The forward pass looks west and north, the backward pass east and south, each with the world size of a step.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Each value is lowered by the best neighbor plus its step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The grid.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The rows.</param>
    /// <param name="wraps">Whether the first and last column are neighbors.</param>
    /// <param name="stepX">The world size of a step along a row.</param>
    /// <param name="stepZ">The world size of a step along a column.</param>
    /// <param name="diagonal">The world size of a diagonal step.</param>
    /// <param name="forward">True for the pass that looks west and north.</param>
    private static void Sweep(float[] distance, int columns, int rows, bool wraps, float stepX, float stepZ, float diagonal, bool forward)
    {
        int direction = forward ? 1 : -1;
        for (int r = 0; r < rows; r++)
        {
            int row = forward ? r : rows - 1 - r;
            for (int c = 0; c < columns; c++)
            {
                int column = forward ? c : columns - 1 - c;
                float best = distance[(row * columns) + column];
                best = Math.Min(best, Neighbor(distance, columns, rows, wraps, column - direction, row, stepX));
                best = Math.Min(best, Neighbor(distance, columns, rows, wraps, column, row - direction, stepZ));
                best = Math.Min(best, Neighbor(distance, columns, rows, wraps, column - direction, row - direction, diagonal));
                best = Math.Min(best, Neighbor(distance, columns, rows, wraps, column + direction, row - direction, diagonal));
                distance[(row * columns) + column] = best;
            }
        }
    }

    /// <summary>Gives a neighbor's value plus the step to it.</summary>
    /// <remarks>
    /// <para>Purpose: Handles the edge of the grid and the seam of a map that wraps.</para>
    /// <para>When to use: By <see cref="Sweep"/>.</para>
    /// <para>Expected outcome: A very large value for a neighbor off the grid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The grid.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The rows.</param>
    /// <param name="wraps">Whether the columns wrap.</param>
    /// <param name="column">The neighbor's column, possibly off the grid.</param>
    /// <param name="row">The neighbor's row, possibly off the grid.</param>
    /// <param name="step">The world size of the step.</param>
    private static float Neighbor(float[] distance, int columns, int rows, bool wraps, int column, int row, float step)
    {
        if (row < 0 || row >= rows)
        {
            return float.MaxValue;
        }

        if (wraps)
        {
            column = ((column % columns) + columns) % columns;
        }
        else if (column < 0 || column >= columns)
        {
            return float.MaxValue;
        }

        float value = distance[(row * columns) + column];
        return value >= float.MaxValue ? float.MaxValue : value + step;
    }
}
