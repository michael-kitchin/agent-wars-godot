using System.Collections.Immutable;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>The rows of the terrain legend.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's legend: one row for each terrain kind, then Urban, Rubble and Fortified. The chips are the map's own ground colors from <c>TerrainPalette</c>, so the legend always matches the map. The reference's list of map themes is left out.</para>
/// <para>When to use: By the legend panel, once.</para>
/// <para>Expected outcome: Eleven rows in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainLegend
{
    /// <summary>The legend's rows.</summary>
    /// <remarks>
    /// <para>Purpose: Water, Coastal, Wetlands, Plains, Forest, Mountain, Desert, Arctic, Urban, Rubble and Fortified.</para>
    /// <para>When to use: When the legend is built.</para>
    /// <para>Expected outcome: The same rows every time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<LegendRow> Rows { get; } =
    [
        new("Water", TipIcon.SwatchWater),
        new("Coastal", TipIcon.SwatchCoastal),
        new("Wetlands", TipIcon.SwatchWetlands),
        new("Plains", TipIcon.SwatchPlains),
        new("Forest", TipIcon.SwatchForest),
        new("Mountain", TipIcon.SwatchMountain),
        new("Desert", TipIcon.SwatchDesert),
        new("Arctic", TipIcon.SwatchArctic),
        new("Urban", TipIcon.SwatchUrban),
        new("Rubble", TipIcon.SwatchRubble),
        new("Fortified", TipIcon.SwatchUrban, Ticks: true),
    ];
}
