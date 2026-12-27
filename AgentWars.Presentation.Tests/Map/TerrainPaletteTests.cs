using AgentWars.Presentation.Map;
using Xunit;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests that the neutral base map's colors stay apart.</summary>
/// <remarks>
/// <para>Purpose: The user asked for water that stands out from the pale land on the lit 3D map, so a later change must not bring the colors close again.</para>
/// <para>When to use: Runs with the tests.</para>
/// <para>Expected outcome: Pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TerrainPaletteTests
{
    /// <summary>The unexplored sea contrasts with the unexplored land at 2 to 1 or more.</summary>
    /// <remarks>
    /// <para>Purpose: Land and sea must read apart at a glance.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A ratio of at least 2. The land is a gray against a blue sea, so hue keeps them apart as well.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void UnexploredSeaContrastsWithUnexploredLand(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        Assert.True(RgbColor.Contrast(palette.UnexploredLand, palette.UnexploredSea) >= 2.0);
    }

    /// <summary>Unexplored sea is lighter than explored sea and the two are not the same color.</summary>
    /// <remarks>
    /// <para>Purpose: The seas of explored and unexplored ground must stay apart.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A ratio of at least 1.3, and the explored sea darker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void UnexploredSeaIsLighterThanExploredSea(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        Assert.True(palette.UnexploredSea.RelativeLuminance() > palette.ExploredSea.RelativeLuminance());
        Assert.True(RgbColor.Contrast(palette.UnexploredSea, palette.ExploredSea) >= 1.3);
    }

    /// <summary>The land inside a Water hex is far lighter than the explored sea.</summary>
    /// <remarks>
    /// <para>Purpose: Antarctica's coast and ice lie in hexes of the Water class. Their color shows only on land, so it must not read as sea.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A contrast of at least 3 to 1 with the explored sea, and a color that is not the old blue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void LandInsideAWaterHexIsNotSeaBlue(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        RgbColor land = TerrainPalette.ColorOf(palette, AgentWars.Core.Terrain.TerrainKind.Water);
        Assert.True(RgbColor.Contrast(land, palette.ExploredSea) >= 3.0);
        Assert.NotEqual(RgbColor.FromHex("2F73B3"), land);
    }

    /// <summary>Unexplored land cannot be taken for snow: it is far darker, and on every light palette a plain gray.</summary>
    /// <remarks>
    /// <para>Purpose: A pale unexplored hex read as snow once the map drew weather.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A contrast of at least 1.5 with the snow color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void UnexploredLandIsNotTheColorOfSnow(string name) =>
        Assert.True(RgbColor.Contrast(PaletteTheory.Of(name).UnexploredLand, WeatherLook.SnowColor) >= 1.5);

    /// <summary>The ground off the map is the neutral land.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's base map goes on beyond the hexes.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The same color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGroundOffTheMapIsTheNeutralLand() => Assert.Equal(TerrainPalette.Unexplored, TerrainPalette.OffMap);
}
