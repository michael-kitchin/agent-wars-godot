using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Where snow may lie across a painted top face.</summary>
/// <remarks>
/// <para>Purpose: A face with a symbol or a number keeps its middle clear, so snow lies only at its rim.</para>
/// <para>When to use: With <see cref="ModelPaint.Make"/>.</para>
/// <para>Expected outcome: One of three rims.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum PieceRim
{
    /// <summary>Snow anywhere that faces up.</summary>
    None,

    /// <summary>The rim of a piece's disc.</summary>
    Disc,

    /// <summary>The rim of a tab's disc.</summary>
    Tab,
}

/// <summary>The paint of a model that takes the weather.</summary>
/// <remarks>
/// <para>Purpose: The pieces, the build panels and the fortification walls share how their paint is made.</para>
/// <para>When to use: By the kits, which cache the result.</para>
/// <para>Expected outcome: A material, registered for the weather when a registry is given.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Albedo">The color, whose alpha makes a see-through paint.</param>
/// <param name="Roughness">The roughness.</param>
/// <param name="Metallic">The metallic share.</param>
/// <param name="Priority">The draw priority.</param>
/// <param name="Rim">Where snow may lie.</param>
/// <param name="Snow">Whether snow lies on the paint at all.</param>
internal readonly record struct ModelPaint(Color Albedo, float Roughness, float Metallic, int Priority, PieceRim Rim, bool Snow = true)
{
    private const string SolidPath = "res://Terrain/model_paint.gdshader";

    private const string ClearPath = "res://Terrain/model_paint_clear.gdshader";

    /// <summary>Makes the material.</summary>
    /// <remarks>
    /// <para>Purpose: A paint that no registry holds draws no weather, as wrecks and the selection gold must.</para>
    /// <para>When to use: Once for each cached paint.</para>
    /// <para>Expected outcome: The material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The registry, or null for a paint with no weather.</param>
    public ShaderMaterial Make(WeatherUniforms? weather)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>(Albedo.A < 1f ? ClearPath : SolidPath), RenderPriority = Priority };
        material.SetShaderParameter("albedo", Albedo);
        material.SetShaderParameter("roughness", Roughness);
        material.SetShaderParameter("metallic", Metallic);
        double radius = Rim switch
        {
            PieceRim.Disc => PieceGeometry.Radius,
            PieceRim.Tab => PieceGeometry.TabRadius,
            _ => 0.0,
        };
        material.SetShaderParameter("snow_rim", new Vector2((float)(WeatherLook.SnowRimFrom * radius), (float)(WeatherLook.SnowRimTo * radius)));
        material.SetShaderParameter("takes_snow", Snow ? 1f : 0f);
        weather?.Register(material);
        return material;
    }
}
