using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Checks the catalog of map palettes.</summary>
/// <remarks>
/// <para>Purpose: Every palette must be found by its name, have a value for every kind that the map reads, and keep its name to itself.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapPalettesTests
{
    /// <summary>Each palette is found by its name, in any case, and an unknown word is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The <c>palette=</c> launch option reads names through this lookup.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The palette for each name and its upper case, and false for a word that is no palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TryFindFindsEveryNameIgnoringCaseAndRefusesAnUnknownWord()
    {
        foreach (MapPalette palette in MapPalettes.All)
        {
            Assert.True(MapPalettes.TryFind(palette.Name, out MapPalette found));
            Assert.Same(palette, found);
            Assert.True(MapPalettes.TryFind(palette.Name.ToUpperInvariant(), out found));
            Assert.Same(palette, found);
        }

        Assert.False(MapPalettes.TryFind("chartreuse", out _));
        Assert.False(MapPalettes.TryFind(null, out _));
        Assert.False(MapPalettes.TryFind(string.Empty, out _));
    }

    /// <summary>Names are unique and the first palette is the current one.</summary>
    /// <remarks>
    /// <para>Purpose: A name must pick exactly one palette, and the default must come first.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No repeated name, the default first, and the default is "fewer", and a purpose for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesAreUniqueAndTheDefaultPaletteIsFirst()
    {
        Assert.Equal(MapPalettes.All.Length, MapPalettes.All.Select(palette => palette.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Same(MapPalettes.Default, MapPalettes.All[0]);
        Assert.Equal("fewer", MapPalettes.Default.Name);
        Assert.Contains(MapPalettes.Classic, MapPalettes.All);
        Assert.All(MapPalettes.All, palette => Assert.False(string.IsNullOrWhiteSpace(palette.Purpose)));
    }

    /// <summary>Every palette has a value for every kind of terrain, line and hint.</summary>
    /// <remarks>
    /// <para>Purpose: A palette with a missing kind would throw while a map draws.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every lookup answers, and a strength lies between 0 and 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The palette's name.</param>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void EveryKindHasAValue(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);

        foreach (TerrainKind kind in Enum.GetValues<TerrainKind>())
        {
            _ = palette.ColorOf(kind);
            Assert.InRange(palette.StrengthOf(kind), 0.0, 1.0);
        }

        foreach (GroundLineKind kind in Enum.GetValues<GroundLineKind>())
        {
            Assert.NotNull(palette.LineOf(kind));
        }

        foreach (HintKind kind in Enum.GetValues<HintKind>())
        {
            _ = palette.HintOf(kind);
        }

        Assert.InRange(palette.GridOpacity, 0.0, 1.0);
        Assert.InRange(palette.GridOpacityUnexplored, 0.0, 1.0);
        Assert.InRange(palette.HazeNear, 0.0, palette.HazeFar);
    }

    /// <summary>Rubble has the one color on every palette, and it is the color of the rubble disk.</summary>
    /// <remarks>
    /// <para>Purpose: The pieces of rubble and the disk of a lost city are the same brown on every palette.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The hint color of rubble is <see cref="MapColors.Rubble"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The palette's name.</param>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void RubbleIsTheSameBrownOnEveryPalette(string name) =>
        Assert.Equal(MapColors.Rubble, PaletteTheory.Of(name).HintOf(HintKind.Rubble));

    /// <summary>Rubble is the earlier brown a quarter of the way toward white.</summary>
    /// <remarks>
    /// <para>Purpose: The heaps and the disks are drawn a quarter lighter.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: <c>#907466</c>, which is the rule applied to <c>#6B4533</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleIsAQuarterLighter()
    {
        static byte Lighter(int channel) => (byte)Math.Round(channel + (0.25 * (255 - channel)), MidpointRounding.AwayFromZero);
        Assert.Equal(new RgbColor(Lighter(0x6B), Lighter(0x45), Lighter(0x33)), MapColors.Rubble);
        Assert.Equal(RgbColor.FromHex("907466"), MapColors.Rubble);
    }

    /// <summary>The Map palette list calls the default palette "Default" and the others by name.</summary>
    [Fact]
    public void TheListCallsTheDefaultPaletteDefault()
    {
        Assert.Equal("Default", MapPalettes.ShownName(MapPalettes.Default));
        Assert.Equal("Classic", MapPalettes.ShownName(MapPalettes.Classic));
        Assert.Equal("Night", MapPalettes.ShownName(MapPalettes.Night));
        Assert.Single(MapPalettes.All, palette => MapPalettes.ShownName(palette) == "Default");
    }

    /// <summary>Every palette's dunes are a somewhat darker tone of its desert's sand.</summary>
    /// <remarks>
    /// <para>Purpose: A dune of another hue, or a dull one, reads as a grey shape on the desert and not as part of it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A hue within 8 degrees of the desert ground's, at least 0.55 of its saturation, and a lightness 0.06 to 0.25 below it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The palette.</param>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void TheDunesAreADarkerToneOfTheDesert(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);

        (double sandHue, double sandSaturation, double sandLightness) = Hsl(palette.ColorOf(TerrainKind.Desert));
        (double hue, double saturation, double lightness) = Hsl(palette.HintOf(HintKind.Dune));

        Assert.InRange(Math.Abs(hue - sandHue), 0.0, 8.0);
        Assert.InRange(saturation / sandSaturation, 0.55, double.MaxValue);
        Assert.InRange(sandLightness - lightness, 0.06, 0.25);
    }

    /// <summary>Gives a color's hue in degrees and its saturation and lightness from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: The measures of the dune rule.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The HSL values, with a hue of 0 for a grey.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    private static (double Hue, double Saturation, double Lightness) Hsl(RgbColor color)
    {
        double red = color.R / 255.0;
        double green = color.G / 255.0;
        double blue = color.B / 255.0;
        double high = Math.Max(red, Math.Max(green, blue));
        double low = Math.Min(red, Math.Min(green, blue));
        double span = high - low;
        double lightness = (high + low) / 2.0;
        if (span == 0.0)
        {
            return (0.0, 0.0, lightness);
        }

        double sixths = high == red ? (green - blue) / span : high == green ? ((blue - red) / span) + 2.0 : ((red - green) / span) + 4.0;
        return (((sixths * 60.0) + 360.0) % 360.0, span / (1.0 - Math.Abs((2.0 * lightness) - 1.0)), lightness);
    }
}
