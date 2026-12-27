namespace AgentWars.Presentation.Surface;

/// <summary>A grid of distances to sweep.</summary>
/// <remarks>
/// <para>Purpose: The shape and the step lengths of a grid for <see cref="ChamferSweep"/>.</para>
/// <para>When to use: With <see cref="ChamferSweep.Run"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Columns">The grid's width.</param>
/// <param name="Rows">The grid's height.</param>
/// <param name="Wraps">Whether the first and last columns are neighbors.</param>
/// <param name="StepX">The distance from a texel to the next across.</param>
/// <param name="StepZ">The distance from a texel to the next down.</param>
public readonly record struct ChamferGrid(int Columns, int Rows, bool Wraps, float StepX, float StepZ);

/// <summary>Spreads distances over a grid with a two-pass chamfer sweep.</summary>
/// <remarks>
/// <para>Purpose: One distance transform for the shore's distance and the depth of weather areas.</para>
/// <para>When to use: After setting each texel to 0 where distances start and to <see cref="float.MaxValue"/> elsewhere.</para>
/// <para>Expected outcome: Each texel holds about its distance to the nearest start, or stays at the largest value when there is none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChamferSweep
{
    /// <summary>Spreads the distances in place.</summary>
    /// <remarks>
    /// <para>Purpose: A pass from the top left and one from the bottom right, twice on a grid that wraps.</para>
    /// <para>When to use: Once for a grid.</para>
    /// <para>Expected outcome: The distances filled in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distances, one for each texel, row by row.</param>
    /// <param name="grid">The grid's shape.</param>
    public static void Run(float[] distance, ChamferGrid grid)
    {
        int passes = grid.Wraps ? 2 : 1;
        for (int pass = 0; pass < passes; pass++)
        {
            Pass(distance, grid, 1);
            Pass(distance, grid, -1);
        }
    }

    /// <summary>Runs one pass over the grid.</summary>
    /// <remarks>
    /// <para>Purpose: Visits the texels in one direction and takes the shortest of the neighbors already visited.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The distances spread one way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distances.</param>
    /// <param name="grid">The grid's shape.</param>
    /// <param name="direction">1 from the top left, -1 from the bottom right.</param>
    private static void Pass(float[] distance, ChamferGrid grid, int direction)
    {
        float diagonal = (float)Math.Sqrt((grid.StepX * grid.StepX) + (grid.StepZ * grid.StepZ));
        for (int r = 0; r < grid.Rows; r++)
        {
            int row = direction > 0 ? r : grid.Rows - 1 - r;
            for (int c = 0; c < grid.Columns; c++)
            {
                int column = direction > 0 ? c : grid.Columns - 1 - c;
                float best = distance[(row * grid.Columns) + column];
                best = Math.Min(best, Neighbor(distance, grid, column - direction, row, grid.StepX));
                best = Math.Min(best, Neighbor(distance, grid, column, row - direction, grid.StepZ));
                best = Math.Min(best, Neighbor(distance, grid, column - direction, row - direction, diagonal));
                best = Math.Min(best, Neighbor(distance, grid, column + direction, row - direction, diagonal));
                distance[(row * grid.Columns) + column] = best;
            }
        }
    }

    /// <summary>Gives a neighbor's value plus the step to it.</summary>
    /// <remarks>
    /// <para>Purpose: A neighbor off a grid that does not wrap, or with no distance yet, adds nothing.</para>
    /// <para>When to use: By <see cref="Pass"/>.</para>
    /// <para>Expected outcome: The distance through the neighbor, or the largest value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distances.</param>
    /// <param name="grid">The grid's shape.</param>
    /// <param name="column">The neighbor's column.</param>
    /// <param name="row">The neighbor's row.</param>
    /// <param name="step">The distance to it.</param>
    private static float Neighbor(float[] distance, ChamferGrid grid, int column, int row, float step)
    {
        if (row < 0 || row >= grid.Rows)
        {
            return float.MaxValue;
        }

        if (grid.Wraps)
        {
            column = ((column % grid.Columns) + grid.Columns) % grid.Columns;
        }
        else if (column < 0 || column >= grid.Columns)
        {
            return float.MaxValue;
        }

        float value = distance[(row * grid.Columns) + column];
        return value >= float.MaxValue ? float.MaxValue : value + step;
    }
}
