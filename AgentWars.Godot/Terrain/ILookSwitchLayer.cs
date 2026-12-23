namespace AgentWars.Godot.Terrain;

/// <summary>A layer that shows one of the map's visual effects.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="MapScene"/> tell every layer that a MAP EFFECTS row changed, so the layer shows or hides its effect without a reload.</para>
/// <para>When to use: Implement it on a layer that is also added with <see cref="MapScene.AddLayer"/>.</para>
/// <para>Expected outcome: <see cref="ApplySwitches"/> makes the layer follow <see cref="LookSwitches"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface ILookSwitchLayer
{
    /// <summary>Follows the switches again.</summary>
    /// <remarks>
    /// <para>Purpose: A MAP EFFECTS row changed.</para>
    /// <para>When to use: On the main thread, after <see cref="LookSwitches.Changed"/>.</para>
    /// <para>Expected outcome: The layer shows the effects that are on and hides the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void ApplySwitches();
}
