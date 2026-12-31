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
        Assert.Equal(0.09, StreetSizes.LineShare);
        Assert.Equal((0.54, 1.08), (Math.Round(StreetSizes.WorldSpacingShare, 9), StreetSizes.Coarsening));
        Assert.Equal((6.0, 3.0), (StreetSizes.FullPixels, StreetSizes.GonePixels));
        Assert.Equal((RgbColor.FromHex("3A3C40"), 0.85), (StreetSizes.LineColor, StreetSizes.LineOpacity));
        Assert.Equal((RgbColor.FromHex("D9D3C6"), 0.32), (StreetSizes.TintColor, StreetSizes.TintOpacity));
        Assert.Equal(0.216, StreetSizes.BattleSpacingShare, 9);
        Assert.Equal(0.9, StreetSizes.BlockFit);
    }

    /// <summary>The widest block a square allows stands clear of the lines on every side of it.</summary>
    [Fact]
    public void TheWidestBlockNeverReachesAStreetLine() =>
        Assert.True(StreetSizes.BlockFit / 2.0 < 0.5 - (StreetSizes.LineShare / 2.0));
}
