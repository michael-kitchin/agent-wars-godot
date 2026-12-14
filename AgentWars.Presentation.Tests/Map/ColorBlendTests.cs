using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests how colors are blended and compared the way the engine draws them.</summary>
/// <remarks>
/// <para>Purpose: The contrast rules of the lines are only as good as the blend under them, so it is checked against what the engine drew.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Blends and distances match the known values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ColorBlendTests
{
    /// <summary>White at 0.15 over a dark ground gives what the engine drew.</summary>
    /// <remarks>
    /// <para>Purpose: A quad at 0.15 opacity over 1B1E23 was drawn as 6F7071, which is a mix in linear light. A mix of the bytes would give 3A3D41.</para>
    /// <para>When to use: Run it after changing the blend.</para>
    /// <para>Expected outcome: Each channel within 2 levels of the drawn one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhiteAtLowOpacityIsBlendedInLinearLight()
    {
        RgbColor blended = ColorBlend.Over(RgbColor.FromHex("1B1E23"), RgbColor.FromHex("FFFFFF"), 0.15);
        RgbColor drawn = RgbColor.FromHex("6F7071");

        Assert.InRange(blended.R, drawn.R - 2, drawn.R + 2);
        Assert.InRange(blended.G, drawn.G - 2, drawn.G + 2);
        Assert.InRange(blended.B, drawn.B - 2, drawn.B + 2);
    }

    /// <summary>The ends of the opacity range give the ground and the mark.</summary>
    /// <remarks>
    /// <para>Purpose: Zero is invisible and one is opaque.</para>
    /// <para>When to use: Run it after changing the blend.</para>
    /// <para>Expected outcome: The ground at 0 and the mark at 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZeroOpacityKeepsTheGroundAndOneTakesTheMark()
    {
        RgbColor ground = RgbColor.FromHex("4C8A43");
        RgbColor mark = RgbColor.FromHex("FFF6DC");

        Assert.Equal(ground, ColorBlend.Over(ground, mark, 0.0));
        Assert.Equal(mark, ColorBlend.Over(ground, mark, 1.0));
    }

    /// <summary>Two known color distances come out as published.</summary>
    /// <remarks>
    /// <para>Purpose: Black and white are 100 apart in CIE76, and equal colors are 0 apart.</para>
    /// <para>When to use: Run it after changing the distance.</para>
    /// <para>Expected outcome: 100 within 0.1, and 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ColorDistancesMatchKnownValues()
    {
        var black = new RgbColor(0, 0, 0);
        var white = new RgbColor(255, 255, 255);

        Assert.InRange(ColorBlend.Distance(black, white), 99.9, 100.1);
        Assert.Equal(0.0, ColorBlend.Distance(white, white), 6);
        Assert.Equal(ColorBlend.Distance(black, white), ColorBlend.Distance(white, black), 6);
    }
}
