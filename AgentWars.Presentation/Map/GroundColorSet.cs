using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>The ground colors that lines are judged against.</summary>
/// <remarks>
/// <para>Purpose: The contrast rule of the lines holds against every color that the ground can have. The palette gives the eight terrain colors the three of unexplored ground and of the sea, the fully shallow shade of each sea, and the dark and light color of every ground material, and this set lists them with whether each is land or sea.</para>
/// <para>When to use: In tests that judge how a line reads.</para>
/// <para>Expected outcome: Eleven named colors.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundColorSet
{
    /// <summary>Lists the ground colors with their names.</summary>
    /// <remarks>
    /// <para>Purpose: The colors a test goes through, named so a failure says which ground it was.</para>
    /// <para>When to use: In the rules of the line styles.</para>
    /// <para>Expected outcome: The eight terrain colors, then the explored sea, the unexplored sea and unexplored ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<(string Name, RgbColor Color, bool IsSea)> All => Of(MapPaletteChoice.Process.Palette);

    /// <summary>Lists the ground colors of a given palette.</summary>
    /// <remarks>
    /// <para>Purpose: The form that tests use, so every palette can be judged without choosing it for the program.</para>
    /// <para>When to use: In the rules of the line styles, the place names and the hints, once for each palette.</para>
    /// <para>Expected outcome: The same names and order as <see cref="All"/>, with the palette's colors.</para>
    /// <para>Exceptions: An argument null exception for no palette.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    public static IReadOnlyList<(string Name, RgbColor Color, bool IsSea)> Of(MapPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return Build(palette);
    }

    /// <summary>Builds the list from the palette.</summary>
    /// <remarks>
    /// <para>Purpose: Reads every terrain kind, so a new kind joins the rule at once.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static List<(string Name, RgbColor Color, bool IsSea)> Build(MapPalette palette)
    {
        var all = new List<(string, RgbColor, bool)>();
        foreach (TerrainKind kind in Enum.GetValues<TerrainKind>())
        {
            all.Add((kind.ToString(), palette.ColorOf(kind), false));
        }

        all.Add(("ExploredSea", palette.ExploredSea, true));
        all.Add(("UnexploredSea", palette.UnexploredSea, true));
        all.Add(("ShallowExploredSea", ColorBlend.Over(palette.ExploredSea, palette.ShallowTint, palette.ShallowStrength), true));
        all.Add(("ShallowUnexploredSea", ColorBlend.Over(palette.UnexploredSea, palette.ShallowTint, palette.ShallowStrength), true));
        foreach (TerrainKind kind in TerrainMaterials.Kinds)
        {
            TerrainMaterial material = TerrainMaterials.Of(palette, kind);
            all.Add(($"{kind}Dark", material.Dark(palette.ColorOf(kind)), false));
            all.Add(($"{kind}Light", material.Light(palette.ColorOf(kind)), false));
        }

        all.Add(("Unexplored", palette.UnexploredLand, false));
        return all;
    }
}
