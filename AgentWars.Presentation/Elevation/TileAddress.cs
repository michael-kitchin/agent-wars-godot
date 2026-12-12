namespace AgentWars.Presentation.Elevation;

/// <summary>The address of one tile on the XYZ grid.</summary>
/// <remarks>
/// <para>Purpose: Names a tile by zoom, column and row, as the packs do, and finds the partition zip that holds it.</para>
/// <para>When to use: When asking a pack for a tile.</para>
/// <para>Expected outcome: A value that compares by its three numbers. Its text is <c>z/x/y</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Zoom">The zoom.</param>
/// <param name="Column">The column from the west.</param>
/// <param name="Row">The row from the north.</param>
public readonly record struct TileAddress(int Zoom, int Column, int Row)
{
    /// <summary>Zooms 0 through 5 share the single world partition.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>GLOBAL_LOW_PARTITION_ZOOM</c>.</para>
    /// <para>When to use: By <see cref="PartitionKey"/>.</para>
    /// <para>Expected outcome: 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int LowPartitionZoom = 0;

    /// <summary>Zooms 6 and 7 are split on the zoom 3 grid.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>GLOBAL_HIGH_PARTITION_ZOOM</c>.</para>
    /// <para>When to use: By <see cref="PartitionKey"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int HighPartitionZoom = 3;

    /// <summary>Zooms 8 and 9 are split on the zoom 5 grid.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>REGIONAL_PARTITION_ZOOM</c>.</para>
    /// <para>When to use: By <see cref="PartitionKey"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RegionalPartitionZoom = 5;

    /// <summary>Gives the name of the partition zip that holds this tile.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>ancestor_key</c> in <c>tile_partitions.py</c>: <c>z{partition zoom}_x{x &gt;&gt; shift}_y{y &gt;&gt; shift}</c>.</para>
    /// <para>When to use: To find the zip for a tile.</para>
    /// <para>Expected outcome: For example <c>z3_x3_y2</c> for tile 6/30/19.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The zoom is outside 0 to 9, or an index is negative.</exception>
    public string PartitionKey()
    {
        if (Column < 0 || Row < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Column), "Tile indexes must not be negative.");
        }

        int partitionZoom = Zoom switch
        {
            >= 0 and <= 5 => LowPartitionZoom,
            6 or 7 => HighPartitionZoom,
            8 or 9 => RegionalPartitionZoom,
            _ => throw new ArgumentOutOfRangeException(nameof(Zoom), $"Zoom {Zoom} is outside the packed range."),
        };
        int shift = Zoom - partitionZoom;
        return $"z{partitionZoom}_x{Column >> shift}_y{Row >> shift}";
    }

    /// <summary>Gives the text form <c>z/x/y</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The name used in manifests and as the zip member name.</para>
    /// <para>When to use: When looking a tile up in a manifest list.</para>
    /// <para>Expected outcome: Digits and slashes, with invariant formatting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override string ToString() => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Zoom}/{Column}/{Row}");

    /// <summary>Reads the text form <c>z/x/y</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a manifest entry into an address.</para>
    /// <para>When to use: When reading the tile lists.</para>
    /// <para>Expected outcome: The address.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <exception cref="InvalidDataException">The text is not three whole numbers.</exception>
    public static TileAddress Parse(string text)
    {
        string[] parts = text.Split('/');
        if (parts.Length != 3
            || !int.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int zoom)
            || !int.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int column)
            || !int.TryParse(parts[2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int row))
        {
            throw new InvalidDataException($"'{text}' is not a tile name like 6/31/20.");
        }

        return new TileAddress(zoom, column, row);
    }
}
