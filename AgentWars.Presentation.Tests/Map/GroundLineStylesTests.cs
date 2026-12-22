using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the table of line styles and the two rules that hold for it.</summary>
/// <remarks>
/// <para>Purpose: A line must read on every ground, and no two kinds of line may pass for each other. These tests keep both true for the table, in the light the engine blends in, with the kind and the ground in every failure.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every rule holds for every kind and ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GroundLineStylesTests
{
    /// <summary>The kinds that have a style of their own.</summary>
    private static readonly GroundLineKind[] OwnKinds =
    [
        GroundLineKind.Coastline,
        GroundLineKind.NationalBorder,
        GroundLineKind.DisputedNationalBorder,
        GroundLineKind.StateBorder,
        GroundLineKind.Road,
        GroundLineKind.Railway,
    ];

    /// <summary>Every kind reads against every ground color.</summary>
    /// <remarks>
    /// <para>Purpose: The contrast rule. The core and the outline are each blended with the ground at their opacity, in linear light, and the larger contrast with the ground must be 3.0 or more.</para>
    /// <para>When to use: Run it after changing a color or an opacity.</para>
    /// <para>Expected outcome: No kind fails on any ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void EveryKindReadsAgainstEveryGround(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        var failures = new List<string>();
        foreach (GroundLineKind kind in OwnKinds)
        {
            GroundLineStyle style = GroundLineStyles.Of(palette, kind);
            foreach ((string groundName, RgbColor ground, bool _) in GroundColorSet.Of(palette))
            {
                double core = RgbColor.Contrast(ColorBlend.Over(ground, style.Core, style.CoreOpacity), ground);
                double outline = RgbColor.Contrast(ColorBlend.Over(ground, style.Outline, style.OutlineOpacity), ground);
                if (Math.Max(core, outline) < 3.0)
                {
                    failures.Add($"{kind} on {groundName}: core {core:F2}, outline {outline:F2}");
                }
            }
        }

        Assert.Empty(failures);
    }

    /// <summary>Every two kinds differ in color, dash or width.</summary>
    /// <remarks>
    /// <para>Purpose: The difference rule. The cores are 25 CIE76 units apart, or one kind is dashed and the other solid, or two borders differ by 1.5 times in full width.</para>
    /// <para>When to use: Run it after changing a style.</para>
    /// <para>Expected outcome: No pair of kinds fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void EveryTwoKindsCanBeToldApart(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        var failures = new List<string>();
        for (int first = 0; first < OwnKinds.Length; first++)
        {
            for (int second = first + 1; second < OwnKinds.Length; second++)
            {
                GroundLineStyle a = GroundLineStyles.Of(palette, OwnKinds[first]);
                GroundLineStyle b = GroundLineStyles.Of(palette, OwnKinds[second]);
                bool colors = ColorBlend.Distance(a.Core, b.Core) >= 25.0;
                bool dashes = a.IsDashed != b.IsDashed;
                bool widths = IsBorder(OwnKinds[first]) && IsBorder(OwnKinds[second]) && Math.Max(a.FullWidth, b.FullWidth) / Math.Min(a.FullWidth, b.FullWidth) >= 1.5;
                if (!colors && !dashes && !widths)
                {
                    failures.Add($"{OwnKinds[first]} and {OwnKinds[second]}: cores {ColorBlend.Distance(a.Core, b.Core):F1} apart");
                }
            }
        }

        Assert.Empty(failures);
    }

    /// <summary>A solid line's outline stands out from its core.</summary>
    /// <remarks>
    /// <para>Purpose: So that no line can pass for the grid, a territory border or an order line, the outline's contrast with the core is 3.0 or more.</para>
    /// <para>When to use: Run it after changing a color.</para>
    /// <para>Expected outcome: Every kind passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void EveryOutlineStandsOutFromItsCore(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        foreach (GroundLineKind kind in OwnKinds)
        {
            GroundLineStyle style = GroundLineStyles.Of(palette, kind);
            Assert.True(RgbColor.Contrast(style.Core, style.Outline) >= 3.0, $"{kind}: core and outline are too alike");
        }
    }

    /// <summary>A disputed state border looks like a state border.</summary>
    /// <remarks>
    /// <para>Purpose: The two kinds share one style, and the difference rule is tested over the others.</para>
    /// <para>When to use: Run it after changing a style.</para>
    /// <para>Expected outcome: The two styles are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADisputedStateBorderHasTheStateBordersStyle() =>
        Assert.Equal(GroundLineStyles.Of(GroundLineKind.StateBorder), GroundLineStyles.Of(GroundLineKind.DisputedStateBorder));

    /// <summary>The table holds the values that the pictures were judged with.</summary>
    /// <remarks>
    /// <para>Purpose: Widths and dashes are in pixels, so a change shows on the screen. The exact table is pinned.</para>
    /// <para>When to use: Run it after changing a number, and change the table here on purpose.</para>
    /// <para>Expected outcome: Core width, full width and dashes of every kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTableHoldsTheDecidedNumbers()
    {
        (GroundLineKind Kind, string Core, double CoreOpacity, double CoreWidth, string Outline, double OutlineOpacity, double FullWidth, double On, double Off)[] table =
        [
            (GroundLineKind.Coastline, "A8D4EA", 1.0, 1.5, "0C2740", 0.95, 3.4, 0, 0),
            (GroundLineKind.NationalBorder, "2A2140", 1.0, 2.2, "FFF6DC", 0.8, 4.8, 0, 0),
            (GroundLineKind.DisputedNationalBorder, "2A2140", 1.0, 2.2, "FFF6DC", 0.8, 4.8, 2, 4),
            (GroundLineKind.StateBorder, "2A2140", 0.95, 1.1, "FFF6DC", 0.6, 2.6, 4, 3),
            (GroundLineKind.Road, "FFF3C8", 1.0, 2.0, "3A2410", 0.9, 3.6, 0, 0),
            (GroundLineKind.Railway, "FFFFFF", 1.0, 1.3, "15171A", 1.0, 3.0, 5, 6),
        ];
        foreach (var row in table)
        {
            GroundLineStyle style = GroundLineStyles.Of(MapPalettes.Current, row.Kind);
            Assert.Equal(RgbColor.FromHex(row.Core), style.Core);
            Assert.Equal(row.CoreOpacity, style.CoreOpacity);
            Assert.Equal(row.CoreWidth, style.CoreWidth);
            Assert.Equal(RgbColor.FromHex(row.Outline), style.Outline);
            Assert.Equal(row.OutlineOpacity, style.OutlineOpacity);
            Assert.Equal(row.FullWidth, style.FullWidth);
            Assert.Equal(row.On, style.DashOn);
            Assert.Equal(row.Off, style.DashOff);
        }
    }

    /// <summary>The ground set has the twenty-nine colors the rule names.</summary>
    /// <remarks>
    /// <para>Purpose: The rules above are only as wide as this set.</para>
    /// <para>When to use: Run it after adding a terrain kind.</para>
    /// <para>Expected outcome: Eight terrain colors, five more (four of them sea: the two seas and their fully shallow shades), and the dark and light color of each of the eight materials.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGroundSetHoldsTwentyNineColors()
    {
        Assert.Equal(29, GroundColorSet.Of(MapPalettes.Current).Count);
        Assert.Equal(4, GroundColorSet.Of(MapPalettes.Current).Count(color => color.IsSea));
    }

    /// <summary>Tells whether a kind is a border.</summary>
    /// <remarks>
    /// <para>Purpose: The width rule applies to borders only.</para>
    /// <para>When to use: By the difference test.</para>
    /// <para>Expected outcome: True for national and state borders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static bool IsBorder(GroundLineKind kind) => kind is GroundLineKind.NationalBorder or GroundLineKind.DisputedNationalBorder or GroundLineKind.StateBorder;
}
