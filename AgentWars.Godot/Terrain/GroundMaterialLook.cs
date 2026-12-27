using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Sets the terrain shader's numbers for the ground materials and the shallow water.</summary>
/// <remarks>
/// <para>Purpose: These numbers follow three things that change while a map is shown: the camera's distance, the MAP EFFECTS rows and the palette. Keeping them here keeps the terrain view to building and placing the ground.</para>
/// <para>When to use: The terrain view makes one when it builds its material, and passes on each change.</para>
/// <para>Expected outcome: The shader's materials and shallow band match the band, the rows and the palette in force.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="material">The terrain's shared material.</param>
internal sealed class GroundMaterialLook(ShaderMaterial material)
{
    /// <summary>Whether <c>effects-off=materials</c> or the Ground materials row leaves the materials on.</summary>
    private bool _allowed = LookSwitches.IsOn(LookEffect.Materials);

    /// <summary>Whether the camera's distance last allowed the materials.</summary>
    private bool _band = true;

    /// <summary>Gives the shader the ground's noise and the materials' numbers.</summary>
    /// <remarks>
    /// <para>Purpose: The cell texture's alpha holds a material code, and the shader reads the pattern, strength and tile lengths for it from arrays. On a map that wraps each tile length is rounded so that the world's width holds a whole number of them.</para>
    /// <para>When to use: Once, when the terrain is built.</para>
    /// <para>Expected outcome: The noise, the materials and the shallow band are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    /// <param name="band">Whether the camera's distance allows the materials now.</param>
    public void Build(SurfaceFrame frame, bool band)
    {
        var image = Image.CreateFromData(GroundDetail.Size, GroundDetail.Size, false, Image.Format.L8, GroundDetail.NoiseTexture());
        image.GenerateMipmaps();
        material.SetShaderParameter("ground_detail", ImageTexture.CreateFromImage(image));
        _band = band;
        ApplySwitches();
        SetStrengths(frame);
    }

    /// <summary>Switches the ground's materials on or off for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: At the widest views the pattern averages to its mean anyway, so it is left out and its noise reads are saved. A switched-off Ground materials row keeps it off everywhere.</para>
    /// <para>When to use: When the answer of <see cref="MapLookBands.MaterialsOn"/> changes.</para>
    /// <para>Expected outcome: The shader draws the patterns or the flat colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether the band allows the materials.</param>
    public void SetBand(bool on)
    {
        _band = on;
        material.SetShaderParameter("materials_on", on && _allowed ? 1f : 0f);
    }

    /// <summary>Follows the MAP EFFECTS rows of the terrain: the shallow water and the ground materials.</summary>
    /// <remarks>
    /// <para>Purpose: A row changed, and the shader only needs a number set again.</para>
    /// <para>When to use: On the main thread, after <see cref="LookSwitches.Changed"/>.</para>
    /// <para>Expected outcome: The shallow band and the materials match the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        ApplyShallow();
        _allowed = LookSwitches.IsOn(LookEffect.Materials);
        SetBand(_band);
    }

    /// <summary>Sets the palette's numbers again.</summary>
    /// <remarks>
    /// <para>Purpose: The shallow tint and the materials' strengths belong to the palette in force, so a palette change sets them again without making the noise again.</para>
    /// <para>When to use: On the main thread, after the palette changed.</para>
    /// <para>Expected outcome: The shallow uniforms and the material arrays hold the new palette's numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    public void Repaint(SurfaceFrame frame)
    {
        ApplyShallow();
        SetStrengths(frame);
    }

    /// <summary>Gives the shader the strength and tile length of each ground material.</summary>
    /// <param name="frame">The surface's frame.</param>
    private void SetStrengths(SurfaceFrame frame)
    {
        var parameters = new Vector4[9];
        var strengths = new float[9];
        for (int index = 0; index < TerrainMaterials.All.Length; index++)
        {
            TerrainMaterial ground = TerrainMaterials.All[index];
            parameters[index + 1] = new Vector4((float)TerrainMaterials.PeriodOf(ground, frame.WorldWidth, frame.Wraps), (float)ground.Pattern, (float)TerrainMaterials.XPeriodOf(ground, frame.WorldWidth, frame.Wraps), 0f);
            strengths[index + 1] = (float)ground.Strength;
        }

        material.SetShaderParameter("material_params", parameters);
        material.SetShaderParameter("material_strength", strengths);
    }

    /// <summary>Gives the shader the shallow water's width, tint and strength.</summary>
    private void ApplyShallow()
    {
        material.SetShaderParameter("shore_width", LookSwitches.IsOn(LookEffect.Shallow) ? (float)SeaLook.ShallowWidth : 0f);
        material.SetShaderParameter("shallow_tint", TerrainUniforms.SourceColorOf(SeaLook.ShallowTint));
        material.SetShaderParameter("shallow_strength", (float)SeaLook.ShallowStrength);
    }
}
