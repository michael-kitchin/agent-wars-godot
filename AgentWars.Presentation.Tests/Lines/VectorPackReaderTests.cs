using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Lines;

namespace AgentWars.Presentation.Tests.Lines;

/// <summary>Tests the reader of the border pack.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>vectorPackDecode.test.ts</c> that the client needs: the decoding of parts, the schema and kind checks, and the four border groups. The zoom bands, the cell keys and the cells of a view are not ported, because the client reads every cell of a level and picks the level by the map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Parts decode to the golden points, bad documents are refused, and the committed pack reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class VectorPackReaderTests
{
    /// <summary>The stored size of one step used by the golden parts.</summary>
    private const double Quantum = 0.00001;

    /// <summary>The golden parts decode to the golden points.</summary>
    /// <remarks>
    /// <para>Purpose: The values of <c>vector_encoding_golden.json</c>, which the Python writer and the reference share.</para>
    /// <para>When to use: Run it after changing the decoding.</para>
    /// <para>Expected outcome: Each part decodes to its points, in latitude and longitude.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GoldenPartsDecodeToTheGoldenPoints()
    {
        Assert.Equal([new LatLng(0, 0), new LatLng(0, 1), new LatLng(1, 1)], Decode([0, 0, 0, 100000, 100000, 0]));
        Assert.Equal([new LatLng(20, 10), new LatLng(20, 11)], Decode([2000000, 1000000, 0, 100000]));
        Assert.Equal([new LatLng(0, -0.00001), new LatLng(1, -0.00001)], Decode([0, -1, 100000, 0]));
    }

    /// <summary>A part that is too short or odd gives no points.</summary>
    /// <remarks>
    /// <para>Purpose: <c>decodePart</c> returns an empty list for fewer than four values or an odd count.</para>
    /// <para>When to use: Run it after changing the decoding.</para>
    /// <para>Expected outcome: Empty results.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadPartGivesNoPoints()
    {
        Assert.Empty(Decode([1, 2]));
        Assert.Empty(Decode([1, 2, 3]));
        Assert.Empty(Decode([1, 2, 3, 4, 5]));
    }

    /// <summary>A missing group is empty and an unknown group is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference's test: the four groups are listed in order, the disputed ones with no levels when the document leaves them out, and an id that is none of the four fails and names <c>id</c>.</para>
    /// <para>When to use: Run it after changing the reader.</para>
    /// <para>Expected outcome: Four groups in order, and an error for the unknown one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingGroupIsEmptyAndAnUnknownGroupIsRefused()
    {
        BorderPack pack = VectorPackReader.Parse("""{"schema_version":"1.0.0","kind":"admin_borders","quantum_deg":0.00001,"groups":[{"id":"country","lods":[]},{"id":"state","lods":[]}]}""");

        Assert.Equal(["country", "country_disputed", "state", "state_disputed"], pack.Groups.Select(group => group.Id));
        Assert.Empty(pack.Groups[1].Lods);
        Assert.Empty(pack.Groups[3].Lods);
        InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
            VectorPackReader.Parse("""{"schema_version":"1.0.0","kind":"admin_borders","quantum_deg":0.00001,"groups":[{"id":"coast","lods":[]}]}"""));
        Assert.Contains("id", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A document of the wrong schema or kind is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference's test for the coastline pack, applied to the border pack, which the client reads: the error names <c>schema_version</c> or <c>kind</c>.</para>
    /// <para>When to use: Run it after changing the checks.</para>
    /// <para>Expected outcome: Two errors with the field's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWrongSchemaOrKindIsRefused()
    {
        InvalidDataException schema = Assert.Throws<InvalidDataException>(() =>
            VectorPackReader.Parse("""{"schema_version":"2.0.0","kind":"admin_borders","quantum_deg":0.00001,"groups":[]}"""));
        InvalidDataException kind = Assert.Throws<InvalidDataException>(() =>
            VectorPackReader.Parse("""{"schema_version":"1.0.0","kind":"map_labels","quantum_deg":0.00001,"groups":[]}"""));

        Assert.Contains("schema_version", schema.Message, StringComparison.Ordinal);
        Assert.Contains("kind", kind.Message, StringComparison.Ordinal);
    }

    /// <summary>The committed pack reads with its four groups and their levels.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the reader on the real file: country and state have two levels each, and the disputed state group has levels with no lines.</para>
    /// <para>When to use: Run it after the pack changes.</para>
    /// <para>Expected outcome: The planned levels and line counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCommittedPackReads()
    {
        BorderPack pack = VectorPackReader.Read(Path.Combine(PackFolder.Root(), "basemap", "vectors", "admin_borders.json.zip"));

        Assert.Equal([2, 2, 2, 2], pack.Groups.Select(group => group.Lods.Length));
        Assert.Equal([4, 7], pack.Groups[0].Lods.Select(lod => (int)lod.MinZoom));
        Assert.Equal([0, 9], pack.Groups[2].Lods.Select(lod => (int)lod.MinZoom));
        Assert.True(pack.Groups[0].Lods[1].Lines.Length > 5000);
        Assert.Empty(pack.Groups[3].Lods[1].Lines);
    }

    /// <summary>Decodes one part at the golden quantum.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests above.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: The decoded points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The stored values.</param>
    private static ImmutableArray<LatLng> Decode(long[] part) => VectorPackReader.DecodePart(part, Quantum);
}
