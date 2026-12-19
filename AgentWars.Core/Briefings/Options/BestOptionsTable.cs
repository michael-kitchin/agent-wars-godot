using System.Collections.Immutable;
using AgentWars.Core.Battles;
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

    /// <summary>The order in which the actions of a merged row are shown.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the order of the action labels in the Action column, with air actions first and plain moves last.</para>
    /// <para>When to use: By <see cref="Labels"/> when it sorts the labels of one row.</para>
    /// <para>Expected outcome: The action names from air strike to move or melee. Labels not named here follow in the order found.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] DisplayOrder = [OptionRows.AirStrike, OptionRows.AirDrop, "ranged", OptionRows.Advance, OptionRows.Approach, OptionRows.Ferry, OptionRows.MoveMelee];

    /// <summary>The column headers of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the six columns of the Best Options This Turn table.</para>
    /// <para>When to use: By <see cref="Table"/> when it writes the table lines.</para>
    /// <para>Expected outcome: Six header texts, from Unit IDs to Odds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
        return Table(view.Codes.Code, rows, odds, false);
    }

    /// <summary>Writes the table with any source of hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: A tactical battle writes the same table with the codes of its own area and its sub-unit IDs.</para>
    /// <para>When to use: By the strategic <see cref="Table(CommanderView, ImmutableArray{OptionTableRow}, Func{string, IEnumerable{string}, HexCell, string})"/> and the battle briefing.</para>
    /// <para>Expected outcome: The table text, or an empty text when no unit has an option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codeOf">Gives the code of a cell.</param>
    /// <param name="rows">The merged rows.</param>
    /// <param name="odds">Writes the Odds cell.</param>
    /// <param name="battle">True when the unit IDs are sub-unit IDs.</param>
    public static string Table(Func<HexCell, string> codeOf, ImmutableArray<OptionTableRow> rows, Func<string, IEnumerable<string>, HexCell, string> odds, bool battle)
    {
        ArgumentNullException.ThrowIfNull(codeOf);
        ArgumentNullException.ThrowIfNull(odds);
        if (rows.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        List<(List<string> Units, string Action, HexCell Target, string Code, string Enemy, string Infra)> groups = [];
        Dictionary<(string, string, string, string), int> seen = [];
        foreach (OptionTableRow row in TopRows(rows, battle))
        {
            string code = codeOf(row.Target);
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
    /// <param name="battle">True when the unit IDs are sub-unit IDs.</param>
    public static IEnumerable<OptionTableRow> TopRows(IEnumerable<OptionTableRow> rows, bool battle = false)
    {
        IEnumerable<IGrouping<string, OptionTableRow>> groups = rows.GroupBy(row => row.UnitId);
        IEnumerable<IGrouping<string, OptionTableRow>> ordered = battle
            ? groups.OrderBy(group => SubUnitId.TryParse(group.Key), Comparer<SubUnitId?>.Default)
            : groups.OrderBy(group => UnitId.TryParse(group.Key), Comparer<UnitId?>.Default);
        return ordered.SelectMany(group => group.OrderBy(row => row, Comparer<OptionTableRow>.Create(Compare)).Take(RowsPerUnit));
    }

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

    /// <summary>Maps an action token to the label the table shows.</summary>
    /// <remarks>
    /// <para>Purpose: Merged rows name actions with several spellings, such as the old air strike token and move or melee, and the table shows one label for each.</para>
    /// <para>When to use: By <see cref="Labels"/> for each token of a row's action list.</para>
    /// <para>Expected outcome: The shared label, or the token itself when it is not a known action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="token">One trimmed action token.</param>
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

    /// <summary>Writes the Target Infrastructure cell of a row.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the row's features, makes them safe for a table cell and, for an air strike, drops the strike kinds that follow the infrastructure.</para>
    /// <para>When to use: By <see cref="Table"/> for each action label of each row.</para>
    /// <para>Expected outcome: The cell text, or the dash when nothing is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The merged row.</param>
    /// <param name="action">The action label that the cell is for.</param>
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

    /// <summary>Orders two rows of one unit, best first.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks a unit's rows by the enemy units at the target, then tempo, then city priority, then distance, then action name and location, so the same rows survive the cut to five.</para>
    /// <para>When to use: By <see cref="TopRows"/> as the comparison of each unit's sort.</para>
    /// <para>Expected outcome: A negative number when the left row is better, a positive number when the right row is better, and zero only when every key ties.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first row.</param>
    /// <param name="right">The second row.</param>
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
        return byAction != 0 ? byAction : CompareRoundedLocation(left.Target, right.Target);
    }

    /// <summary>Compares two target hexes by their centers rounded to two decimals, then by their text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference breaks a tie of two rows with its coordinate map, whose centers are rounded to two decimals with <c>Math.round</c>, so two nearby hexes can share a latitude and a longitude and then compare by their text. Tactical cells are small enough for that to happen often.</para>
    /// <para>When to use: By <see cref="Compare"/> as the last key.</para>
    /// <para>Expected outcome: A negative number when the left hex sorts first, a positive number when the right one does, zero for the same hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first hex.</param>
    /// <param name="right">The second hex.</param>
    private static int CompareRoundedLocation(HexCell left, HexCell right)
    {
        LatLng a = HexGrid.Center(left);
        LatLng b = HexGrid.Center(right);
        double latA = Math.Floor((a.Latitude * 100) + 0.5);
        double latB = Math.Floor((b.Latitude * 100) + 0.5);
        if (latA != latB)
        {
            return latA < latB ? -1 : 1;
        }

        double lngA = Math.Floor((a.Longitude * 100) + 0.5);
        double lngB = Math.Floor((b.Longitude * 100) + 0.5);
        if (lngA != lngB)
        {
            return lngA < lngB ? -1 : 1;
        }

        return string.CompareOrdinal(left.ToString(), right.ToString());
    }

    /// <summary>Gives the city cell count that counts for ranking a row.</summary>
    /// <remarks>
    /// <para>Purpose: Rows that approach or advance rank on distance and not on the city they head for, so their city count is ignored.</para>
    /// <para>When to use: By <see cref="Compare"/> for the city priority key.</para>
    /// <para>Expected outcome: Zero for a row that approaches or advances, otherwise the row's city cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row to rank.</param>
    private static int UrbanPriority(OptionTableRow row) =>
        row.Actions.Contains(OptionRows.Approach, StringComparison.Ordinal) || row.Actions.Contains(OptionRows.Advance, StringComparison.Ordinal) ? 0 : row.UrbanCells;

    /// <summary>Ranks how quickly a row's action takes effect.</summary>
    /// <remarks>
    /// <para>Purpose: Air strikes and drops act at once, ranged fire acts next, and moves follow.</para>
    /// <para>When to use: By <see cref="Compare"/> for the tempo key.</para>
    /// <para>Expected outcome: 0 for a row with an air strike or air drop, 1 for one with ranged fire, otherwise 2. A lower number ranks first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row to rank.</param>
    private static int TempoRank(OptionTableRow row)
    {
        if (row.Actions.Contains(OptionRows.AirStrike, StringComparison.Ordinal) || row.Actions.Contains(OptionRows.AirDrop, StringComparison.Ordinal))
        {
            return 0;
        }

        return row.Actions.Contains("ranged", StringComparison.Ordinal) ? 1 : 2;
    }
}
