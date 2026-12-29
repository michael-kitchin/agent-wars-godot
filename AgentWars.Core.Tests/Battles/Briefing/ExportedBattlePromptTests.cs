using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Briefing;

/// <summary>Compares the messages of every recorded battle consultation with the port's.</summary>
/// <remarks>
/// <para>Purpose: The system message, the lead-in and the situation message are what a model reads, so they must equal the reference's character by character.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: No differences over every recorded consultation.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattlePromptTests
{
    /// <summary>Compares every recorded prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the battle before each consultation and writes the messages from the recorded settings.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Equal messages for at least twenty consultations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedBattlePromptEqualsTheReferences()
    {
        List<string> differences = [];
        int prompts = 0;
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
                JsonElement recorded = step.Json.GetProperty("prompt");
                // Some sentences changed on purpose, so the reference's texts are translated before they are compared.
                string wantedSystem = CorrectedPrompt.Translate(ExportedBattleAi.Text(recorded[0][1]));
                ImmutableArray<string> groups = [.. step.Json.GetProperty("groups").EnumerateArray().Select(group => group.GetString() ?? string.Empty)];
                bool tools = !step.Json.TryGetProperty("parameters", out JsonElement parameters) || parameters.ValueKind != JsonValueKind.Array || parameters.EnumerateArray().Any(item => item.GetString() == "tools");
                var settings = new ConsultSettings { EnabledGroups = groups, UsePrecomputation = false, StructuredOutputs = !wantedSystem.Contains("Submit your final JSON only", StringComparison.Ordinal), JoinSituation = recorded.GetArrayLength() == 2, ToolCalling = tools, Messages = true, Battle = new BattleConsultInput([.. ExportedBattleBriefingTests.NotesOf(step, seatName, battle, state, names)]) };
                ConsultMessages mine = BattleConsultPrompt.Build(workspace, settings);
                string label = $"{name} {seatName} beat {battle.Beat}";
                prompts++;
                if (!string.Equals(mine.System, wantedSystem, StringComparison.Ordinal))
                {
                    differences.Add($"{label} system: {(TextDifference.First(wantedSystem, mine.System) ?? "none")}");
                }

                string[] wantedUsers = [.. recorded.EnumerateArray().Skip(1).Select(entry => CorrectedPrompt.Translate(ExportedBattleAi.Text(entry[1])))];
                if (wantedUsers.Length != mine.Users.Length)
                {
                    differences.Add($"{label}: {mine.Users.Length} user messages, wanted {wantedUsers.Length}");
                    continue;
                }

                for (int index = 0; index < wantedUsers.Length; index++)
                {
                    if (!string.Equals(mine.Users[index], wantedUsers[index], StringComparison.Ordinal))
                    {
                        differences.Add($"{label} user {index}: {(TextDifference.First(wantedUsers[index], mine.Users[index]) ?? "none")}");
                    }
                }
            }
        }

        Assert.Equal(21, prompts);
        Assert.True(differences.Count == 0, $"{differences.Count} of {prompts} differ. First: " + string.Join(" || ", differences.Take(3)));
    }
}
