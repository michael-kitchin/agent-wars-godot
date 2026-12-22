using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Tests.Map;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests that every name reads on every ground.</summary>
/// <remarks>
/// <para>Purpose: The contrast rule of the name table. The halo is blended with the ground at its opacity times the name's, the ink over that at the name's opacity, in linear light as the engine does. A name must reach 7.0 on its own kind of ground and 4.5 on the other, because names reach over coasts.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: No kind fails on any ground, with the kind, the ground and the ratio in each failure.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaceNameColorsTests
{
    /// <summary>Every kind reads on every ground</summary>
    /// <remarks>
    /// <para>Purpose: A name that cannot be read is worse than none</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 7.0 on its own ground and 4.5 on the other, at the lowest opacity that the kind has in any view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(PaletteTheory.Names), MemberType = typeof(PaletteTheory))]
    public void EveryKindReadsOnEveryGround(string name)
    {
        MapPalette palette = PaletteTheory.Of(name);
        var failures = new List<string>();
        foreach (PlaceNameKind kind in Enum.GetValues<PlaceNameKind>())
        {
            double opacity = new[] { (3.0, false), (5.0, false), (5.0, true) }.Min(view => PlaceNameRules.KindOpacity(kind, view.Item1, view.Item2));
            Check(failures, palette, kind.ToString(), PlaceNameColors.Of(palette, kind), opacity, ownIsSea: PlaceNameRules.IsWater(kind));
        }

        Check(failures, palette, "City", palette.CityName, 1.0, ownIsSea: false);
        Assert.Empty(failures);
    }

    /// <summary>Checks one ink on all grounds.</summary>
    /// <remarks>
    /// <para>Purpose: Collects each failing ground.</para>
    /// <para>When to use: By <see cref="EveryKindReadsOnEveryGround"/>.</para>
    /// <para>Expected outcome: Failure lines added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="failures">The failures so far.</param>
    /// <param name="label">The name of the ink for the failure line.</param>
    /// <param name="ink">The ink.</param>
    /// <param name="opacity">The name's opacity.</param>
    /// <param name="ownIsSea">True when the ink's own ground is sea.</param>
    private static void Check(List<string> failures, MapPalette palette, string label, PlaceNameInk ink, double opacity, bool ownIsSea)
    {
        foreach ((string name, RgbColor ground, bool isSea) in GroundColorSet.Of(palette))
        {
            double required = isSea == ownIsSea ? 7.0 : 4.5;
            double contrast = PlaceNameColors.Contrast(ink, ground, opacity);
            if (contrast < required)
            {
                failures.Add($"{label} on {name}: {contrast:F2}, needs {required}");
            }
        }
    }
}
