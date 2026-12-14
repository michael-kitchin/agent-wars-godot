using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Style;

/// <summary>Tests the seat colors against the style guide.</summary>
/// <remarks>
/// <para>Purpose: The six seats and Neutral must keep the guide's values and stay distinct.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatPalettesTests
{
    /// <summary>The six seats have six different map colors, and the guide's values.</summary>
    /// <remarks>
    /// <para>Purpose: Two seats that share a color could not be told apart on the map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Distinct colors, with the guide's first and last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsHaveSixDistinctColors()
    {
        Assert.Equal(6, SeatPalettes.Seats.Select(colors => colors.Map).Distinct().Count());
        Assert.Equal(RgbColor.FromHex("115E59"), SeatPalettes.Of(new SeatId(1)).Map);
        Assert.Equal(RgbColor.FromHex("FDE08A"), SeatPalettes.Of(new SeatId(6)).Text);
    }

    /// <summary>Neutral has colors of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Units that nobody plays must not take a seat's color.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Neutral's gray.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralHasItsOwnColors() =>
        Assert.Equal(RgbColor.FromHex("141414"), SeatPalettes.Of(Owner.Neutral).Map);

    /// <summary>The chrome colors are the guide's.</summary>
    /// <remarks>
    /// <para>Purpose: A typo in a hex value would show in every panel.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The panel and selection values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChromeColorsAreTheGuides() =>
        Assert.Equal([RgbColor.FromHex("1B2838"), RgbColor.FromHex("F2C14E")], [ChromeColors.Panel, ChromeColors.Selection]);
}
