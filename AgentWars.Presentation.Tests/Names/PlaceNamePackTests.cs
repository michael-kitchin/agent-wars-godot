using System.Text.Json;
using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the reading of the name pack, ported from the reference's <c>mapLabelPack.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: A strait flag is optional, a river is not a name, and the bounds come from the anchors.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaceNamePackTests
{
    /// <summary>Builds the text of a document.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>document</c>.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: JSON of schema 1.0.0 and kind map_labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="features">The features as anonymous records.</param>
    private static string Document(params object[] features) => JsonSerializer.Serialize(new Dictionary<string, object> { ["schema_version"] = "1.0.0", ["kind"] = "map_labels", ["features"] = features });

    /// <summary>Builds one stored feature with a single anchor.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>feature</c>.</para>
    /// <para>When to use: By each case.</para>
    /// <para>Expected outcome: A feature whose anchors are one triple at the origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind word.</param>
    /// <param name="narrow">The narrow flag, or null to leave the field out.</param>
    private static Dictionary<string, object> Stored(string kind, bool? narrow = null)
    {
        var feature = new Dictionary<string, object> { ["id"] = "id", ["kind"] = kind, ["name"] = "Name", ["rank"] = 0, ["min_zoom"] = 0, ["anchors"] = new[] { new[] { 0.0, 0.0, 1.0 } } };
        if (narrow is not null)
        {
            feature["narrow"] = narrow.Value;
        }

        return feature;
    }

    /// <summary>The narrow flag is kept when true and a record without the field is not narrow</summary>
    /// <remarks>
    /// <para>Purpose: Old documents have no narrow field, and a missing field must not reject them</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A major water record with narrow true is narrow, and a state without the field is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadsTheNarrowFlagOnlyWhenItIsTrue()
    {
        Assert.True(PlaceNamePack.Parse(Document(Stored("major_water", true))).Features[0].Narrow);
        Assert.False(PlaceNamePack.Parse(Document(Stored("state"))).Features[0].Narrow);
    }

    /// <summary>A river kind rejects the document</summary>
    /// <remarks>
    /// <para>Purpose: A river must not become a name</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The error names the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RejectsARiverKind()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => PlaceNamePack.Parse(Document(Stored("river"))));
        Assert.Contains("kind", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A city kind is rejected</summary>
    /// <remarks>
    /// <para>Purpose: Cities are drawn from the cell names, not from the pack</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The error names the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RejectsACityKind()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => PlaceNamePack.Parse(Document(Stored("city"))));
        Assert.Contains("kind", error.Message, StringComparison.Ordinal);
    }

    /// <summary>The bounds are the box of the anchors</summary>
    /// <remarks>
    /// <para>Purpose: The names look only at features whose box meets the view</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: West, south, east and north are the smallest and largest of the anchors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TakesTheBoundsFromTheAnchors()
    {
        Dictionary<string, object> feature = Stored("state");
        feature["anchors"] = new[] { new[] { 10.0, 20.0, 5.0 }, new[] { -4.0, 30.0, 6.0 } };
        PlaceNameFeature read = PlaceNamePack.Parse(Document(feature)).Features[0];
        Assert.Equal(new PlaceNameBounds(20.0, -4.0, 30.0, 10.0), read.Bounds);
        Assert.Equal(6.0, read.LargestRadiusMeters);
    }

    /// <summary>A wrong schema or an empty anchor list is refused</summary>
    /// <remarks>
    /// <para>Purpose: A pack that this client cannot read must fail loudly</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each bad document throws an invalid data error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RefusesABadSchemaAndAFeatureWithoutAnchors()
    {
        Assert.Throws<InvalidDataException>(() => PlaceNamePack.Parse("""{"schema_version":"2.0.0","kind":"map_labels","features":[]}"""));
        Assert.Throws<InvalidDataException>(() => PlaceNamePack.Parse("""{"schema_version":"1.0.0","kind":"admin_borders","features":[]}"""));
        Dictionary<string, object> empty = Stored("state");
        empty["anchors"] = Array.Empty<double[]>();
        Assert.Throws<InvalidDataException>(() => PlaceNamePack.Parse(Document(empty)));
    }

    /// <summary>The committed pack reads whole</summary>
    /// <remarks>
    /// <para>Purpose: The names of the map come from this file</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 7 continents, 258 countries, 4557 states, 7 oceans, 83 large seas and 493 small waters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadsTheCommittedPack()
    {
        PlaceNamePack pack = PlaceNamePack.Read(Path.Combine(RepositoryRoot(), "data", "generated", "basemap", "vectors", "map_labels.json.zip"));
        Dictionary<PlaceNameKind, int> counts = pack.Features.GroupBy(feature => feature.Kind).ToDictionary(group => group.Key, group => group.Count());
        Assert.Equal(7, counts[PlaceNameKind.Continent]);
        Assert.Equal(258, counts[PlaceNameKind.Country]);
        Assert.Equal(4557, counts[PlaceNameKind.State]);
        Assert.Equal(7, counts[PlaceNameKind.Ocean]);
        Assert.Equal(83, counts[PlaceNameKind.MajorWater]);
        Assert.Equal(493, counts[PlaceNameKind.MinorWater]);
    }

    /// <summary>Finds the repository's root folder.</summary>
    /// <remarks>
    /// <para>Purpose: The committed pack is read in place, as the map pack tests do.</para>
    /// <para>When to use: By <see cref="ReadsTheCommittedPack"/>.</para>
    /// <para>Expected outcome: The folder that holds <c>AgentWars.slnx</c>.</para>
    /// <para>Exceptions: <see cref="DirectoryNotFoundException"/> when the tests run outside the repository.</para>
    /// </remarks>
    private static string RepositoryRoot()
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "AgentWars.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }

        return folder ?? throw new DirectoryNotFoundException("AgentWars.slnx was not found above the test folder.");
    }
}
