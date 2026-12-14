using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>One row of the terrain legend.</summary>
/// <remarks>
/// <para>Purpose: A chip and a word, as the reference's legend rows are.</para>
/// <para>When to use: Returned by <see cref="TerrainLegend"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The word beside the chip.</param>
/// <param name="Swatch">The chip's picture. It is the one that the tooltips use, so a chip always matches the map.</param>
/// <param name="Ticks">Whether the fortification ticks are drawn on the chip.</param>
public readonly record struct LegendRow(string Label, TipIcon Swatch, bool Ticks = false);
