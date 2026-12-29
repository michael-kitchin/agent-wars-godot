using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Makes surfaces of made-up heights for tests.</summary>
/// <remarks>
/// <para>Purpose: Lets ground and ray tests set exact heights, with no elevation pack and no cells unless they ask.</para>
/// <para>When to use: In tests of <see cref="DrawnGround"/>, rays and picking.</para>
/// <para>Expected outcome: A surface whose cover and cell arrays are zero.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class GroundFactory
{
    /// <summary>Makes a surface from a height function.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the stored heights from meters at each texel.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A surface on the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="meters">Gives the height in meters of a texel.</param>
    /// <param name="cells">The cells, which may be empty.</param>
    /// <param name="water">Says whether a texel is water, or null for a surface with none.</param>
    /// <param name="waterShare">The water share of a water texel, up to 255.</param>
    public static MapSurface Surface(SurfaceFrame frame, Func<int, int, double> meters, ImmutableArray<HexCell> cells = default, Func<int, int, bool>? water = null, byte waterShare = byte.MaxValue)
    {
        ushort[] heights = new ushort[frame.Columns * frame.Rows];
        for (int row = 0; row < frame.Rows; row++)
        {
            for (int column = 0; column < frame.Columns; column++)
            {
                heights[(row * frame.Columns) + column] = (ushort)Math.Round(meters(column, row) + MapSurface.HeightOffset);
            }
        }

        byte[] cover = new byte[heights.Length * 2];
        for (int index = 0; water is not null && index < heights.Length; index++)
        {
            cover[index * 2] = water(index % frame.Columns, index / frame.Columns) ? waterShare : (byte)0;
        }

        return new MapSurface(frame, heights, cover, new byte[heights.Length * 2], cells.IsDefault ? [] : cells);
    }
}
