namespace AgentWars.Presentation.Elevation;

/// <summary>One decoded 256 by 256 elevation tile.</summary>
/// <remarks>
/// <para>Purpose: Holds the heights in whole meters and the water mask of one tile of an elevation pack, in the layout that <c>elevation_tiles.py</c> writes: the low bytes of the deltas, then the high bytes, then the packed mask.</para>
/// <para>When to use: Through <see cref="ElevationPack.TileAt"/>, or <see cref="Decode"/> in tests.</para>
/// <para>Expected outcome: An immutable tile that is safe to read from many threads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ElevationTile
{
    /// <summary>Pixels along one side of a tile.</summary>
    /// <remarks>
    /// <para>Purpose: The tile grid's size, the same as the hillshade's.</para>
    /// <para>When to use: When turning a position into a pixel.</para>
    /// <para>Expected outcome: 256.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Size = 256;

    /// <summary>Pixels in a tile.</summary>
    /// <remarks>
    /// <para>Purpose: The length of each array in the payload.</para>
    /// <para>When to use: By <see cref="Decode"/>.</para>
    /// <para>Expected outcome: 65,536.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int PixelCount = Size * Size;

    /// <summary>Bytes of the packed water mask.</summary>
    /// <remarks>
    /// <para>Purpose: One bit for each pixel.</para>
    /// <para>When to use: By <see cref="Decode"/>.</para>
    /// <para>Expected outcome: 8,192.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaskLength = PixelCount / 8;

    /// <summary>Bytes of an inflated tile.</summary>
    /// <remarks>
    /// <para>Purpose: The exact length that <see cref="Decode"/> accepts.</para>
    /// <para>When to use: When building or checking a payload.</para>
    /// <para>Expected outcome: 139,264.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PayloadLength = (PixelCount * 2) + MaskLength;

    /// <summary>The heights, row by row from the north-west.</summary>
    /// <remarks>
    /// <para>Purpose: Whole meters as signed 16-bit values.</para>
    /// <para>When to use: By <see cref="HeightAt"/>.</para>
    /// <para>Expected outcome: 65,536 values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly short[] _heights;

    /// <summary>The packed water mask, highest bit first.</summary>
    /// <remarks>
    /// <para>Purpose: Tells sea and lake pixels from land.</para>
    /// <para>When to use: By <see cref="IsWaterAt"/>.</para>
    /// <para>Expected outcome: 8,192 bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly byte[] _mask;

    /// <summary>Wraps decoded arrays.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps construction private, so that every tile comes from a checked payload.</para>
    /// <para>When to use: By <see cref="Decode"/> and the ocean tile.</para>
    /// <para>Expected outcome: A tile that owns the arrays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="heights">The heights.</param>
    /// <param name="mask">The water mask.</param>
    private ElevationTile(short[] heights, byte[] mask)
    {
        _heights = heights;
        _mask = mask;
    }

    /// <summary>The one tile that is all sea at 0 meters.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for every ocean tile that a pack names but does not store.</para>
    /// <para>When to use: By <see cref="ElevationPack.TileAt"/>.</para>
    /// <para>Expected outcome: The same instance every time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ElevationTile Ocean { get; } = new(new short[PixelCount], Enumerable.Repeat((byte)0xFF, MaskLength).ToArray());

    /// <summary>Decodes an inflated tile.</summary>
    /// <remarks>
    /// <para>Purpose: Adds each delta to the height to its left, or above it in the first column, with 16-bit wrap.</para>
    /// <para>When to use: For each member read from a partition zip.</para>
    /// <para>Expected outcome: The tile.</para>
    /// </remarks>
    /// <param name="payload">The 139,264 bytes.</param>
    /// <exception cref="InvalidDataException">The payload has another length.</exception>
    public static ElevationTile Decode(ReadOnlySpan<byte> payload)
    {
        if (payload.Length != PayloadLength)
        {
            throw new InvalidDataException($"An elevation tile is {PayloadLength} bytes, not {payload.Length}.");
        }

        short[] values = new short[PixelCount];
        short columnStart = 0;
        for (int row = 0; row < Size; row++)
        {
            int start = row * Size;
            columnStart = unchecked((short)(columnStart + Delta(payload, start)));
            short value = columnStart;
            values[start] = value;
            for (int column = 1; column < Size; column++)
            {
                value = unchecked((short)(value + Delta(payload, start + column)));
                values[start + column] = value;
            }
        }

        return new ElevationTile(values, payload[(PixelCount * 2)..].ToArray());
    }

    /// <summary>Reads one delta from the two byte planes.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the low byte and the high byte.</para>
    /// <para>When to use: By <see cref="Decode"/>.</para>
    /// <para>Expected outcome: The signed 16-bit delta.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="payload">The payload.</param>
    /// <param name="index">The pixel's position in reading order.</param>
    private static short Delta(ReadOnlySpan<byte> payload, int index) => unchecked((short)(payload[index] | (payload[PixelCount + index] << 8)));

    /// <summary>Gives the height of one pixel.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the stored height. Sea is 0, a lake keeps its own height and land below sea level is negative.</para>
    /// <para>When to use: When sampling.</para>
    /// <para>Expected outcome: Whole meters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The column, from 0 to 255.</param>
    /// <param name="row">The row, from 0 to 255.</param>
    public int HeightAt(int column, int row) => _heights[(row * Size) + column];

    /// <summary>Tells whether one pixel is sea or lake.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the mask bit, 1 for water, highest bit first.</para>
    /// <para>When to use: When sampling the water share.</para>
    /// <para>Expected outcome: True for water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The column, from 0 to 255.</param>
    /// <param name="row">The row, from 0 to 255.</param>
    public bool IsWaterAt(int column, int row)
    {
        int index = (row * Size) + column;
        return (_mask[index >> 3] & (0x80 >> (index & 7))) != 0;
    }
}
