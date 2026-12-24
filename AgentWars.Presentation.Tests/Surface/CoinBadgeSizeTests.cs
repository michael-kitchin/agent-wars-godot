using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the size of a coin's count badge.</summary>
/// <remarks>
/// <para>Purpose: The badge keeps Electron's ratio between two limits, and its label's pixel size must cover the wanted screen pixels.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CoinBadgeSizeTests
{
    /// <summary>The clamp holds at both ends.</summary>
    /// <remarks>
    /// <para>Purpose: A tiny coin still gets a 13 px badge, and a huge one gets at most 20 px.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 13 and 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBadgeIsHeldBetweenTheLimits()
    {
        Assert.Equal(13.0, CoinBadgeSize.Pixels(5.0));
        Assert.Equal(20.0, CoinBadgeSize.Pixels(400.0));
    }

    /// <summary>Between the limits the badge follows Electron's ratio.</summary>
    /// <remarks>
    /// <para>Purpose: 13 px on a 36 px marker.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A 36 px coin gives 13 px and a 72 px coin 26 px, held to 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BetweenTheLimitsTheRatioHolds()
    {
        Assert.Equal(13.0, CoinBadgeSize.Pixels(36.0), 9);
        Assert.Equal(16.25, CoinBadgeSize.Pixels(45.0), 9);
        Assert.Equal(20.0, CoinBadgeSize.Pixels(72.0));
    }

    /// <summary>A coin's screen size follows the field of view.</summary>
    /// <remarks>
    /// <para>Purpose: A coin of 6 world units at distance d on a 1,080 px viewport.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The hand-worked value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CoinPixelsMatchesAHandWorkedDistance()
    {
        double expected = 4.0 * 1080.0 / (2.0 * 100.0 * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0));
        Assert.Equal(expected, CoinBadgeSize.CoinPixels(100.0, 1080.0), 9);
        Assert.True(CoinBadgeSize.CoinPixels(50.0, 1080.0) > CoinBadgeSize.CoinPixels(100.0, 1080.0));
    }

    /// <summary>The label's pixel size agrees with the names' for the same font.</summary>
    /// <remarks>
    /// <para>Purpose: The names solve the same sum, so a 13 px badge in a 26 px font must equal their pixel size.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LabelPixelSizeAgreesWithTheNames()
    {
        Assert.Equal(NameTextSize.PixelSize(CameraPose.FieldOfViewDegrees, 900.0), CoinBadgeSize.LabelPixelSize(13.0, 26, 900.0), 12);
    }

    /// <summary>The step changes only at whole pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The labels are written only when the step changes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal steps within one pixel and a rise at the next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStepIsWholePixels()
    {
        Assert.Equal(CoinBadgeSize.Step(50.4), CoinBadgeSize.Step(50.5));
        Assert.Equal(18, CoinBadgeSize.Step(50.0));
        Assert.Equal(19, CoinBadgeSize.Step(52.0));
        Assert.Equal(13, CoinBadgeSize.Step(1.0));
        Assert.Equal(20, CoinBadgeSize.Step(1000.0));
    }
}
