using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>A layer of nodes that stands on the drawn ground.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="MapScene"/> move every layer when the relief changes, whatever the layer draws.</para>
/// <para>When to use: Implement it on a layer, and add the layer with <see cref="MapScene.AddLayer"/>.</para>
/// <para>Expected outcome: <see cref="Refresh"/> puts the layer's nodes on the new ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface IGroundLayer
{
    /// <summary>Puts the layer on the ground again.</summary>
    /// <remarks>
    /// <para>Purpose: The relief changed, so every height changed.</para>
    /// <para>When to use: After the relief changes, on the main thread.</para>
    /// <para>Expected outcome: Every node stands on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    void Refresh(DrawnGround ground);
}
