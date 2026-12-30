using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>The numbers of the street grid and paved tint.</summary>
public sealed class StreetSizesTests
{
    /// <summary>The line width, fade and colors are the ones the look was approved with.</summary>
    [Fact]
    public void TheStreetNumbersAreTheApprovedOnes()
    {
        Assert.Equal(0.045, StreetSizes.WorldSpacingShare * StreetSizes.LineShare, 9);
        Assert.Equal((6.0, 3.0), (StreetSizes.FullPixels, StreetSizes.GonePixels));
        Assert.Equal((RgbColor.FromHex("3A3C40"), 0.85), (StreetSizes.LineColor, StreetSizes.LineOpacity));
        Assert.Equal((RgbColor.FromHex("D9D3C6"), 0.32), (StreetSizes.TintColor, StreetSizes.TintOpacity));
        Assert.Equal(0.2, StreetSizes.BattleSpacingShare);
    }
}
