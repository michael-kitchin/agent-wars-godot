using System.Collections.Immutable;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Briefings.Map;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Writes the Operational Map section of a battle briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTacticalOperationalMapSectionMarkdown</c>: the cells around the units and the listed targets, a line for units on featured cells, and the Best Options table.</para>
/// <para>When to use: Once for each battle consultation, after the unit status and the attention flags.</para>
/// <para>Expected outcome: The section text without its heading, ending after the table.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOperationalMap
{
    /// <summary>Writes the section.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the whole battle when the window would cover it, or the window with a line that says how many cells are shown.</para>
    /// <para>When to use: By the battle briefing.</para>
    /// <para>Expected outcome: The section, trimmed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="rows">The merged Best Options rows.</param>
    /// <param name="mentionGetMap">True to tell the model that get_map shows more.</param>
    public static string Build(BattleView view, ImmutableArray<OptionTableRow> rows, bool mentionGetMap)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Writing the operational map of battle {0}", view.Battle.Id);
        ImmutableArray<HexCell> window = BattleMapWindow.Select(view.Area, view.Units.Select(unit => unit.Cell), rows.IsDefault ? [] : rows.Select(row => row.Target));
        bool cropped = window.Length < view.Area.Cells.Length;
        RenderedMap drawn = BattleMapWindow.Draw(view, window);
        string shown = cropped
            ? $"Shown: {window.Length} of {view.Area.Cells.Length} cells around your units and the listed targets.{(mentionGetMap ? " Call get_map(center, radius) for cells outside this window." : string.Empty)}\n\n"
            : string.Empty;
        string displaced = drawn.Displaced.Count > 0 ? $"\n\nUnits at featured hexes: {string.Join(", ", drawn.Displaced.Select(item => $"{item.Code}({item.Feature})"))}" : string.Empty;
        var odds = new BattleOdds(view);
        string table = BestOptionsTable.Table(cell => view.Area.TryCode(cell) ?? string.Empty, rows, odds.Resolve, true);
        string options = table.Length > 0 ? $"### {SectionHeadings.BestOptionsThisTurn}\n\n{table}\n" : string.Empty;
        return $"{shown}```\n{drawn.Text}\n```{displaced}\n\n{options}".Trim();
    }
}
