namespace AgentWars.Presentation.Panels;

/// <summary>A chip under the selection panel's hex code.</summary>
/// <remarks>
/// <para>Purpose: Terrain and home or neutral ground, each only when it applies. The weather, tech and production chips come with hex tooltips.</para>
/// <para>When to use: Listed by <see cref="SelectionPanelModel.Chips"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind of chip: terrain, home, enemy-home or neutral.</param>
/// <param name="Text">The words.</param>
public sealed record PanelChip(string Kind, string Text);
