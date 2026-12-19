using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Proves that the comparison of the exported AI tables fails when one value changes.</summary>
/// <remarks>
/// <para>Purpose: A comparison that cannot fail proves nothing. Each test builds the port's state from the tables of one exported turn, checks that it equals them, then changes one value of the reference's side and checks that the difference is reported.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: No difference before the change, and a difference in the changed table after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AiComparisonCanFailTests
{
    /// <summary>Builds the port's state and the tables of the last turn of the <c>europe</c> match.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the setup between the tests.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The map, the state built from the tables after the turn, the seat names and the tables.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, string[] Names, AiTables Tables) Setup()
    {
        ExportedAiMatch match = ExportedAi.Match("europe");
        (GameMap map, MatchState start) = AiStates.Start(match);
        string[] names = AiStates.NamesOf(match);
        AiTables tables = match.Steps.Last(step => step.Kind == "turn").After;
        return (map, AiStates.Build(map, start, names, tables), names, tables);
    }

    /// <summary>Changes one column of one row of an exported table.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the reference's side differ by exactly one value.</para>
    /// <para>When to use: After <see cref="Setup"/>.</para>
    /// <para>Expected outcome: Tables that equal the originals except for the one column of the one row.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the row is missing.</para>
    /// </remarks>
    /// <param name="tables">The tables.</param>
    /// <param name="table">The table name.</param>
    /// <param name="row">The row's place.</param>
    /// <param name="change">The change, which gets the row as an object.</param>
    private static AiTables Changed(AiTables tables, string table, int row, Action<JsonObject> change)
    {
        ImmutableArray<JsonElement> rows = tables.Of(table);
        JsonObject edited = JsonNode.Parse(rows[row].GetRawText())?.AsObject() ?? throw new InvalidOperationException("The row is not an object.");
        change(edited);
        using JsonDocument document = JsonDocument.Parse(edited.ToJsonString());
        return tables with { Rows = tables.Rows.SetItem(table, rows.SetItem(row, document.RootElement.Clone())) };
    }

    /// <summary>Checks that the unchanged tables give no difference and the changed ones give one.</summary>
    /// <remarks>
    /// <para>Purpose: The shared body of the tests below.</para>
    /// <para>When to use: By each test.</para>
    /// <para>Expected outcome: Passes when the comparison reports the change.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    /// <param name="table">The compared table.</param>
    /// <param name="sourceTable">The exported table that holds the changed row.</param>
    /// <param name="row">The row's place.</param>
    /// <param name="change">The change.</param>
    private static void AssertReported(string table, string sourceTable, int row, Action<JsonObject> change)
    {
        (GameMap map, MatchState state, string[] names, AiTables tables) = Setup();

        Assert.Empty(AiComparison.Differences("europe turn", map, state, names, tables, [table]));
        List<string> found = AiComparison.Differences("europe turn", map, state, names, Changed(tables, sourceTable, row, change), [table]);
        Assert.NotEmpty(found);
        Assert.Contains(table, found[0], StringComparison.Ordinal);
    }

    /// <summary>A changed turn count in a standing order's route is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison of the standing order rows can fail.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A difference in <c>standing_orders</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedStandingOrderIsReported() =>
        AssertReported("standing_orders", "standing_orders", 0, row =>
        {
            JsonObject route = JsonNode.Parse(row["computed_route"]?.GetValue<string>() ?? "{}")?.AsObject() ?? [];
            route["turnsRemaining"] = (route["turnsRemaining"]?.GetValue<int>() ?? 0) + 1;
            row["computed_route"] = route.ToJsonString();
        });

    /// <summary>A changed config value is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison of the commander config can fail.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A difference in <c>commander_config</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedConfigValueIsReported()
    {
        (_, _, _, AiTables tables) = Setup();
        int place = tables.Of("game_config").ToList().FindIndex(row => AiStates.Text(row, "key").StartsWith("ai_last_consultation_turn_", StringComparison.Ordinal));
        AssertReported("commander_config", "game_config", place, row => row["value"] = (int.Parse(row["value"]?.GetValue<string>() ?? "0", System.Globalization.CultureInfo.InvariantCulture) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>A changed knockout reason or doctrine is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison of the seat facts can fail.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A difference in <c>seat_facts</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedSeatFactIsReported() =>
        AssertReported("seat_facts", "seats", 0, row => row["doctrine"] = "changed_doctrine");
}
