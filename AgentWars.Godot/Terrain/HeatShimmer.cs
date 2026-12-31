using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The shimmer over hot ground.</summary>
/// <remarks>
/// <para>Purpose: A quad that the shader places over the whole screen. It is a child of its map's scene and not of the camera, because the map proof shares one camera between its world map and its battle.</para>
/// <para>When to use: A child of <see cref="MapWeather"/>, which calls <see cref="Show(bool)"/> and <see cref="Follow"/>.</para>
/// <para>Expected outcome: It shows only when the motion strength is above 0, the map holds heat and the Shimmer switch is on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class HeatShimmer : MeshInstance3D
{
    /// <summary>A box that lies in every view, so the quad is never culled.</summary>
    private const float Everywhere = 1.0e5f;

    private bool _hot;

    private bool _moving;

    /// <summary>Makes the shimmer of a built terrain, hidden.</summary>
    /// <param name="terrain">The terrain whose weather it shows.</param>
    public HeatShimmer(TerrainView terrain)
    {
        Name = "Shimmer";
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/heat_shimmer.gdshader"), RenderPriority = MapDrawOrder.HeatShimmer };
        material.SetShaderParameter("shift", (float)WeatherLook.ShimmerShift);
        material.SetShaderParameter("vertical_share", (float)WeatherLook.ShimmerVerticalShare);
        material.SetShaderParameter("wave_spacing", (float)WeatherLook.ShimmerSpacing);
        material.SetShaderParameter("waves_per_second", (float)WeatherLook.ShimmerWavesPerSecond);
        terrain.Weather.Register(material);
        var quad = new QuadMesh { Size = new Vector2(2f, 2f) };
        Mesh = quad;
        GC.KeepAlive(quad);
        MaterialOverride = material;
        GC.KeepAlive(material);
        CastShadow = ShadowCastingSetting.Off;
        Layers = MapLayers.Drawn;
        CustomAabb = new Aabb(Vector3.One * -Everywhere, Vector3.One * (2f * Everywhere));
        Reveal();
    }

    /// <summary>Tells whether any hex is hot.</summary>
    /// <param name="hot">Whether one is.</param>
    public void Show(bool hot)
    {
        _hot = hot;
        Reveal();
    }

    /// <summary>Shows or hides it for the strength of the moving effects.</summary>
    /// <param name="motion">The strength.</param>
    public void Follow(double motion)
    {
        if (motion > 0.0 != _moving)
        {
            _moving = motion > 0.0;
            Reveal();
        }
    }

    /// <summary>Applies the switch.</summary>
    public void Refresh() => Reveal();

    private void Reveal() => Visible = _moving && _hot && LookSwitches.IsOn(LookEffect.Shimmer);
}
