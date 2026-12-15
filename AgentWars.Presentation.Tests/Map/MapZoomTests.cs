using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the reference's zoom level worked out for the camera.</summary>
/// <remarks>
/// <para>Purpose: Every rule of what shows at which zoom reads this number, so its formula and its scale are pinned.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapZoomTests
{
    /// <summary>The world units for one meter on the global map's frame.</summary>
    private const double GlobalUnitsPerMeter = 479.0 / 40075016.6856;

    /// <summary>The global map's distance of 141.2 is the country zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the formula at the distance where the plan says national borders start on the global map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Zoom 4 within 0.01.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADistanceOf141OnTheGlobalMapIsZoomFour()
    {
        Assert.Equal(MapZoom.CountryZoom, MapZoom.Of(141.2, GlobalUnitsPerMeter), 2);
    }

    /// <summary>Halving the distance adds one level.</summary>
    /// <remarks>
    /// <para>Purpose: A zoom level doubles the map's size, as the reference's does.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The difference is 1 at every distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(20.0)]
    [InlineData(60.0)]
    [InlineData(208.0)]
    public void HalvingTheDistanceAddsOne(double distance)
    {
        Assert.Equal(1.0, MapZoom.Of(distance / 2.0, GlobalUnitsPerMeter) - MapZoom.Of(distance, GlobalUnitsPerMeter), 9);
    }
}
