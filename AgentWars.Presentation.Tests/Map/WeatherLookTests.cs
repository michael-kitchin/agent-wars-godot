using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the numbers of the weather effects against the map's sizes.</summary>
/// <remarks>
/// <para>Purpose: Clouds under the pieces, rim snow clear of the symbol, and the colors.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WeatherLookTests
{
    /// <summary>The clouds hang under the pieces and the particles fall from above them.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the heights.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Lower sheet, upper sheet, piece underside, particle column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCloudsHangUnderThePieces()
    {
        Assert.True(WeatherLook.LowerCloudHeight < WeatherLook.UpperCloudHeight);
        Assert.True(WeatherLook.UpperCloudHeight < PieceGeometry.Lift);
        Assert.True(WeatherLook.ParticleColumn > PieceGeometry.Lift);
    }

    /// <summary>Snow settles by slope, leaves a leaning panel bare and gathers at the rim of a piece.</summary>
    /// <remarks>
    /// <para>Purpose: The symbol and number stay clear and the ring is covered.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The limits are ordered around the panel's lean, the ring and the symbol.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SnowSettlesByTheSlopeAndAtTheRim()
    {
        Assert.True(WeatherLook.SnowBareUp < WeatherLook.SnowFullUp);
        Assert.Equal(WeatherLook.SnowFullUp, Math.Cos(20 * Math.PI / 180), 6);
        Assert.Equal(WeatherLook.SnowBareUp, Math.Cos(37 * Math.PI / 180), 6);
        Assert.True(WeatherLook.PanelFaceUp < WeatherLook.SnowBareUp);

        double ringInner = (PieceGeometry.RingCenter - (PieceGeometry.RingWidth / 2.0)) / PieceGeometry.Radius;
        double symbolHalf = PieceGeometry.SymbolSquare / 2.0 / PieceGeometry.Radius;
        Assert.InRange(ringInner, WeatherLook.SnowRimFrom, WeatherLook.SnowRimTo);
        Assert.True(symbolHalf < WeatherLook.SnowRimFrom);
    }

    /// <summary>A battle's snow hides less of the ground than the world map's.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's map is mostly flat ground, so full cover would turn its plains white and hide the terrain.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The battle's share is below the world map's and still hides more than half of the color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattlesSnowLetsTheTerrainShow()
    {
        Assert.Equal(0.85, WeatherLook.SnowCover);
        Assert.Equal(0.55, WeatherLook.BattleSnowCover);
        Assert.True(WeatherLook.BattleSnowCover < WeatherLook.SnowCover);
    }

    /// <summary>The colors are the words that the study's linear colors come from.</summary>
    /// <remarks>
    /// <para>Purpose: A typo would shift a whole effect.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each color equals its word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheColorsAreTheirWords()
    {
        Assert.Equal(RgbColor.FromHex("BCC8D7"), WeatherLook.SheenColor);
        Assert.Equal(RgbColor.FromHex("F1F6FC"), WeatherLook.SnowColor);
        Assert.Equal(RgbColor.FromHex("4A505D"), WeatherLook.RainCloudColor);
        Assert.Equal(RgbColor.FromHex("F7F9FD"), WeatherLook.SnowCloudColor);
        Assert.Equal(RgbColor.FromHex("E7F0FA"), WeatherLook.RainStreakColor);
    }
}
