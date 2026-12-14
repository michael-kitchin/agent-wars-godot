using AgentWars.Presentation.Surface;
using Xunit;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests of the scale lines.</summary>
/// <remarks>
/// <para>Purpose: The scale must give the round distances that the reference's control gives.</para>
/// <para>When to use: Runs with the tests.</para>
/// <para>Expected outcome: Pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ScaleBarsTests
{
    /// <summary>Two thousand meters per hundred pixels give a 2 km line at full width and a 1 mi line.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the kilometer and mile branches.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: "2 km" over "1 mi", with the mile shorter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KilometersOverMiles()
    {
        ScaleBar bar = ScaleBars.Of(20.0);

        Assert.Equal("2 km", bar.MetricText);
        Assert.Equal(100, bar.MetricWidth);
        Assert.Equal("1 mi", bar.ImperialText);
        Assert.Equal(80, bar.ImperialWidth);
    }

    /// <summary>A small distance per pixel gives meters over feet.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the meter and foot branches.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: "50 m" over "100 ft".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MetersOverFeet()
    {
        ScaleBar bar = ScaleBars.Of(0.5);

        Assert.Equal("50 m", bar.MetricText);
        Assert.Equal(100, bar.MetricWidth);
        Assert.Equal("100 ft", bar.ImperialText);
        Assert.Equal(61, bar.ImperialWidth);
    }

    /// <summary>A bad value gives an empty bar.</summary>
    /// <remarks>
    /// <para>Purpose: The scale must not throw before the camera has a size.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Empty texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void BadValuesGiveAnEmptyBar(double metersPerPixel) => Assert.Equal(0, ScaleBars.Of(metersPerPixel).MetricWidth);
}
