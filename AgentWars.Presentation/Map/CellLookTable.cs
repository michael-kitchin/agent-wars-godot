namespace AgentWars.Presentation.Map;

/// <summary>The bytes of the two small textures that tell the shader how each hex looks.</summary>
/// <remarks>
/// <para>Purpose: Each texture has one column for each cell number, so column 0 is the ground off the map. <c>cell_colors</c> is RGBA with three rows: the ground color, then the border color with 255 as alpha when the hex has a border, then the home line color with 255 as alpha on a home hex. <c>cell_flags</c> is RGBA with one row: 255 in red on a hex that the seat has not explored, selection in green, 255 in blue when the cell is on the map, and 255 in alpha on an explored hex out of sight.</para>
/// <para>When to use: When a map loads, and again for the flags when the selection changes.</para>
/// <para>Expected outcome: Byte arrays that upload as textures.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CellLookTable
{
    /// <summary>Encodes the colors of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: Row 0 holds the ground colors, row 1 the border colors and row 2 the home line colors, each with <paramref name="offMap"/> in column 0.</para>
    /// <para>When to use: When a map loads.</para>
    /// <para>Expected outcome: <c>(looks.Count + 1) * 12</c> bytes, row after row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="looks">The looks of the cells in cell order, so that cell number n is <c>looks[n - 1]</c>.</param>
    /// <param name="offMap">The look of the ground off the map.</param>
    public static byte[] EncodeColors(IReadOnlyList<CellLook> looks, CellLook offMap)
    {
        int width = looks.Count + 1;
        byte[] bytes = new byte[width * 12];
        for (int column = 0; column < width; column++)
        {
            CellLook look = column == 0 ? offMap : looks[column - 1];
            int ground = column * 4;
            int side = (width + column) * 4;
            (bytes[ground], bytes[ground + 1], bytes[ground + 2], bytes[ground + 3]) = (look.Ground.R, look.Ground.G, look.Ground.B, column == 0 ? (byte)0 : TerrainMaterials.CodeOf(look.Terrain));
            (bytes[side], bytes[side + 1], bytes[side + 2], bytes[side + 3]) = (look.Side.R, look.Side.G, look.Side.B, look.HasBorder ? (byte)255 : (byte)0);
            int home = ((2 * width) + column) * 4;
            (bytes[home], bytes[home + 1], bytes[home + 2], bytes[home + 3]) = (look.Home.R, look.Home.G, look.Home.B, look.HasHome ? (byte)255 : (byte)0);
        }

        return bytes;
    }

    /// <summary>Encodes the unexplored, selection and dimming flags of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: Unexplored in red, selection in green, 255 in blue on the map and dimming in alpha. Column 0 is off the map and has none of them.</para>
    /// <para>When to use: When a map loads and whenever the selection changes.</para>
    /// <para>Expected outcome: <c>(looks.Count + 1) * 4</c> bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="looks">The looks of the cells in cell order.</param>
    public static byte[] EncodeFlags(IReadOnlyList<CellLook> looks)
    {
        byte[] bytes = new byte[(looks.Count + 1) * 4];
        for (int index = 0; index < looks.Count; index++)
        {
            int at = (index + 1) * 4;
            bytes[at] = looks[index].Explored ? (byte)0 : (byte)255;
            bytes[at + 1] = looks[index].Selected ? (byte)255 : (byte)0;
            bytes[at + 2] = 255;
            bytes[at + 3] = looks[index].Dimmed ? (byte)255 : (byte)0;
        }

        return bytes;
    }
}
