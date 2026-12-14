using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Prompts;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Options;

/// <summary>Writes the Best Options This Turn table and the operational map section that holds it.</summary>
/// <remarks>
/// <para>Purpose: Ports the table half of <c>briefingMapSection.ts</c>, <c>briefingTables.ts</c> and the row ranking of <c>possibleUnitActionsTableAssembly.ts</c>: each unit keeps its five best rows, rows with the same action and target are grouped, and the Odds cell is asked of the caller.</para>
/// <para>When to use: Once for each consultation prompt.</para>
/// <para>Expected outcome: The section text from <c>## Operational Map</c> to the end of the table.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BestOptionsTable
{
    /// <summary>The rows each unit keeps.</summary>
    public const int RowsPerUnit = 5;

    private static readonly string[] DisplayOrder = [OptionRows.AirStrike, OptionRows.AirDrop, "ranged", OptionRows.Advance, OptionRows.Approach, OptionRows.Ferry, OptionRows.MoveMelee];

    private static readonly string[] Headers = ["Unit IDs", "Action", "Target Hexes", "Target Units", "Target Infrastructure", "Odds"];

    /// <summary>Writes the operational map with its table of options.</summary>
    /// <remarks>
    /// <para>Purpose: The map window shows every hex that a row targets, and the table follows the map.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section, ending after the table and a line feed, or after the map when no unit has an option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="plan">The campaign plan, or null when standing orders are off.</param>
    /// <param name="mentionGetMap">True to tell the model that get_map shows more.</param>
    /// <param name="odds">Writes the Odds cell for an action, its units and its target.</param>
    public static string Section(CommanderView view, CampaignPlan? plan, bool mentionGetMap, Func<string, IEnumerable<string>, HexCell, string> odds)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(odds);
        ImmutableArray<OptionTableRow> rows = OptionRows.Collect(ActionIndex.For(view), plan);
        string map = Map.OperationalMapSection.Build(view, rows.Select(row => row.Target), mentionGetMap);
        string table = Table(view, rows, odds);
        return table.Length == 0 ? map : $"{map}### {SectionHeadings.BestOptionsThisTurn}\n\n{table}\n";
    }

    /// <summary>Writes the table.</summary>
    /// <param name="view">The seat's view.</param>
    /// <param name="rows">The merged rows.</param>
    /// <param name="odds">Writes the Odds cell.</param>
    public static string Table(CommanderView view, ImmutableArray<OptionTableRow> rows, Func<string, IEnumerable<string>, HexCell, string> odds)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(odds);
        if (rows.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        List<(List<string> Units, string Action, HexCell Target, string Code, string Enemy, string Infra)> groups = [];
        Dictionary<(string, string, string, string), int> seen = [];
        foreach (OptionTableRow row in TopRows(rows))
        {
            string code = view.Codes.Code(row.Target);
            string enemy = row.EnemySummary.Replace('|', ' ');
            foreach (string action in Labels(row.Actions))
            {
                string infra = InfrastructureCell(row, action);
                if (seen.TryGetValue((action, code, enemy, infra), out int at))
                {
                    if (!groups[at].Units.Contains(row.UnitId))
                    {
                        groups[at].Units.Add(row.UnitId);
                    }

                    continue;
                }

                seen[(action, code, enemy, infra)] = groups.Count;
                groups.Add(([row.UnitId], action, row.Target, code, enemy, infra));
            }
        }

        IReadOnlyList<IReadOnlyList<object?>> body = [.. groups.Select(group => (IReadOnlyList<object?>)[string.Join(", ", group.Units), group.Action, group.Code, group.Enemy, group.Infra, odds(group.Action, group.Units, group.Target)])];
        return string.Join('\n', MarkdownTables.Lines(Headers, body));
    }

    /// <summary>Keeps the five best rows of each unit, the units in the order of their IDs.</summary>
    /// <param name="rows">The merged rows.</param>
    public static IEnumerable<OptionTableRow> TopRows(IEnumerable<OptionTableRow> rows) => rows
        .GroupBy(row => row.UnitId)
        .OrderBy(group => UnitId.TryParse(group.Key), Comparer<UnitId?>.Default)
        .SelectMany(group => group.OrderBy(row => row, Comparer<OptionTableRow>.Create(Compare)).Take(RowsPerUnit));

    /// <summary>Splits an action list into the labels the table shows.</summary>
    /// <param name="actions">The merged row's actions.</param>
    public static IReadOnlyList<string> Labels(string actions)
    {
        List<string> found = [];
        foreach (string token in actions.Split(','))
        {
            string trimmed = token.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            string label = Canonical(trimmed);
            if (!found.Contains(label))
            {
                found.Add(label);
            }
        }

        List<string> ordered = [.. DisplayOrder.Where(found.Contains)];
        ordered.AddRange(found.Where(label => !ordered.Contains(label)));
        return ordered.Count > 0 ? ordered : [actions];
    }

    private static string Canonical(string token) => token switch
    {
        OptionRows.AirStrike or "air_strike" => OptionRows.AirStrike,
        OptionRows.AirDrop => OptionRows.AirDrop,
        OptionRows.Ranged or "ranged" => "ranged",
        OptionRows.Advance => OptionRows.Advance,
        OptionRows.Approach => OptionRows.Approach,
        OptionRows.Ferry => OptionRows.Ferry,
        OptionRows.MoveMelee or "move" or "melee" => OptionRows.MoveMelee,
        _ => token,
    };

    private static string InfrastructureCell(OptionTableRow row, string action)
    {
        string text = row.Features.Replace('|', ' ');
        if (action == OptionRows.AirStrike)
        {
            int cut = text.IndexOf("; strike:", StringComparison.Ordinal);
            if (cut >= 0)
            {
                text = text[..cut];
            }
        }

        text = text.Trim();
        return text.Length > 0 ? text : ActionIndex.Dash;
    }

    private static int Compare(OptionTableRow left, OptionTableRow right)
    {
        if (left.EnemyUnitCount != right.EnemyUnitCount)
        {
            return right.EnemyUnitCount.CompareTo(left.EnemyUnitCount);
        }

        int tempo = TempoRank(left).CompareTo(TempoRank(right));
        if (tempo != 0)
        {
            return tempo;
        }

        int urban = UrbanPriority(left);
        int other = UrbanPriority(right);
        if (urban != other)
        {
            return other.CompareTo(urban);
        }

        if (left.Distance != right.Distance)
        {
            return left.Distance.CompareTo(right.Distance);
        }

        int byAction = string.CompareOrdinal(left.Actions, right.Actions);
        return byAction != 0 ? byAction : HexPartition.CompareLocation(left.Target, right.Target);
    }

    private static int UrbanPriority(OptionTableRow row) =>
        row.Actions.Contains(OptionRows.Approach, StringComparison.Ordinal) || row.Actions.Contains(OptionRows.Advance, StringComparison.Ordinal) ? 0 : row.UrbanCells;

    private static int TempoRank(OptionTableRow row)
    {
        if (row.Actions.Contains(OptionRows.AirStrike, StringComparison.Ordinal) || row.Actions.Contains(OptionRows.AirDrop, StringComparison.Ordinal))
        {
            return 0;
        }

        return row.Actions.Contains("ranged", StringComparison.Ordinal) ? 1 : 2;
    }
}
