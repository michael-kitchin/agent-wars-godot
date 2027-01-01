using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the miniature look: a blur over the top and bottom of a tilted view.</summary>
/// <remarks>
/// <para>Purpose: One quad over the whole view, which redraws the ground behind it blurred (<c>miniature_blur.gdshader</c>). It is hidden where the blur has no strength, so it then costs nothing.</para>
/// <para>When to use: One for each <see cref="MapScene"/>, which gives it the pose's tilt each frame.</para>
/// <para>Expected outcome: The blur of <see cref="MiniatureLook"/> while the Miniature look effect is on. It starts hidden.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MiniatureBlur : MeshInstance3D, ILookSwitchLayer
{
    /// <summary>A box that the camera is always in, so that the quad is never culled.</summary>
    private const float Everywhere = 1.0e5f;

    /// <summary>The blur's strength at the last tilt.</summary>
    /// <remarks>
    /// <para>Purpose: The shader is told only when it changes.</para>
    /// <para>When to use: By <see cref="Follow"/> and <see cref="ApplySwitches"/>.</para>
    /// <para>Expected outcome: From 0 to 1, and 0 before the first pose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private double _strength;

    /// <summary>Makes the quad and its material, hidden.</summary>
    public MiniatureBlur()
    {
        Name = "Miniature";
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/miniature_blur.gdshader"), RenderPriority = MapDrawOrder.MiniatureBlur };
        material.SetShaderParameter("top_band", (float)MiniatureLook.TopBand);
        material.SetShaderParameter("bottom_band", (float)MiniatureLook.BottomBand);
        material.SetShaderParameter("radius_share", (float)MiniatureLook.RadiusShare);
        var quad = new QuadMesh { Size = new Vector2(2f, 2f) };
        Mesh = quad;
        GC.KeepAlive(quad);
        MaterialOverride = material;
        GC.KeepAlive(material);
        CastShadow = ShadowCastingSetting.Off;
        Layers = MapLayers.Drawn;
        CustomAabb = new Aabb(Vector3.One * -Everywhere, Vector3.One * (2f * Everywhere));
        Visible = false;
    }

    /// <summary>Takes the blur's strength from the camera's tilt.</summary>
    /// <param name="tiltDegrees">The pose's tilt.</param>
    public void Follow(double tiltDegrees)
    {
        double strength = MiniatureLook.Strength(tiltDegrees);
        if (strength == _strength)
        {
            return;
        }

        _strength = strength;
        ((ShaderMaterial)MaterialOverride).SetShaderParameter("strength", (float)strength);
        ApplySwitches();
    }

    /// <inheritdoc/>
    public void ApplySwitches() => Visible = _strength > 0.0 && LookSwitches.IsOn(LookEffect.Miniature);
}
