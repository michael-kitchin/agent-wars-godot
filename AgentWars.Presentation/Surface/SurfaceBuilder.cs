using AgentWars.Core.Geometry;
using AgentWars.Presentation.Elevation;

namespace AgentWars.Presentation.Surface;

/// <summary>Lays a map out on its frame.</summary>
/// <remarks>
/// <para>Purpose: Samples the elevation pack for each texel, finds each texel's cell and its distance to the cell's border, and returns it all as one <see cref="MapSurface"/>. Everything that the shader reads is laid out on the display frame, so the tile format does not depend on the projection.</para>
/// <para>When to use: Off the main thread, when a map or a battle is loaded.</para>
/// <para>Expected outcome: A surface. The work is parallel by row and checks for cancellation in each row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SurfaceBuilder
{
    /// <summary>Builds the surface of a request.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the height stage, the cell stage and the border stage.</para>
    /// <para>When to use: Once for each map or battle.</para>
    /// <para>Expected outcome: The surface, which owns its arrays.</para>
    /// </remarks>
    /// <param name="request">The frame, the sampler and the cells.</param>
    /// <param name="cancellation">Stops the work between rows.</param>
    /// <exception cref="OperationCanceledException">The work was cancelled.</exception>
    public static MapSurface Build(SurfaceRequest request, CancellationToken cancellation)
    {
        SurfaceFrame frame = request.Frame;
        int texels = frame.Columns * frame.Rows;
        ushort[] heights = new ushort[texels];
        byte[] cover = new byte[texels * 2];
        var options = new ParallelOptions { CancellationToken = cancellation };
        Parallel.For(0, frame.Rows, options, row =>
        {
            for (int column = 0; column < frame.Columns; column++)
            {
                LatLng point = frame.LatLngAt(column + 0.5, row + 0.5);
                ElevationSample sample = request.Sampler.SampleAt(point.Latitude, point.Longitude, request.Smooth);
                int index = (row * frame.Columns) + column;
                heights[index] = (ushort)Math.Clamp((int)Math.Round(sample.Meters) + MapSurface.HeightOffset, 0, ushort.MaxValue);
                cover[index * 2] = (byte)Math.Round(Math.Clamp(sample.WaterShare, 0.0, 1.0) * 255.0);
            }
        });
        ushort[] numbers = CellNumberGrid.Fill(request, cancellation);
        byte[] border = BorderDistanceGrid.Compute(request, numbers, cancellation);
        byte[] numberBytes = new byte[texels * 2];
        for (int i = 0; i < texels; i++)
        {
            cover[(i * 2) + 1] = border[i];
            numberBytes[i * 2] = (byte)(numbers[i] & 0xFF);
            numberBytes[(i * 2) + 1] = (byte)(numbers[i] >> 8);
        }

        cancellation.ThrowIfCancellationRequested();
        return new MapSurface(frame, heights, cover, numberBytes, request.Cells);
    }
}
