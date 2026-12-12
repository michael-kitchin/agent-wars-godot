using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests longitude alignment, ported from the reference's <c>webMercator.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: Proves that shapes near 180 degrees stay contiguous.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WebMercatorTests
{
    /// <summary>A longitude shifts by whole turns until it is within 180 degrees of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference test, including the gap of exactly 180 degrees that stays as it is.</para>
    /// <para>When to use: Run it after a change to alignment.</para>
    /// <para>Expected outcome: The reference's values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="longitude">The longitude to shift.</param>
    /// <param name="reference">The reference longitude.</param>
    /// <param name="expected">The expected result.</param>
    [Theory]
    [InlineData(190, 0, -170)]
    [InlineData(-190, 0, 170)]
    [InlineData(180, 0, 180)]
    [InlineData(-180, 0, -180)]
    [InlineData(730, 0, 10)]
    [InlineData(-175, 170, 185)]
    public void LongitudeShiftsByWholeTurns(double longitude, double reference, double expected) =>
        Assert.Equal(expected, WebMercator.AlignLongitude(longitude, reference));

    /// <summary>The Web Mercator latitude limit is the value that maps already clamp to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second reference test.</para>
    /// <para>When to use: Run it after a change to the constant.</para>
    /// <para>Expected outcome: 85.05112877980659.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LatitudeLimitIsTheMapValue() => Assert.Equal(85.05112877980659, WebMercator.MaxAbsLatitude);

    /// <summary>A ring that straddles 180 degrees stays contiguous next to the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third reference test.</para>
    /// <para>When to use: Run it after a change to ring alignment.</para>
    /// <para>Expected outcome: Longitudes 179, 181 and 179.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RingAcrossTheMeridianStaysContiguous()
    {
        LatLng[] ring = [new(66, 179), new(67, -179), new(68, 179.5)];

        Assert.Equal([new LatLng(66, 179), new LatLng(67, 181), new LatLng(68, 179.5)], WebMercator.AlignRing(ring, -179.8, 183));
    }

    /// <summary>A ring near the reference antipode moves as a whole.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth reference test.</para>
    /// <para>When to use: Run it after a change to ring alignment.</para>
    /// <para>Expected outcome: A span under 3 degrees, and no change with no reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RingNearTheAntipodeMovesAsAWhole()
    {
        LatLng[] ring = [new(45, 2), new(46, 4), new(47, 3)];

        double[] longitudes = [.. WebMercator.AlignRing(ring, 3.1, 183).Select(point => point.Longitude)];

        Assert.True(longitudes.Max() - longitudes.Min() < 3);
        Assert.Equal(ring, WebMercator.AlignRing(ring, 3.1, null));
    }

    /// <summary>A run crossing 180 degrees stays connected and starts near the anchor.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth reference test.</para>
    /// <para>When to use: Run it after a change to run alignment.</para>
    /// <para>Expected outcome: The reference's longitudes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RunAcrossTheMeridianStaysConnected()
    {
        Assert.Equal(
            [new LatLng(66, 179), new LatLng(66, 181), new LatLng(66, 182)],
            WebMercator.AlignRun([new LatLng(66, 179), new LatLng(66, -179), new LatLng(66, -178)], null));
        Assert.Equal(
            [new LatLng(66, 181), new LatLng(66, 179)],
            WebMercator.AlignRun([new LatLng(66, -179), new LatLng(66, 179)], 183));
    }
}
