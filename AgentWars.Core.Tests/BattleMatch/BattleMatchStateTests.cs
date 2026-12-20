using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Rebuilds the state of every step of the exported matches with battles and compares it with the tables it came from.</summary>
/// <remarks>
/// <para>Purpose: Proves the reader of the exported tables and the comparison against each other, for the tables that a battle adds, before any rule is compared with them.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every step's tables, rebuilt into a state and compared with the same tables, give no difference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleMatchStateTests
{
    /// <summary>Opens a match: its map and its opening state.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the start between the tests.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The map and the state from the match's setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    internal static (GameMap Map, MatchState Start) Open(ExportedAiMatch match) =>
        CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32(), GameSize.Small, match.Setup.GetProperty("fog").GetBoolean());

    /// <summary>The tables of every step, rebuilt and compared.</summary>
    /// <remarks>
    /// <para>Purpose: Finds what the builder drops or loads as something else.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EveryStepsTablesRebuildIntoThemselves()
    {
        List<string> differences = [];
        foreach (string name in ExportedBattleMatch.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleMatch.Match(name);
            (GameMap map, MatchState start) = Open(match);
            string[] names = AiStates.NamesOf(match);
            for (int index = 0; index < match.Steps.Length; index++)
            {
                ExportedAiStep step = match.Steps[index];
                MatchState state = AiStates.Build(map, start, names, step.After);
                differences.AddRange(AiComparison.Differences($"{name} step {index} {step.Kind}", map, state, names, step.After, AiComparison.AllTables));
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: {string.Join(" || ", differences.Take(6))}");
    }

    /// <summary>A changed battle broadcast or turn note is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison of the battle broadcasts and of the notes that name a battle can fail: the tables of the last step are rebuilt, and one row on the reference's side is changed.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference before the change, one in the changed table after it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedBattleRowIsReported()
    {
        ExportedAiMatch match = ExportedBattleMatch.Match(ExportedBattleMatch.MatchNames[0]);
        (GameMap map, MatchState start) = Open(match);
        string[] names = AiStates.NamesOf(match);
        AiTables tables = match.Steps[^1].After;
        MatchState state = AiStates.Build(map, start, names, tables);
        Assert.Empty(AiComparison.Differences("campaign", map, state, names, tables, ["propaganda", "turn_notes"]));

        Assert.NotEmpty(AiComparison.Differences("campaign", map, state, names, Changed(tables, "commander_propaganda", row => !string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id")), "body"), ["propaganda"]));
        Assert.NotEmpty(AiComparison.Differences("campaign", map, state, names, Changed(tables, "turn_notes_history", row => AiStates.Text(row, "scope") == "strategic" && !string.IsNullOrEmpty(AiStates.OptionalText(row, "battle_id")), "own_loss_json"), ["turn_notes"]));
        Assert.NotEmpty(AiComparison.Differences("campaign", map, state, names, Changed(tables, "turn_notes_history", row => AiStates.Text(row, "scope") == "tactical" && !string.IsNullOrEmpty(AiStates.OptionalText(row, "strategy_text")), "strategy_text"), ["turn_notes"]));
    }

    /// <summary>Copies the tables with one text column of the first matching row changed.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the changed reference side of a can-fail test.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The tables with one row changed.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no row matches.</para>
    /// </remarks>
    /// <param name="tables">The tables.</param>
    /// <param name="table">The table's name.</param>
    /// <param name="match">Chooses the row.</param>
    /// <param name="column">The text column to change.</param>
    internal static AiTables Changed(AiTables tables, string table, Func<JsonElement, bool> match, string column)
    {
        System.Collections.Immutable.ImmutableArray<JsonElement> rows = tables.Of(table);
        int index = rows.ToList().FindIndex(row => match(row));
        Assert.True(index >= 0, $"No {table} row to change.");
        JsonObject changed = JsonNode.Parse(rows[index].GetRawText())?.AsObject() ?? throw new InvalidOperationException("No row.");
        changed[column] = (changed[column]?.GetValue<string>() ?? string.Empty) + " changed";
        using JsonDocument document = JsonDocument.Parse(changed.ToJsonString());
        return tables with { Rows = tables.Rows.SetItem(table, rows.SetItem(index, document.RootElement.Clone())) };
    }
}
