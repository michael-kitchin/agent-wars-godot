namespace AgentWars.Presentation.Panels;

/// <summary>A chip under the selection panel's hex code.</summary>
/// <remarks>
/// <para>Purpose: Terrain, weather, tech tier, production and home or neutral ground, each only when it applies, in the reference's order.</para>
/// <para>When to use: Listed by <see cref="SelectionPanelModel.Chips"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind of chip: terrain, weather, tech, production, home, enemy-home or neutral.</param>
/// <param name="Text">The words.</param>
/// <param name="Icon">The picture before the words, or none.</param>
public sealed record PanelChip(string Kind, string Text, Tooltips.TipIcon Icon = Tooltips.TipIcon.None);
