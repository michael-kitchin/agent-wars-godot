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

    /// <summary>Every model stays well under a hovering piece, at every level.</summary>
    /// <remarks>
    /// <para>Purpose: A hill off the middle of a hex must not lift a model into the piece.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The tallest model of each kind at each level ends more than a unit under the lift, and trees stay at most 52 in a hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HintsAreLowAndSizedSanely()
    {
        foreach (HintKind kind in Enum.GetValues<HintKind>())
        {
            (double low, double high) = HintKinds.SizeOf(kind);
            Assert.InRange(low, 1e-6, high);
            Assert.All(Enum.GetValues<HintLevel>(), level => Assert.True(high * HintKinds.HeightShare(kind) * HintKinds.StepOf(kind, level).HeightShare < PieceGeometry.Lift - 1.0, $"{kind} {level}"));
            Assert.True(HintKinds.ShownUntil(kind) > 0.0);
        }

        int most = HintKinds.For(TerrainKind.Forest)[0].PerHex;
        Assert.InRange(Math.Round(most * HintKinds.StepOf(HintKind.Tree, HintLevel.High).CountShare), most + 1, 52);
    }

    /// <summary>Each level rises above the one below it, but rubble lies the same everywhere.</summary>
    /// <remarks>
    /// <para>Purpose: The levels must be visible.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Height rises with the level for every kind but rubble, and count and width never fall.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StepsRiseForEveryKindButRubble()
    {
        foreach (HintKind kind in Enum.GetValues<HintKind>())
        {
            HintStep low = HintKinds.StepOf(kind, HintLevel.Low);
            HintStep medium = HintKinds.StepOf(kind, HintLevel.Medium);
            HintStep high = HintKinds.StepOf(kind, HintLevel.High);
            if (kind == HintKind.Rubble)
            {
                Assert.Equal(low, medium);
                Assert.Equal(low, high);
                continue;
            }

            Assert.True(low.HeightShare < medium.HeightShare && medium.HeightShare < high.HeightShare, $"{kind}");
            Assert.True(low.CountShare <= medium.CountShare && medium.CountShare <= high.CountShare, $"{kind}");
            Assert.True(low.WidthShare <= medium.WidthShare && medium.WidthShare <= high.WidthShare, $"{kind}");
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

    /// <summary>A battle's tallest block stays under a hovering piece.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's blocks are larger than the world map's.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The tallest block of a cluster at the high level ends at least 0.7 units under the lift, so a slope under high relief still leaves room, and the levels rise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattlesBlockStaysUnderThePieces()
    {
        Assert.Equal(1.2, HintKinds.BlockWidth * HintKinds.BattleBlockScale, 9);
        double tallest = HintKinds.SizeOf(HintKind.Block).High * HintKinds.BattleBlockScale * HintKinds.BattleBlockStep(HintLevel.High).HeightShare;
        Assert.True(tallest < PieceGeometry.Lift - 0.7);
        Assert.True(HintKinds.BattleBlockStep(HintLevel.Low).HeightShare < HintKinds.BattleBlockStep(HintLevel.Medium).HeightShare);
        Assert.True(HintKinds.BattleBlockStep(HintLevel.Medium).HeightShare < HintKinds.BattleBlockStep(HintLevel.High).HeightShare);
    }

    /// <summary>A deciduous tree is as large as an evergreen and takes the same color.</summary>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void ADeciduousTreeMatchesAnEvergreen(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);

        Assert.Equal(HintKinds.SizeOf(HintKind.Tree), HintKinds.SizeOf(HintKind.DeciduousTree));
        Assert.Equal(HintKinds.ColorOf(palette, HintKind.Tree), HintKinds.ColorOf(palette, HintKind.DeciduousTree));
        Assert.All(Enum.GetValues<HintLevel>(), level => Assert.Equal(HintKinds.StepOf(HintKind.Tree, level), HintKinds.StepOf(HintKind.DeciduousTree, level)));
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
