using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Reads and applies the final replies that the reference's battle commanders gave.</summary>
/// <remarks>
/// <para>Purpose: Proves that each reply of a recorded battle consultation comes out as the same beat orders, drop reasons, exit flag, callbacks, strategy and broadcast as in the reference, on the state of the step that made it.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: No difference in any consultation.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleReplyTests
{
    /// <summary>Replays every recorded battle consultation that the reference answered.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the orders and reasons of the port with the reference's answer of each step.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Every answered consultation is compared and none differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedBattleAnswerComesOutAsInTheReference()
    {
        List<string> differences = [];
        int replayed = 0;
        int ordered = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "consult"))
            {
                JsonElement answer = step.Json.GetProperty("answer");
                if (!answer.TryGetProperty("success", out JsonElement success) || !success.GetBoolean())
                {
                    continue;
                }

                replayed++;
                List<string> found = Replay(name, map, start, names, step, answer, out bool any);
                ordered += any ? 1 : 0;
                differences.AddRange(found);
            }
        }

        Assert.True(replayed >= 15, $"Only {replayed} consultations were replayed.");
        Assert.True(ordered >= 8, $"Only {ordered} consultations gave orders.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {replayed} consultations:\n{string.Join("\n", differences.Take(25))}");
    }

    /// <summary>Reads and applies the last reply of one recorded consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Compares what the port makes of the reply with the reference's answer.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: The differences found, empty when the answer matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    /// <param name="map">The map.</param>
    /// <param name="start">The start state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="step">The step.</param>
    /// <param name="answer">The recorded answer.</param>
    /// <param name="any">Set to true when the reply gave any order.</param>
    private static List<string> Replay(string name, GameMap map, MatchState start, string[] names, ExportedAiStep step, JsonElement answer, out bool any)
    {
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        string label = $"{name} {seatName} beat {step.Json.GetProperty("beat").GetInt32()}";
        MatchState state = AiStates.Build(map, start, names, step.Before);
        using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
        Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        string system = ExportedBattleAi.Text(step.Json.GetProperty("prompt").EnumerateArray().First(entry => entry[0].GetString() == "system")[1]);
        ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(system));
        var workspace = new ConsultWorkspace(map, state with { Battle = battle }, seat);
        BattleView view = workspace.Battle ?? throw new InvalidOperationException("No battle view.");
        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, true, false) { Area = view.Area, SubUnits = battle.SubUnits };
        var gates = new ReplyGates(flags.OrdersEnabled, flags.MemoryEnabled, true);
        List<string> found = [];
        any = false;
        JsonElement[] finals = [.. step.Json.GetProperty("exchanges").EnumerateArray().Select(exchange => exchange.GetProperty("reply")).Where(reply => !(reply.TryGetProperty("tool_calls", out JsonElement calls) && calls.ValueKind == JsonValueKind.Array))];
        ReplyOutcome? outcome = null;
        for (int index = 0; index < finals.Length; index++)
        {
            string content = finals[index].TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() ?? string.Empty : string.Empty;
            ParsedReply? parsed = ReplyReader.Read(content, context);
            if (parsed is null)
            {
                continue;
            }

            ReplyRowEffects effects = ReplyApplication.ApplyRows(workspace, parsed, context);
            if (index == finals.Length - 1)
            {
                ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, parsed, effects, gates);
                outcome = ReplyOrders.Build(workspace, parsed, effects, choices, gates);
            }
        }

        if (outcome?.BattleOrders is not { } orders)
        {
            found.Add($"{label}: the last reply could not be read");
            return found;
        }

        any = orders.HasAnyOrders;
        Same(found, label, "moves", [.. orders.Moves.Select(row => $"{row.Unit}>{row.To}")], Rows(answer, "orders", "toH3Index"));
        Same(found, label, "ranged", [.. orders.Ranged.Select(row => $"{row.Unit}>{row.Target}")], Rows(answer, "rangedAttacks", "targetH3Index"));
        Same(found, label, "strikes", [.. orders.Strikes.Select(row => $"{row.Unit}>{row.Target}")], Rows(answer, "airStrikes", "targetH3Index"));
        Same(found, label, "ferries", [.. orders.Ferries.Select(row => $"{row.Unit}>{row.Destination}")], Rows(answer, "ferryOrders", "destinationH3Index"));
        Same(found, label, "drops", [.. orders.Drops.Select(row => $"{row.Unit}>{row.Target}")], Rows(answer, "airDropOrders", "targetH3Index"));
        Same(found, label, "reasons", [.. outcome.DropReasons], answer.TryGetProperty("dropReasons", out JsonElement reasons) ? [.. reasons.EnumerateArray().Select(row => row.GetString() ?? string.Empty)] : []);
        bool exit = answer.TryGetProperty("exitBattle", out JsonElement flag) && flag.ValueKind == JsonValueKind.True;
        if (orders.ExitBattle != exit)
        {
            found.Add($"{label}: exit differs, wanted {exit}");
        }

        string wantedStrategy = answer.GetProperty("strategy").GetString() ?? string.Empty;
        string wantedPropaganda = answer.GetProperty("propaganda").GetString() ?? string.Empty;
        BattleBeatEntry? entry = workspace.State.Seats.First(candidate => candidate.Id == seat).Memory.BattleBeats.FirstOrDefault(row => row.Battle == battle.Id && row.Beat == battle.Beat);
        if (entry is null || !string.Equals(entry.Strategy, wantedStrategy, StringComparison.Ordinal) || !string.Equals(entry.Propaganda, ReplyReader.CleanPropaganda(wantedPropaganda), StringComparison.Ordinal))
        {
            found.Add($"{label}: the beat entry differs from the strategy and broadcast of the answer");
        }

        found.AddRange(AiComparison.Differences(label, map, workspace.State, names, step.After, ["ai_callbacks"]));
        return found;
    }

    /// <summary>Reads one list of rows of the recorded answer.</summary>
    /// <remarks>
    /// <para>Purpose: The recorded rows name a unit and a cell.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: The rows as unit and cell text, empty when the answer has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The recorded answer.</param>
    /// <param name="field">The list field.</param>
    /// <param name="cell">The name of the cell field.</param>
    internal static ImmutableArray<string> Rows(JsonElement answer, string field, string cell) =>
        answer.TryGetProperty(field, out JsonElement rows) && rows.ValueKind == JsonValueKind.Array
            ? [.. rows.EnumerateArray().Select(row => $"{row.GetProperty("unitId").GetString()}>{row.GetProperty(cell).GetString()}")]
            : [];

    /// <summary>Compares two lists and notes the first difference.</summary>
    /// <remarks>
    /// <para>Purpose: Names the place where the port and the reference part.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: Nothing is added when the lists are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list of differences.</param>
    /// <param name="label">The consultation.</param>
    /// <param name="what">The list compared.</param>
    /// <param name="got">The port's rows.</param>
    /// <param name="wanted">The reference's rows.</param>
    internal static void Same(List<string> found, string label, string what, ImmutableArray<string> got, ImmutableArray<string> wanted)
    {
        if (got.SequenceEqual(wanted, StringComparer.Ordinal))
        {
            return;
        }

        int at = 0;
        while (at < got.Length && at < wanted.Length && got[at] == wanted[at])
        {
            at++;
        }

        found.Add($"{label}: {what} differ at {at} of {wanted.Length}/{got.Length}: wanted [{(at < wanted.Length ? wanted[at] : "-")}] got [{(at < got.Length ? got[at] : "-")}]");
    }
}
