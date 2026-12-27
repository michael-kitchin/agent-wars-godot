using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Sets and converts the shader values that the terrain shares with the materials that lie over it.</summary>
/// <remarks>
/// <para>Purpose: The terrain, the ground lines and the weather materials read the same colors and hex edge numbers, so there is one copy of how to give them.</para>
/// <para>When to use: While making or repainting a material.</para>
/// <para>Expected outcome: Colors and uniforms in the form that the shaders read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TerrainUniforms
{
    /// <summary>Gives a material the palette's hex edge colors and opacities.</summary>
    /// <remarks>
    /// <para>Purpose: The thin hex edge is painted by the terrain and by the lines that lie over it, so both must hold the same numbers. The colors are plain shader numbers and not source colors, so they are given as they are.</para>
    /// <para>When to use: For the terrain's material when it is built, and for each line material when it is made.</para>
    /// <para>Expected outcome: The material holds the four hex grid uniforms of the palette in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    internal static void ApplyHexGrid(ShaderMaterial material)
    {
        MapPalette palette = MapPaletteChoice.Process.Palette;
        material.SetShaderParameter("grid_opacity", (float)palette.GridOpacity);
        material.SetShaderParameter("grid_opacity_unexplored", (float)palette.GridOpacityUnexplored);
        material.SetShaderParameter("hex_edge_explored", new Vector3((float)palette.HexEdge.R, (float)palette.HexEdge.G, (float)palette.HexEdge.B));
        material.SetShaderParameter("hex_edge_unexplored", new Vector3((float)palette.HexEdgeUnexplored.R, (float)palette.HexEdgeUnexplored.G, (float)palette.HexEdgeUnexplored.B));
    }

    /// <summary>Gives an sRGB color as an engine color for a source color uniform.</summary>
    /// <remarks>
    /// <para>Purpose: A color uniform marked as a source color is converted by the engine, so the value is given in sRGB.</para>
    /// <para>When to use: When the terrain and the other materials are built.</para>
    /// <para>Expected outcome: The same color as an engine color, still in sRGB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The sRGB color.</param>
    internal static Color SourceColorOf(RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);

    /// <summary>Makes a color with an opacity for the shader.</summary>
    /// <remarks>
    /// <para>Purpose: The shader reads the color's bytes as sRGB and the opacity in alpha.</para>
    /// <para>When to use: By the coastline and the line materials.</para>
    /// <para>Expected outcome: A color with each channel from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="opacity">The opacity.</param>
    internal static Color ShaderColor(RgbColor color, double opacity) => new(color.R / 255f, color.G / 255f, color.B / 255f, (float)opacity);
}
