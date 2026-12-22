using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the ground materials and the palette's rebalance.</summary>
/// <remarks>
/// <para>Purpose: The classes must stay easy to tell apart, each material's dark and light colors must average to its palette color in linear light, and the codes must be unique.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TerrainMaterialsTests
{
    /// <summary>Every two classes' colors differ by a CIE76 difference of at least 10, and so does every class against the unexplored land.</summary>
    /// <remarks>
    /// <para>Purpose: The user's rebalance may change the colors but the classes must stay apart.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No pair is closer than 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void ClassesStayApartFromEachOtherAndFromUnexploredLand(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        TerrainKind[] kinds = [.. Enum.GetValues<TerrainKind>()];
        foreach (TerrainKind first in kinds)
        {
            Assert.True(ColorBlend.Distance(palette.ColorOf(first), palette.UnexploredLand) >= 10.0, $"{first} against unexplored land");
            foreach (TerrainKind second in kinds.Where(kind => kind > first))
            {
                Assert.True(ColorBlend.Distance(palette.ColorOf(first), palette.ColorOf(second)) >= 10.0, $"{first} against {second}");
            }
        }
    }

    /// <summary>The dark and light colors average to the mean in linear light, and no channel of the light color passes 1.</summary>
    /// <remarks>
    /// <para>Purpose: The shader and the texture's mipmaps average in linear light, so the palette color stays the mean on flat ground.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Within 0.002 for every class and channel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void TheMeanHoldsInLinearLight(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        foreach (TerrainKind kind in TerrainMaterials.Kinds)
        {
            RgbColor mean = palette.ColorOf(kind);
            TerrainMaterial material = TerrainMaterials.Of(palette, kind);
            (double dr, double dg, double db) = TerrainMaterial.LinearScaled(mean, 1.0 - material.Strength);
            (double lr, double lg, double lb) = TerrainMaterial.LinearScaled(mean, 1.0 + material.Strength);
            double[] centers = [ColorSpace.SrgbToLinear(mean.R / 255.0), ColorSpace.SrgbToLinear(mean.G / 255.0), ColorSpace.SrgbToLinear(mean.B / 255.0)];
            double[] sums = [(dr + lr) / 2.0, (dg + lg) / 2.0, (db + lb) / 2.0];
            for (int channel = 0; channel < 3; channel++)
            {
                Assert.InRange(Math.Abs(sums[channel] - centers[channel]), 0.0, 0.002);
            }

            Assert.True(Math.Max(lr, Math.Max(lg, lb)) <= 1.0, $"{kind} light color");
            Assert.True(ColorBlend.Distance(material.Dark(mean), material.Light(mean)) > 0.0);
        }
    }

    /// <summary>Every class has a material, and the codes are unique, nonzero for a class, 0 for none and below 10.</summary>
    /// <remarks>
    /// <para>Purpose: The cell texture's alpha holds the code, and 0 means no material.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Eight different codes from 1 to 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CodesAreUniqueAndSmall()
    {
        Assert.Equal(0, TerrainMaterials.CodeOf(null));
        byte[] codes = [.. Enum.GetValues<TerrainKind>().Select(kind => TerrainMaterials.CodeOf(kind))];
        Assert.Equal(codes.Length, codes.Distinct().Count());
        Assert.All(codes, code => Assert.InRange(code, 1, 9));
        Assert.Equal(codes.Length, TerrainMaterials.All.Length);
    }

    /// <summary>On a wrapping world each pattern's period divides the world's width a whole number of times.</summary>
    /// <remarks>
    /// <para>Purpose: A pattern that does not repeat a whole number of times shows a seam at 180 degrees.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The width divided by the period is a whole number, and near the plan's period. A world that does not wrap keeps the period as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PeriodsFitAWrappingWorld()
    {
        const double width = 479.37;
        foreach (TerrainKind kind in TerrainMaterials.Kinds)
        {
            TerrainMaterial material = TerrainMaterials.Of(kind);
            double period = TerrainMaterials.PeriodOf(material, width, true);
            double count = width / period;
            Assert.Equal(Math.Round(count), count, 9);
            Assert.Equal(Math.Round(width / TerrainMaterials.XPeriodOf(material, width, true)), width / TerrainMaterials.XPeriodOf(material, width, true), 9);
            Assert.InRange(period / (material.Scale * TerrainMaterials.TileToScale), 0.7, 1.3);
            Assert.Equal(material.Scale * TerrainMaterials.TileToScale, TerrainMaterials.PeriodOf(material, width, false), 9);
        }
    }

    /// <summary>Land in a Water hex takes the Coastal class in the tropics and keeps Water near the poles.</summary>
    /// <remarks>
    /// <para>Purpose: The material code follows the ground's color.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Coastal at the equator, Water at 70 degrees, and other kinds unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MaterialKindFollowsTheGround()
    {
        var tropic = AgentWars.Core.Geometry.HexGrid.CellAt(new AgentWars.Core.Geometry.LatLng(0, 10), 2);
        var polar = AgentWars.Core.Geometry.HexGrid.CellAt(new AgentWars.Core.Geometry.LatLng(70, 10), 2);

        Assert.Equal(TerrainKind.Coastal, TerrainPalette.MaterialKindOf(tropic, TerrainKind.Water));
        Assert.Equal(TerrainKind.Water, TerrainPalette.MaterialKindOf(polar, TerrainKind.Water));
        Assert.Equal(TerrainKind.Forest, TerrainPalette.MaterialKindOf(tropic, TerrainKind.Forest));
        Assert.Equal(TerrainPalette.ColorOf(TerrainKind.Coastal), TerrainPalette.GroundOf(tropic, TerrainKind.Water));
    }
}
