using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the zoom measure of the weather effects.</summary>
/// <remarks>
/// <para>Purpose: The strengths at the marked zooms, and that nothing pops.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WeatherZoomTests
{
    /// <summary>The aspect of the tests.</summary>
    private const double Aspect = 16.0 / 9.0;

    /// <summary>Gives the camera distance at which a count of hexes fits across.</summary>
    /// <param name="hexes">The hexes across.</param>
    private static double At(double hexes) => hexes / WeatherZoom.HexesAcross(1.0, Aspect);

    /// <summary>The strengths at whole-map zoom, a middle zoom and seven hexes follow the table.</summary>
    /// <remarks>
    /// <para>Purpose: The ground stays strong far away, the clouds thin out and nothing moves.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 75% and 15% at the widest view, about 87% and 55% at the middle, and full at seven hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStrengthsFollowTheTable()
    {
        double widest = WeatherZoom.Closeness(At(20), At(20), Aspect);
        double middle = WeatherZoom.Closeness(At(Math.Sqrt(20 * 7)), At(20), Aspect);
        double near = WeatherZoom.Closeness(At(7), At(20), Aspect);

        Assert.Equal((0.0, 0.75, 0.15, 0.0), (widest, WeatherZoom.GroundStrength(widest), WeatherZoom.CloudStrength(widest), WeatherZoom.MotionStrength(widest)));
        Assert.Equal(0.5, middle, 9);
        Assert.Equal(0.875, WeatherZoom.GroundStrength(middle), 9);
        Assert.Equal(0.575, WeatherZoom.CloudStrength(middle), 9);
        Assert.Equal(1.0, near, 9);
        Assert.Equal(1.0, WeatherZoom.MotionStrength(near), 9);
        Assert.Equal(1.0, WeatherZoom.Closeness(At(3), At(20), Aspect));
    }

    /// <summary>With twenty hexes at the widest view, motion starts near eight and is full at seven.</summary>
    /// <remarks>
    /// <para>Purpose: Motion is for the closest views only.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: None at 8.2 hexes, some at 7.8 and all at 7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MotionStartsNearEightHexes()
    {
        Assert.Equal(0.0, WeatherZoom.MotionStrength(WeatherZoom.Closeness(At(8.2), At(20), Aspect)));
        Assert.InRange(WeatherZoom.MotionStrength(WeatherZoom.Closeness(At(7.8), At(20), Aspect)), 0.01, 0.99);
        Assert.Equal(1.0, WeatherZoom.MotionStrength(WeatherZoom.Closeness(At(7), At(20), Aspect)), 9);
    }

    /// <summary>Rain, snow and rubble smoke start a little wider than the shimmer, and both are full at seven hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The falling weather shows from a slightly wider zoom than the other moving effects.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: At 8.2 hexes there is falling weather and no shimmer, none at 10 and all at 7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FallingWeatherStartsWiderThanMotion()
    {
        double at82 = WeatherZoom.Closeness(At(8.2), At(20), Aspect);
        Assert.Equal(0.0, WeatherZoom.MotionStrength(at82));
        Assert.InRange(WeatherZoom.FallStrength(at82), 0.01, 0.99);
        Assert.Equal(0.0, WeatherZoom.FallStrength(WeatherZoom.Closeness(At(10), At(20), Aspect)));
        Assert.Equal(1.0, WeatherZoom.FallStrength(WeatherZoom.Closeness(At(7), At(20), Aspect)), 9);
    }

    /// <summary>A map whose widest view shows seven hexes or fewer is at full strength everywhere.</summary>
    /// <remarks>
    /// <para>Purpose: The formula would not work there.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 1 at every zoom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASmallMapIsAtFullStrength()
    {
        Assert.Equal(1.0, WeatherZoom.Closeness(At(7), At(7), Aspect));
        Assert.Equal(1.0, WeatherZoom.Closeness(At(2), At(5), Aspect));
    }

    /// <summary>The strengths change smoothly as the camera zooms.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing pops in or out.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No large step between a hundred distances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStrengthsChangeSmoothly()
    {
        double[] closeness = [.. Enumerable.Range(0, 101).Select(step => WeatherZoom.Closeness(At(20 - (0.13 * step)), At(20), Aspect))];

        Assert.All(closeness.Zip(closeness.Skip(1)), pair =>
        {
            Assert.InRange(WeatherZoom.CloudStrength(pair.Second) - WeatherZoom.CloudStrength(pair.First), 0.0, 0.03);
            Assert.InRange(WeatherZoom.MotionStrength(pair.Second) - WeatherZoom.MotionStrength(pair.First), 0.0, 0.2);
            Assert.InRange(WeatherZoom.FallStrength(pair.Second) - WeatherZoom.FallStrength(pair.First), 0.0, 0.15);
        });
    }
}
