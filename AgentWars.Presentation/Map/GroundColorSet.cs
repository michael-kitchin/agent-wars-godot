using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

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
    public static IReadOnlyList<(string Name, RgbColor Color, bool IsSea)> All { get; } = Build();

    /// <summary>Builds the list from the palette.</summary>
    /// <remarks>
    /// <para>Purpose: Reads every terrain kind, so a new kind joins the rule at once.</para>
    /// <para>When to use: Once, for <see cref="All"/>.</para>
    /// <para>Expected outcome: The list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static List<(string Name, RgbColor Color, bool IsSea)> Build()
    {
        var all = new List<(string, RgbColor, bool)>();
        foreach (TerrainKind kind in Enum.GetValues<TerrainKind>())
        {
            all.Add((kind.ToString(), TerrainPalette.ColorOf(kind), false));
        }

        all.Add(("ExploredSea", TerrainPalette.ExploredSea, true));
        all.Add(("UnexploredSea", TerrainPalette.UnexploredSea, true));
        all.Add(("ShallowExploredSea", ColorBlend.Over(TerrainPalette.ExploredSea, SeaLook.ShallowTint, SeaLook.ShallowMix(0.0)), true));
        all.Add(("ShallowUnexploredSea", ColorBlend.Over(TerrainPalette.UnexploredSea, SeaLook.ShallowTint, SeaLook.ShallowMix(0.0)), true));
        foreach (TerrainKind kind in TerrainMaterials.Kinds)
        {
            TerrainMaterial material = TerrainMaterials.Of(kind);
            all.Add(($"{kind}Dark", material.Dark(TerrainPalette.ColorOf(kind)), false));
            all.Add(($"{kind}Light", material.Light(TerrainPalette.ColorOf(kind)), false));
        }

        all.Add(("Unexplored", TerrainPalette.Unexplored, false));
        return all;
    }
}
