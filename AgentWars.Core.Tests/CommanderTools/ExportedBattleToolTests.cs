using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Replays the tool calls that the reference's commanders made in a battle.</summary>
/// <remarks>
/// <para>Purpose: Proves that each battle tool answers with the same text as the reference, on the state of the step that made the call.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: No difference in any call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleToolTests
{
    /// <summary>The tools the recorded battle commanders called.</summary>
    /// <remarks>
    /// <para>Purpose: Names what the replay covers.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: Six tools.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> Offered = new(["plan_route", "check_distance", "get_map", "rules", "assess_unit", "estimate_combat"], StringComparer.Ordinal);

    /// <summary>Runs every recorded battle call through the tool runner.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the text of each answer with the reference's, with the calls of a consultation run in order on one workspace.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Every recorded call is compared and none differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedBattleCallRunsToTheReferencesAnswer()
    {
        List<string> differences = [];
        int calls = 0;
        int answered = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "consult"))
            {
                MatchState state = AiStates.Build(map, start, names, step.Before);
                using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
                Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                var workspace = new ConsultWorkspace(map, state with { Battle = battle }, seat);
                foreach ((string tool, string arguments, string wanted) in CallsOf(step))
                {
                    calls++;
                    answered += wanted.StartsWith("{\"status\":\"ok\"", StringComparison.Ordinal) ? 1 : 0;
                    string mine = ToolRunner.Run(workspace, Offered, tool, arguments);
                    if (!string.Equals(mine, wanted, StringComparison.Ordinal))
                    {
                        differences.Add($"{name} {seatName} {tool} {arguments}: wanted [{Cut(wanted)}] got [{Cut(mine)}]");
                    }
                }
            }
        }

        Assert.True(calls >= 100, $"Only {calls} calls were replayed.");
        Assert.True(answered >= 80, $"Only {answered} recorded answers were successes.");
        Assert.True(differences.Count == 0, $"{differences.Count} of {calls} differ. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Lists the calls of one consultation with the answers recorded for them.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs each call of a reply with the tool message of the next exchange.</para>
    /// <para>When to use: By the replay.</para>
    /// <para>Expected outcome: The calls of the offered tools in order, each with its recorded answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The consultation</param>
    private static IEnumerable<(string Tool, string Arguments, string Answer)> CallsOf(ExportedAiStep step)
    {
        JsonElement[] exchanges = [.. step.Json.GetProperty("exchanges").EnumerateArray()];
        for (int at = 0; at + 1 < exchanges.Length; at++)
        {
            if (!exchanges[at].GetProperty("reply").TryGetProperty("tool_calls", out JsonElement toolCalls) || toolCalls.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            JsonElement[] answers = [.. exchanges[at + 1].GetProperty("added").EnumerateArray().Where(message => message.GetProperty("role").GetString() == "tool")];
            foreach (JsonElement call in toolCalls.EnumerateArray())
            {
                JsonElement function = call.GetProperty("function");
                string tool = function.GetProperty("name").GetString() ?? string.Empty;
                string id = call.GetProperty("id").GetString() ?? string.Empty;
                JsonElement message = answers.First(candidate => candidate.GetProperty("tool_call_id").GetString() == id);
                JsonElement content = message.GetProperty("content");
                if (Offered.Contains(tool))
                {
                    yield return (tool, function.GetProperty("arguments").GetString() ?? string.Empty, content.ValueKind == JsonValueKind.String ? content.GetString() ?? string.Empty : ExportedBattleAi.Text(content));
                }
            }
        }
    }

    /// <summary>Cuts a long answer for a failure message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the message short.</para>
    /// <para>When to use: When a difference is reported.</para>
    /// <para>Expected outcome: At most 1,500 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text</param>
    private static string Cut(string text) => text.Length <= 1500 ? text : text[..1500] + "...";
}
