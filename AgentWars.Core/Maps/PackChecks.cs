using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>What a pack's header says about itself.</summary>
/// <remarks>
/// <para>Purpose: Holds the schema, resolution and record count that the file states, and the number of records it holds.</para>
/// <para>When to use: By <see cref="PackChecks.Envelope"/>.</para>
/// <para>Expected outcome: A value to check.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Schema">The schema version in the file.</param>
/// <param name="Resolution">The resolution in the file.</param>
/// <param name="RecordCount">The record count in the file.</param>
/// <param name="Actual">The number of records that the file holds.</param>
internal readonly record struct PackHeader(string Schema, int Resolution, int RecordCount, int Actual);

/// <summary>Checks that every pack states what the loader expects.</summary>
/// <remarks>
/// <para>Purpose: Applies the same header and cell checks to the metadata, land mass, naming and origin units packs.</para>
/// <para>When to use: By the loader before it uses a record.</para>
/// <para>Expected outcome: Nothing when the pack is right.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PackChecks
{
    /// <summary>Checks one pack's header.</summary>
    /// <remarks>
    /// <para>Purpose: The schema must be exactly the expected one, the resolution must be the map's, and the record count must be above 0 and equal to the number of records.</para>
    /// <para>When to use: By the loader for each pack.</para>
    /// <para>Expected outcome: Returns when the header is right.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A check fails, with the pack's label in the message.</exception>
    /// <param name="label">The map and pack, for messages.</param>
    /// <param name="header">What the pack states.</param>
    /// <param name="expectedSchema">The schema the loader reads.</param>
    /// <param name="expectedResolution">The resolution of the map's grid.</param>
    public static void Envelope(string label, PackHeader header, string expectedSchema, int expectedResolution)
    {
        if (!string.Equals(header.Schema, expectedSchema, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"{label}: schema_version {header.Schema} is not {expectedSchema}.");
        }

        if (header.Resolution != expectedResolution)
        {
            throw new InvalidDataException($"{label}: resolution {header.Resolution} is not {expectedResolution}.");
        }

        if (header.RecordCount != header.Actual || header.Actual <= 0)
        {
            throw new InvalidDataException($"{label}: record_count {header.RecordCount} does not match the {header.Actual} records, or there are none.");
        }
    }

    /// <summary>Reads one cell of a pack without logging.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses text that is not a cell, and a cell of another grid, which would otherwise be counted under the wrong hex.</para>
    /// <para>When to use: By the loader, in its loops over records.</para>
    /// <para>Expected outcome: The cell.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The text is not a cell at the resolution.</exception>
    /// <param name="label">The map and pack, for messages.</param>
    /// <param name="text">The cell as text.</param>
    /// <param name="resolution">The resolution of the pack.</param>
    public static HexCell Cell(string label, string text, int resolution) =>
        HexCell.ParseQuietly(text) is { } cell && cell.Resolution == resolution
            ? cell
            : throw new InvalidDataException($"{label}: '{text}' is not a cell at resolution {resolution}.");

    /// <summary>Reads the cells of a pack and refuses a repeated one.</summary>
    /// <remarks>
    /// <para>Purpose: A second record for a cell would silently replace the first.</para>
    /// <para>When to use: By the loader, once for each pack whose records are looked up by cell.</para>
    /// <para>Expected outcome: The cells of the pack.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A cell is not valid, has another resolution or appears twice.</exception>
    /// <param name="label">The map and pack, for messages.</param>
    /// <param name="cells">The cells as text.</param>
    /// <param name="resolution">The resolution of the pack.</param>
    public static HashSet<HexCell> DistinctCells(string label, IEnumerable<string> cells, int resolution)
    {
        HashSet<HexCell> seen = [];
        foreach (string text in cells)
        {
            HexCell cell = Cell(label, text, resolution);
            if (!seen.Add(cell))
            {
                throw new InvalidDataException($"{label}: {cell} appears twice.");
            }
        }

        return seen;
    }
}
