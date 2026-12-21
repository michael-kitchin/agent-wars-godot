using System.Collections.Immutable;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>One difference between a loaded run and an uninterrupted one that is allowed on purpose.</summary>
/// <remarks>
/// <para>Purpose: Names a difference and the reason that it is allowed, so that nothing else may differ.</para>
/// <para>When to use: In <see cref="ResumeDifferences.Allowed"/>, the one list.</para>
/// <para>Expected outcome: Each entry says where the difference is and why it exists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Where">The member or record, with the turn when only one turn differs.</param>
/// <param name="Why">The reason that the difference exists.</param>
internal sealed record AllowedDifference(string Where, string Why);

/// <summary>The differences that a load may make, and the comparison that leaves out exactly those.</summary>
/// <remarks>
/// <para>Purpose: A load brings back the state of the file, and it may not bring back what was never in it. This class is the one list of what may differ, and compares two final states and two files with those members taken out of both sides by exact member and turn.</para>
/// <para>When to use: By <see cref="ResumedRun"/> after a loaded run ended.</para>
/// <para>Expected outcome: An empty list when the loaded run ended as the uninterrupted one did. Otherwise the first difference of each kind, as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ResumeDifferences
{
    /// <summary>The differences that are allowed.</summary>
    /// <remarks>
    /// <para>Purpose: The single place to read what a load may change, and why.</para>
    /// <para>When to use: Read by people and by the test that proves the list is applied.</para>
    /// <para>Expected outcome: Each entry is taken out of both sides before comparing. A new entry needs a reason that an owner of the save format can accept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<AllowedDifference> Allowed { get; } =
    [
        new("game_config key match_id", "Each match that is made or copied gets its own ID, and a load of a copy makes one."),
        new("UnitsLost and the hexes taken in the statistics of the first turn record after the load", "The turn before the load is not in memory, so the host cannot count what was lost or taken during it. The reference does the same."),
        new("One more match_loaded record in the history", "It records the load."),
        new("The row number of the rows of res_s_build_queue, res_s_hire_orders, ai_callback_subscriptions and commander_propaganda", "The file gives a number to each row as it rewrites the table, so it counts the writes that the file saw, and the state does not hold it. The rows of these tables are therefore compared in sorted order, because the order that the file lists them in is the order of that number, which follows which seat's write came first. The order itself is compared through the state."),
    ];

    /// <summary>The tables whose first column is a number that the file gives to each row.</summary>
    /// <remarks>
    /// <para>Purpose: Names the row numbers that <see cref="Allowed"/> leaves out of the comparison of tables.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: The table and the name of its first column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string> RowNumberColumns = new(StringComparer.Ordinal)
    {
        ["res_s_build_queue"] = "id",
        ["res_s_hire_orders"] = "id",
        ["ai_callback_subscriptions"] = "id",
        ["commander_propaganda"] = "propaganda_id",
    };

    /// <summary>Takes the allowed members out of a state.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves exactly the members of the list out of the comparison, by member and by turn, and nothing else.</para>
    /// <para>When to use: On both final states, with the turn that the load opened on.</para>
    /// <para>Expected outcome: The state without UnitsLost in the statistics of the first record after the load, and without the hexes taken of that record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The final state.</param>
    /// <param name="openTurns">The turn that each load opened on. The record of each is the one for the next turn.</param>
    public static MatchState Normalize(MatchState state, IReadOnlyCollection<int> openTurns)
    {
        ArgumentNullException.ThrowIfNull(state);
        HashSet<int> records = [.. openTurns.Select(turn => turn + 1)];
        return state with
        {
            Statistics = state.Statistics with
            {
                Sides = [.. state.Statistics.Sides.Select(side => records.Contains(side.TurnNumber) ? side with { UnitsLost = null } : side)],
                Taken = [.. state.Statistics.Taken.Where(taken => !records.Contains(taken.TurnNumber))],
            },
        };
    }

    /// <summary>Compares two final states.</summary>
    /// <remarks>
    /// <para>Purpose: The state of a loaded run must be the state of the uninterrupted run.</para>
    /// <para>When to use: After both runs ended.</para>
    /// <para>Expected outcome: Null when equal once the allowed members are left out, otherwise the path of the first difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The final state of the uninterrupted run.</param>
    /// <param name="actual">The final state of the loaded run.</param>
    /// <param name="openTurns">The turn that each load opened on.</param>
    public static string? Compare(MatchState expected, MatchState actual, IReadOnlyCollection<int> openTurns) =>
        StateWalker.FirstDifference(Normalize(expected, openTurns), Normalize(actual, openTurns));

    /// <summary>Compares the tables of two files.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that what is on disk is the same, which the states alone do not show.</para>
    /// <para>When to use: After both files were closed.</para>
    /// <para>Expected outcome: An empty list when every table has the same rows once the allowed ones are left out. Otherwise one text for each table that differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The tables of the uninterrupted run's file.</param>
    /// <param name="actual">The tables of the loaded run's file.</param>
    /// <param name="openTurns">The turn that each load opened on.</param>
    public static IReadOnlyList<string> CompareTables(SortedDictionary<string, List<string>> expected, SortedDictionary<string, List<string>> actual, IReadOnlyCollection<int> openTurns)
    {
        List<string> problems = [];
        foreach (string name in expected.Keys.Union(actual.Keys).Order(StringComparer.Ordinal))
        {
            ImmutableArray<string> left = Rows(expected, name, openTurns);
            ImmutableArray<string> right = Rows(actual, name, openTurns);
            if (!left.SequenceEqual(right, StringComparer.Ordinal))
            {
                string first = left.Except(right).Concat(right.Except(left)).FirstOrDefault() ?? SameRowsInAnotherOrder(left, right);
                problems.Add($"Table {name} differs ({left.Length} rows against {right.Length}), first: {first}");
            }
        }

        return problems;
    }

    /// <summary>Lists the rows of one table that count.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the allowed rows and columns out of a table.</para>
    /// <para>When to use: By <see cref="CompareTables"/>.</para>
    /// <para>Expected outcome: The rows, with the match ID gone from <c>game_config</c>, and the statistics rows of the first record after the load without UnitsLost and hexes taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tables">The tables of a file.</param>
    /// <param name="name">The table.</param>
    /// <param name="openTurns">The turn that each load opened on.</param>
    private static ImmutableArray<string> Rows(SortedDictionary<string, List<string>> tables, string name, IReadOnlyCollection<int> openTurns)
    {
        IEnumerable<string> rows = tables.TryGetValue(name, out List<string>? found) ? found : [];
        if (RowNumberColumns.TryGetValue(name, out string? column))
        {
            rows = rows.Select(row => row.StartsWith(column + "=", StringComparison.Ordinal) ? row[(row.IndexOf('|', StringComparison.Ordinal) + 1)..] : row).Order(StringComparer.Ordinal);
        }

        if (name == "game_config")
        {
            rows = rows.Where(row => !row.StartsWith("key=match_id|", StringComparison.Ordinal));
        }

        return [.. rows.Select(row => name == "statistics_history" ? Statistics(row, openTurns) : row).Where(row => row.Length > 0)];
    }

    /// <summary>Takes the allowed members out of one statistics row.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the allowed difference of the statistics to the stored form.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: The row, without its lost units count when it is a side record of the record after the load, and empty when it is a hexes taken record of that turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row text.</param>
    /// <param name="openTurns">The turn that each load opened on.</param>
    /// <summary>Describes two row lists that hold the same rows in a different order.</summary>
    /// <remarks>
    /// <para>Purpose: A message of "3 rows against 3" says nothing, and the order is the whole difference.</para>
    /// <para>When to use: When the rows of a table differ but no row is missing on either side.</para>
    /// <para>Expected outcome: The first place where the lists differ, with both rows cut to 200 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The expected rows.</param>
    /// <param name="right">The rows after the load.</param>
    private static string SameRowsInAnotherOrder(ImmutableArray<string> left, ImmutableArray<string> right)
    {
        int at = 0;
        while (at < left.Length && at < right.Length && string.Equals(left[at], right[at], StringComparison.Ordinal))
        {
            at++;
        }

        string Cut(ImmutableArray<string> rows) => at < rows.Length ? (rows[at].Length > 200 ? rows[at][..200] : rows[at]) : "(no row)";
        return $"the same rows in another order, row {(at + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)} is `{Cut(left)}` in the first run and `{Cut(right)}` after the load";
    }

    private static string Statistics(string row, IReadOnlyCollection<int> openTurns)
    {
        if (!openTurns.Any(turn => row.Contains($"turn_number={turn + 1}|", StringComparison.Ordinal)))
        {
            return row;
        }

        return row.StartsWith("kind=taken|", StringComparison.Ordinal) ? string.Empty : UnitsLostText().Replace(row, string.Empty);
    }

    /// <summary>Finds the lost units member in a stored side record.</summary>
    /// <remarks>
    /// <para>Purpose: Removes exactly that member, with its comma, from the stored JSON.</para>
    /// <para>When to use: By <see cref="Statistics"/>.</para>
    /// <para>Expected outcome: A pattern for <c>,"UnitsLost":5</c>, <c>"UnitsLost":5,</c> or <c>"UnitsLost":null</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [System.Text.RegularExpressions.GeneratedRegex("""(,"unitsLost":(\d+|null))|("unitsLost":(\d+|null),)""", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex UnitsLostText();
}
