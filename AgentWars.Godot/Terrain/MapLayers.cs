namespace AgentWars.Godot.Terrain;

/// <summary>The render layers that the map's parts use.</summary>
/// <remarks>
/// <para>Purpose: A decal falls only on what shares a layer with its cull mask. Everything on the map is on the engine's first layer. The terrain, which holds the water too, is also on a layer of its own, so a piece's ground shadow falls on the ground and the water and on nothing else.</para>
/// <para>When to use: By the terrain's meshes and the pieces' shadows.</para>
/// <para>Expected outcome: Bit masks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MapLayers
{
    /// <summary>The engine's first layer, which everything drawn is on.</summary>
    public const uint Drawn = 1u;

    /// <summary>The layer of the ground and water, which receives the pieces' shadows.</summary>
    public const uint Ground = 1u << 1;
}
