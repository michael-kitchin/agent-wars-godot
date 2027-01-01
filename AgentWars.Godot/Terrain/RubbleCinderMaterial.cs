using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The material of the heaps of rubble and its cinders.</summary>
/// <remarks>
/// <para>Purpose: Keeps the numbers of <see cref="RubbleCinders"/>, the building gray of the palette, the Smoke row and Reduce motion on <c>hint_rubble.gdshader</c> or its strategic map form.</para>
/// <para>When to use: By <see cref="HintLayer"/>, which paints it before it makes a group of heaps.</para>
/// <para>Expected outcome: Glowing sides while the Smoke effect is on, and every side gray while it is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="shader">The resource path of the shader.</param>
internal sealed class RubbleCinderMaterial(string shader = "res://Terrain/hint_rubble.gdshader")
{
    /// <summary>The material, made when first used.</summary>
    private readonly Lazy<ShaderMaterial> _material = new(() => Make(shader));

    private bool _steady;

    /// <summary>The material.</summary>
    public ShaderMaterial Value => _material.Value;

    /// <summary>Takes the building gray of the palette in force.</summary>
    public void Paint()
    {
        RgbColor gray = HintKinds.ColorOf(HintKind.Block);
        Value.SetShaderParameter("gray_color", new Color(gray.R / 255f, gray.G / 255f, gray.B / 255f));
        ApplySwitches();
    }

    /// <summary>Lights or darkens the cinders for the Smoke row.</summary>
    public void ApplySwitches() => Value.SetShaderParameter("cinder_share", LookSwitches.IsOn(LookEffect.Smoke) ? (float)RubbleCinders.Share : 0f);

    /// <summary>Holds the glow steady or lets it pulse.</summary>
    /// <param name="steady">Whether motion is reduced.</param>
    public void Steady(bool steady)
    {
        if (steady != _steady)
        {
            _steady = steady;
            Value.SetShaderParameter("steady", steady);
        }
    }

    /// <summary>Makes the material with the numbers of <see cref="RubbleCinders"/>.</summary>
    /// <param name="shader">The resource path of the shader.</param>
    private static ShaderMaterial Make(string shader)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>(shader) };
        material.SetShaderParameter("cinder_color", TerrainUniforms.SourceColorOf(RubbleCinders.Color));
        material.SetShaderParameter("floor_brightness", (float)RubbleCinders.Floor);
        material.SetShaderParameter("steady_brightness", (float)RubbleCinders.SteadyBrightness);
        return material;
    }
}
