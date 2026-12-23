namespace AgentWars.Godot.Terrain;

/// <summary>A layer that takes its colors from the map palette.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="MapScene"/> recolor every layer when the palette changes, without loading the map's data again.</para>
/// <para>When to use: Implement it on a layer that is also added with <see cref="MapScene.AddLayer"/>.</para>
/// <para>Expected outcome: <see cref="Repaint"/> recolors what the layer has built from the palette in force.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface IPaletteLayer
{
    /// <summary>Colors the layer again.</summary>
    /// <remarks>
    /// <para>Purpose: The palette changed.</para>
    /// <para>When to use: On the main thread, after the palette changed.</para>
    /// <para>Expected outcome: The layer draws with the palette in force. A layer that holds no built nodes yet does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void Repaint();
}
