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
/// <para>Purpose: Applies the same four header checks to the metadata, land mass and naming packs.</para>
/// <para>When to use: By the loader before it uses a record.</para>
/// <para>Expected outcome: Nothing when the header is right.</para>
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
}
