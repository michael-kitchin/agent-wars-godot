using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>A map laid out on its frame, texel by texel.</summary>
/// <remarks>
/// <para>Purpose: Holds everything that the terrain shader reads: heights, water share, distance to a cell's border, and which cell each texel belongs to.</para>
/// <para>When to use: Build it with <see cref="SurfaceBuilder"/>, then give it to the drawn ground, the picker and the Godot textures.</para>
/// <para>Expected outcome: An immutable value. The arrays are shared, not copied.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapSurface
{
    /// <summary>The meters that are added to a height before it is stored.</summary>
    /// <remarks>
    /// <para>Purpose: A stored height is meters plus 12,000, so that the 16-bit value has no sign. The shader reads it as <c>value * 65535 - 12000</c>.</para>
    /// <para>When to use: When converting a stored height back to meters.</para>
    /// <para>Expected outcome: 12,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int HeightOffset = 12000;

    /// <summary>Creates a surface from its arrays.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the lengths, so that no accessor reads outside an array.</para>
    /// <para>When to use: By <see cref="SurfaceBuilder"/> and tests.</para>
    /// <para>Expected outcome: A surface that owns the arrays.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="heights">One 16-bit height for each texel.</param>
    /// <param name="cover">Two bytes for each texel: water share, then border distance.</param>
    /// <param name="cellNumbers">Two bytes for each texel, low byte first.</param>
    /// <param name="cells">The cells, in number order.</param>
    /// <exception cref="ArgumentException">An array has the wrong length.</exception>
    public MapSurface(SurfaceFrame frame, ReadOnlyMemory<ushort> heights, ReadOnlyMemory<byte> cover, ReadOnlyMemory<byte> cellNumbers, ImmutableArray<HexCell> cells)
    {
        int texels = frame.Columns * frame.Rows;
        if (heights.Length != texels || cover.Length != texels * 2 || cellNumbers.Length != texels * 2)
        {
            throw new ArgumentException("The surface arrays do not match the frame.");
        }

        Frame = frame;
        Heights = heights;
        Cover = cover;
        CellNumbers = cellNumbers;
        Cells = cells;
    }

    /// <summary>The frame that the arrays are laid out on.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the size and the projection.</para>
    /// <para>When to use: By everything that reads the arrays.</para>
    /// <para>Expected outcome: The frame of the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SurfaceFrame Frame { get; }

    /// <summary>The stored heights, row by row from the north-west, as meters plus <see cref="HeightOffset"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Rounded and clamped to 16 bits.</para>
    /// <para>When to use: When uploading the height texture or reading a vertex.</para>
    /// <para>Expected outcome: One value for each texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReadOnlyMemory<ushort> Heights { get; }

    /// <summary>Two bytes for each texel: the water share times 255, then the border distance.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the two-channel cover texture. The border byte is <c>min(distance in texels / 8, 1) * 255</c>.</para>
    /// <para>When to use: When uploading the cover texture.</para>
    /// <para>Expected outcome: Two bytes for each texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReadOnlyMemory<byte> Cover { get; }

    /// <summary>Two bytes for each texel, low byte first: the index in <see cref="Cells"/> plus 1.</summary>
    /// <remarks>
    /// <para>Purpose: Says which cell a texel belongs to. 0 is off the map.</para>
    /// <para>When to use: When uploading the cell number texture and when picking.</para>
    /// <para>Expected outcome: Two bytes for each texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReadOnlyMemory<byte> CellNumbers { get; }

    /// <summary>The map's cells, in the order that cell numbers follow.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a cell number into a cell.</para>
    /// <para>When to use: When reading <see cref="CellNumbers"/>.</para>
    /// <para>Expected outcome: The cells of the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Cells { get; }

    /// <summary>Gives the height of one texel in meters.</summary>
    /// <remarks>
    /// <para>Purpose: Undoes the offset.</para>
    /// <para>When to use: In tests and in the drawn ground.</para>
    /// <para>Expected outcome: Whole meters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    public int MetersAt(int column, int row) => Heights.Span[(row * Frame.Columns) + column] - HeightOffset;

    /// <summary>Gives the cell number of one texel.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the two bytes.</para>
    /// <para>When to use: In tests and the picker.</para>
    /// <para>Expected outcome: 0 off the map, otherwise the index in <see cref="Cells"/> plus 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    public int CellNumberAt(int column, int row)
    {
        int index = ((row * Frame.Columns) + column) * 2;
        ReadOnlySpan<byte> bytes = CellNumbers.Span;
        return bytes[index] | (bytes[index + 1] << 8);
    }

    /// <summary>Gives the cell of one texel.</summary>
    /// <remarks>
    /// <para>Purpose: Looks up <see cref="CellNumberAt"/> in <see cref="Cells"/>.</para>
    /// <para>When to use: When a pick or a test needs the cell.</para>
    /// <para>Expected outcome: The cell, or null off the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    public HexCell? CellAt(int column, int row)
    {
        int number = CellNumberAt(column, row);
        return number == 0 ? null : Cells[number - 1];
    }

    /// <summary>Gives the water share of one texel, from 0 to 255.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the first cover byte.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: A byte.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    public byte WaterAt(int column, int row) => Cover.Span[((row * Frame.Columns) + column) * 2];

    /// <summary>Gives the border distance of one texel, from 0 to 255.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the second cover byte: 255 is eight texels or more from the edge of the texel's cell.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: A byte.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    public byte BorderAt(int column, int row) => Cover.Span[(((row * Frame.Columns) + column) * 2) + 1];
}
