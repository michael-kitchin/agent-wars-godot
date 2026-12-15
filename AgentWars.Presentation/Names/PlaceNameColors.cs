using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Names;

/// <summary>The colors of the names, and how well they read on each ground.</summary>
/// <remarks>
/// <para>Purpose: Replaces the Standard theme's name colors of the reference (<c>mapThemes.ts</c>), which had a contrast of 2.0 on this client's lit ground. Land names are dark with a light halo, city names are black with a light halo, and water names are light with a dark halo.</para>
/// <para>When to use: When a name is painted, and in the contrast tests.</para>
/// <para>Expected outcome: One <see cref="PlaceNameInk"/> for each family.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlaceNameColors
{
    /// <summary>The ink of continents, countries and states.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's <c>3B3F46</c> is darkened to <c>1B1E23</c> with a white halo at 0.85.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The land ink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PlaceNameInk Land { get; } = new(RgbColor.FromHex("1B1E23"), RgbColor.FromHex("FFFFFF"), 0.85);

    /// <summary>The ink of city names.</summary>
    /// <remarks>
    /// <para>Purpose: Black on a white halo at 0.85 (Electron's halo is 0.55).</para>
    /// <para>When to use: By the city names.</para>
    /// <para>Expected outcome: The city ink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PlaceNameInk City { get; } = new(RgbColor.FromHex("000000"), RgbColor.FromHex("FFFFFF"), 0.85);

    /// <summary>The ink of oceans, seas and small waters.</summary>
    /// <remarks>
    /// <para>Purpose: Light letters on a dark halo at 0.9 (Electron's <c>2A5676</c> on this ground reads 2.0 or less).</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The water ink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PlaceNameInk Water { get; } = new(RgbColor.FromHex("C9E1F0"), RgbColor.FromHex("0F1A26"), 0.9);

    /// <summary>Gives the ink of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Water kinds use the water ink, the others the land ink.</para>
    /// <para>When to use: When a name is painted.</para>
    /// <para>Expected outcome: The ink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static PlaceNameInk Of(PlaceNameKind kind) => PlaceNameRules.IsWater(kind) ? Water : Land;

    /// <summary>Gives the contrast of a name's letters against what lies under them.</summary>
    /// <remarks>
    /// <para>Purpose: The contrast rule. The halo is blended with the ground at its opacity times the name's, in linear light as the engine does, then the ink is blended with that at the name's opacity, and the contrast of the two is taken.</para>
    /// <para>When to use: In the tests, for every ink on every ground.</para>
    /// <para>Expected outcome: A WCAG ratio from 1 to 21.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ink">The ink.</param>
    /// <param name="ground">The ground color.</param>
    /// <param name="opacity">The name's opacity.</param>
    public static double Contrast(PlaceNameInk ink, RgbColor ground, double opacity)
    {
        RgbColor halo = ColorBlend.Over(ground, ink.Halo, ink.HaloOpacity * opacity);
        return RgbColor.Contrast(ColorBlend.Over(halo, ink.Ink, opacity), halo);
    }
}
