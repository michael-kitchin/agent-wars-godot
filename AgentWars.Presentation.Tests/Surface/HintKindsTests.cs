using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Map;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the table of terrain hints.</summary>
/// <remarks>
/// <para>Purpose: Every class but coastal, mountain and water has hints, every hint is lower than a coin's underside, and sizes are sane.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HintKindsTests
{
    /// <summary>Each terrain class has the hints that the look lists.</summary>
    /// <remarks>
    /// <para>Purpose: Coastal, mountain and water ground have none, and the others have at least one kind with a positive count.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The table matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryClassButThreeHasHints()
    {
        foreach (TerrainKind terrain in Enum.GetValues<TerrainKind>())
        {
            bool none = terrain is TerrainKind.Coastal or TerrainKind.Mountain or TerrainKind.Water;
            Assert.Equal(none, HintKinds.For(terrain).IsEmpty);
            Assert.All(HintKinds.For(terrain), entry => Assert.True(entry.PerHex > 0));
        }
    }

    /// <summary>Every hint is lower than a coin's underside.</summary>
    /// <remarks>
    /// <para>Purpose: A hint never reaches a coin, which hovers 3.3 units up with a radius of 1.6.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The tallest hint is under 1.7 units, and sizes are positive with low at most high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HintsAreLowAndSizedSanely()
    {
        foreach (HintKind kind in Enum.GetValues<HintKind>())
        {
            (double low, double high) = HintKinds.SizeOf(kind);
            Assert.InRange(low, 1e-6, high);
            Assert.True(high * HintKinds.HeightShare(kind) < TokenPlacement.Hover - TokenPlacement.Radius);
            Assert.True(HintKinds.ShownUntil(kind) > 0.0);
        }
    }

    /// <summary>Every hint's color differs from its terrain's ground color by a CIE76 difference of at least 10.</summary>
    /// <remarks>
    /// <para>Purpose: A hint must show on its own ground, which the materials changed.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every hint passes against the mean of its terrain's material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void EveryHintShowsOnItsGround(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        foreach (TerrainKind terrain in Enum.GetValues<TerrainKind>())
        {
            foreach ((HintKind kind, int _) in HintKinds.For(terrain))
            {
                Assert.True(ColorBlend.Distance(HintKinds.ColorOf(palette, kind), palette.ColorOf(terrain)) >= 10.0, $"{kind} on {terrain}");
            }
        }
    }

    /// <summary>A battle's block is a fixed share of its cell, and lower than a unit coin's underside.</summary>
    /// <remarks>
    /// <para>Purpose: A block of 0.28 units is invisible on a battle's 10 unit cell, so a battle scales it up, but no block may stand through a coin.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The scaled block is 1.2 units wide, and its tallest form is lower than the coin's hover height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattlesBlockStaysUnderTheCoins()
    {
        Assert.Equal(1.2, HintKinds.BlockWidth * HintKinds.BattleBlockScale, 9);
        Assert.True(HintKinds.SizeOf(HintKind.Block).High * HintKinds.BattleBlockScale < TokenPlacement.Hover - 1.0);
    }

    /// <summary>Trees, grass and reeds keep their full color, and the other kinds darken their sides.</summary>
    /// <remarks>
    /// <para>Purpose: Blades and steep tree cones are nearly all side, so darkening them dimmed the whole model.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only blocks, rubble, rocks, dunes and floes shade their sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyModelsWithTopsShadeTheirSides()
    {
        Assert.Equal([HintKind.Dune, HintKind.Rock, HintKind.IceFloe, HintKind.Block, HintKind.Rubble], Enum.GetValues<HintKind>().Where(HintKinds.ShadesSides));
    }
}
