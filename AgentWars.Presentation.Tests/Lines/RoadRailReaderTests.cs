using AgentWars.Core.Geometry;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Lines;

/// <summary>Tests the reader of the road and railway packs.</summary>
/// <remarks>
/// <para>Purpose: Ports every case of the reference's <c>terrainRoadRailVectorsLoad.test.ts</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Valid rows are kept, bad rows are dropped, and a bad envelope is refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RoadRailReaderTests
{
    /// <summary>Valid rows are kept with their kind and points.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>testParseValidRows</c>.</para>
    /// <para>When to use: Run it after changing the reader.</para>
    /// <para>Expected outcome: A road and a railway, with their points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ValidRowsAreKept()
    {
        var rows = RoadRailReader.Parse("""{"schema_version":"0.1.0","rows":[{"kind":"road","points":[[46.2,6.1],[46.3,6.2]]},{"kind":"rail","points":[[46.4,6.3],[46.5,6.4],[46.6,6.5]]}]}""");

        Assert.Equal(2, rows.Length);
        Assert.Equal(GroundLineKind.Road, rows[0].Kind);
        Assert.Equal(GroundLineKind.Railway, rows[1].Kind);
        Assert.Equal(new LatLng(46.2, 6.1), rows[0].Points[0]);
        Assert.Equal(3, rows[1].Points.Length);
    }

    /// <summary>Invalid rows are skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>testSkipsInvalidRows</c>: one point, a latitude of 200 and an unknown kind are dropped, and the one good row stays.</para>
    /// <para>When to use: Run it after changing the reader.</para>
    /// <para>Expected outcome: One railway.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InvalidRowsAreSkipped()
    {
        var rows = RoadRailReader.Parse("""{"rows":[{"kind":"road","points":[[46.2,6.1]]},{"kind":"road","points":[[200,6.1],[46.3,6.2]]},{"kind":"river","points":[[46.2,6.1],[46.3,6.2]]},{"kind":"rail","points":[[46.2,6.1],[46.3,6.2]]}]}""");

        Assert.Single(rows);
        Assert.Equal(GroundLineKind.Railway, rows[0].Kind);
    }

    /// <summary>A bad envelope is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>testThrowsOnInvalidEnvelope</c>: an unsupported schema and a missing <c>rows</c> array both fail.</para>
    /// <para>When to use: Run it after changing the reader.</para>
    /// <para>Expected outcome: Two <see cref="InvalidDataException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadEnvelopeIsRefused()
    {
        Assert.Throws<InvalidDataException>(() => RoadRailReader.Parse("""{"schema_version":"x","rows":[]}"""));
        Assert.Throws<InvalidDataException>(() => RoadRailReader.Parse("""{"schema_version":"0.1.0"}"""));
        Assert.Throws<InvalidDataException>(() => RoadRailReader.Parse("[1,2]"));
    }
}
