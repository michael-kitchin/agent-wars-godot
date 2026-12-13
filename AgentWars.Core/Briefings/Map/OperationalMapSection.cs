using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Briefings.Map;

/// <summary>Writes the Operational Map section of the briefing.</summary>
/// <remarks>
/// <para>Purpose: Ported from <c>buildStrategicOperationalMapSectionMarkdown</c>. The table of best options that follows the map in the reference is written by the code that builds that table.</para>
/// <para>When to use: By the briefing, once for each consultation.</para>
/// <para>Expected outcome: The heading, the Shown line when the map is cropped, the drawings and the displaced features line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationalMapSection
{
    /// <summary>Writes the section without its table of options.</summary>
    /// <remarks>
    /// <para>Purpose: The window includes the hexes the listed options target, so the caller passes them.</para>
    /// <para>When to use: When building the briefing.</para>
    /// <para>Expected outcome: The section text, which ends with a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="targets">The hexes that the options target.</param>
    /// <param name="mentionGetMap">True when the get_map tool is offered.</param>
    public static string Build(CommanderView view, IEnumerable<HexCell> targets, bool mentionGetMap)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(targets);
        GameLog.Debug("Writing the operational map section");
        string heading = $"## {SectionHeadings.OperationalMap}";
        if (view.Units.IsDefaultOrEmpty)
        {
            return $"{heading}\n\n(No units — map not rendered.)\n";
        }

        ImmutableArray<HexCell> mapCells = [.. view.Map.Hexes.Keys];
        ImmutableArray<HexCell> window = StrategicMapWindow.Select(
            mapCells,
            view.Units.Where(unit => unit.Owner.Seat == view.Seat).Select(unit => unit.Cell).Concat(StrategicMapWindow.VisibleEnemyCells(view)),
            StrategicMapWindow.ControlledCityCells(view).Concat(targets));
        int patchCount = StrategicMapWindow.Patches(window).Length;
        (string blocks, string displaced) = StrategicMapWindow.Render(view, window);
        string shown = window.Length < mapCells.Length ? StrategicMapWindow.ShownLine(window.Length, mapCells.Length, patchCount, mentionGetMap) : string.Empty;
        string shownBlock = shown.Length > 0 ? $"{shown}\n\n" : string.Empty;
        string displacedGap = displaced.Length > 0 ? $"\n\n{displaced}" : string.Empty;
        return $"{heading}\n\n{shownBlock}{blocks}{displacedGap}\n\n";
    }
}
