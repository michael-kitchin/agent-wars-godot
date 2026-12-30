using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Makes the material of each kind of ground line.</summary>
/// <remarks>
/// <para>Purpose: Every kind draws with the same shader body and its own style and draw order, and roads and railways add a stencil test that leaves them beneath the city blocks (<see cref="MapDrawOrder.LiesUnderBlocks"/>). The material starts as a copy of the terrain's own numbers and textures, so the line reads the same ground, hex marks and relief as the terrain does.</para>
/// <para>When to use: Once for each kind that a line layer draws, after the terrain's textures are set.</para>
/// <para>Expected outcome: A material that follows the terrain's shared numbers through <see cref="TerrainView.RegisterLineMaterial"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class GroundLineMaterials
{
    /// <summary>The path of the border shader.</summary>
    /// <remarks>
    /// <para>Purpose: The lines that blocks do not hide.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A path under <c>res://Terrain</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ShaderPath = "res://Terrain/ground_line.gdshader";

    /// <summary>The path of the road and railway shader, which leaves out the pixels of blocks and rubble.</summary>
    private const string UnderBlocksShaderPath = "res://Terrain/ground_line_under_blocks.gdshader";

    /// <summary>The uniforms that the line shader takes over from the terrain's material.</summary>
    /// <remarks>
    /// <para>Purpose: The shared hex mark file needs these to find the marks under each pixel. <c>border_px</c> is left out on purpose, because nothing sets it from C# and its default is in the shared file.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Names of uniforms that the terrain's shader and the line shader both declare.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] SharedNames =
    [
        "heights", "cover", "cell_numbers", "cell_colors", "cell_flags", "cell_geometry",
        "world_size", "wraps", "height_scale", "pixel_world",
    ];

    /// <summary>Makes the material of one kind and registers it with the terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the style's colors, widths and dashes, the draw order of the kind, and the terrain's textures and numbers.</para>
    /// <para>When to use: Once for each kind, after <see cref="CellLookLayer"/> has set its textures.</para>
    /// <para>Expected outcome: A material that is registered, so that later changes of the shared numbers reach it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain whose numbers the line shares.</param>
    /// <param name="kind">The kind of line, which is not the coastline.</param>
    public static ShaderMaterial Create(TerrainView terrain, GroundLineKind kind)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>(MapDrawOrder.LiesUnderBlocks(kind) ? UnderBlocksShaderPath : ShaderPath), RenderPriority = MapDrawOrder.Of(kind) };
        CopySurface(terrain, material);
        Style(material, kind);
        material.SetShaderParameter("over_territory", MapDrawOrder.LiesOverTerritoryBorders(kind));
        terrain.RegisterLineMaterial(material);
        return material;
    }

    /// <summary>Gives a material the terrain's textures and numbers that lie over the ground.</summary>
    /// <remarks>
    /// <para>Purpose: A material that lies on or over the ground reads the same heights and cells as the terrain.</para>
    /// <para>When to use: When it is made. Register it with the terrain so that later changes reach it.</para>
    /// <para>Expected outcome: The material holds them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain, with its cell textures set.</param>
    /// <param name="material">The material.</param>
    public static void CopySurface(TerrainView terrain, ShaderMaterial material)
    {
        foreach (string name in SharedNames)
        {
            material.SetShaderParameter(name, terrain.Material!.GetShaderParameter(name));
        }
    }

    /// <summary>Gives a line material the colors, widths and dashes of the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="Create"/> and by a palette change, which restyles the material that exists.</para>
    /// <para>When to use: On the main thread.</para>
    /// <para>Expected outcome: The material holds the hex grid and the style of its kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    /// <param name="kind">Its kind of line.</param>
    public static void Style(ShaderMaterial material, GroundLineKind kind)
    {
        GroundLineStyle style = GroundLineStyles.Of(kind);
        TerrainUniforms.ApplyHexGrid(material);
        material.SetShaderParameter("core_color", TerrainUniforms.ShaderColor(style.Core, style.CoreOpacity));
        material.SetShaderParameter("outline_color", TerrainUniforms.ShaderColor(style.Outline, style.OutlineOpacity));
        material.SetShaderParameter("widths", new Vector2((float)style.CoreWidth, (float)style.FullWidth));
        material.SetShaderParameter("dash_px", new Vector2((float)style.DashOn, (float)style.DashOff));
    }
}
