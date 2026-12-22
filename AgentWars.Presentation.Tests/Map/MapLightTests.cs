using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the sun and the ambient light of the map.</summary>
/// <remarks>
/// <para>Purpose: The new light must leave flat ground looking as it did, so the palette's colors are unchanged.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapLightTests
{
    /// <summary>Flat ground gets the light it got before.</summary>
    /// <remarks>
    /// <para>Purpose: The computed ambient light must make up for the lower sun, in each channel.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each channel within 0.5 percent of the earlier value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FlatGroundKeepsItsLight()
    {
        (double r, double g, double b) = MapLight.OnFlatGround();
        (double er, double eg, double eb) = MapLight.EarlierFlatGround;
        Assert.InRange(r / er, 0.995, 1.005);
        Assert.InRange(g / eg, 0.995, 1.005);
        Assert.InRange(b / eb, 0.995, 1.005);
    }

    /// <summary>The ambient light is a plain positive color near the planned one.</summary>
    /// <remarks>
    /// <para>Purpose: A negative or large ambient value would mean the sun was set too strong.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: About (0.23, 0.30, 0.44).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAmbientLightIsNearThePlannedColor()
    {
        (double r, double g, double b) = MapLight.Ambient;
        Assert.InRange(r, 0.2, 0.26);
        Assert.InRange(g, 0.27, 0.33);
        Assert.InRange(b, 0.41, 0.47);
    }

    /// <summary>Every palette color looks the same on flat ground.</summary>
    /// <remarks>
    /// <para>Purpose: The user's decision that the palette's colors stay.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each channel of each terrain color differs by at most 1 level of 255 from what the earlier light gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryPaletteColorLooksTheSameOnFlatGround()
    {
        (double er, double eg, double eb) = MapLight.EarlierFlatGround;
        foreach (TerrainKind kind in Enum.GetValues<TerrainKind>())
        {
            RgbColor color = TerrainPalette.ColorOf(kind);
            (double r, double g, double b) = MapLight.LitOnFlatGround(color);
            double Earlier(byte channel, double light) => ColorSpace.LinearToSrgb(Math.Min(1.0, ColorSpace.SrgbToLinear(channel / 255.0) * light)) * 255.0;
            Assert.InRange(Math.Abs((r * 255.0) - Earlier(color.R, er)), 0.0, 1.0);
            Assert.InRange(Math.Abs((g * 255.0) - Earlier(color.G, eg)), 0.0, 1.0);
            Assert.InRange(Math.Abs((b * 255.0) - Earlier(color.B, eb)), 0.0, 1.0);
        }
    }

    /// <summary>The background is the classic palette's lit unexplored sea as the earlier code had it.</summary>
    /// <remarks>
    /// <para>Purpose: The sea must go on beyond the map's edge without a seam, and the earlier constant was (0.145, 0.298, 0.478).</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each channel within 2 levels of 255 of the earlier constant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBackgroundIsTheLitUnexploredSea()
    {
        (double r, double g, double b) = MapLight.LitOnFlatGround(MapPalettes.Classic.UnexploredSea);
        Assert.InRange(Math.Abs((r - 0.145) * 255.0), 0.0, 2.0);
        Assert.InRange(Math.Abs((g - 0.298) * 255.0), 0.0, 2.0);
        Assert.InRange(Math.Abs((b - 0.478) * 255.0), 0.0, 2.0);
    }
}
