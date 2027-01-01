using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Dims the ground and the models of explored hexes that the seat cannot see now.</summary>
/// <remarks>
/// <para>Purpose: Gives the model materials the terrain's cell textures and keeps the dimming switch of the terrain and model materials. Which hexes are dimmed is in the cell looks. The street grid switches its own material with <see cref="Switch"/>.</para>
/// <para>When to use: One for each <see cref="MapScene"/>, after the cell looks and the hints are built.</para>
/// <para>Expected outcome: Dimmed hexes show while the Out of sight dimming switch is on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class DimmingLayer : ILookSwitchLayer
{
    /// <summary>The materials that follow the switch.</summary>
    /// <remarks>
    /// <para>Purpose: The ground and the models are dimmed together.</para>
    /// <para>When to use: By <see cref="ApplySwitches"/>.</para>
    /// <para>Expected outcome: The terrain's material, then the models'.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ShaderMaterial[] _materials;

    /// <summary>Takes the materials to switch.</summary>
    /// <param name="terrain">The built terrain, whose cell textures exist.</param>
    /// <param name="models">The materials of the trees, blocks, rubble and other hints.</param>
    public DimmingLayer(TerrainView terrain, IReadOnlyList<ShaderMaterial> models)
    {
        ShaderMaterial ground = terrain.Material!;
        foreach (ShaderMaterial model in models)
        {
            // The flags texture stays the same object when its pixels are updated, so it is given once.
            model.SetShaderParameter("dim_numbers", ground.GetShaderParameter("cell_numbers"));
            model.SetShaderParameter("dim_flags", ground.GetShaderParameter("cell_flags"));
            model.SetShaderParameter("dim_world_size", ground.GetShaderParameter("world_size"));
            model.SetShaderParameter("dim_wraps", ground.GetShaderParameter("wraps"));
        }

        _materials = [ground, .. models];
        ApplySwitches();
    }

    /// <summary>Gives one material the switch in force.</summary>
    /// <param name="material">A material whose shader includes <c>dimming.gdshaderinc</c>.</param>
    public static void Switch(ShaderMaterial material) => material.SetShaderParameter("dimming_on", LookSwitches.IsOn(LookEffect.Dimming) ? 1f : 0f);

    /// <inheritdoc/>
    public void ApplySwitches()
    {
        foreach (ShaderMaterial material in _materials)
        {
            Switch(material);
        }
    }
}
