using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Briefing;

/// <summary>Replays the system prompt of every recorded battle consultation.</summary>
/// <remarks>
/// <para>Purpose: Proves that the battle system prompt equals the reference's for every consultation of the four recorded matches.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each prompt equals the recorded one as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleSystemPromptTests
{
    /// <summary>Strings that name strategic tools and fields and must never appear in a battle prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>TACTICAL_AI_PROMPT_STRATEGIC_SECTION_MARKERS</c>.</para>
    /// <para>When to use: By the test, with a case-insensitive scan.</para>
    /// <para>Expected outcome: Five markers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] StrategicMarkers = ["memoryupdates", "productionorders", "query_production", "enemyintel", "set_build_queue"];

    /// <summary>Compares every system prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state before each consultation and writes the prompt with the gates that the recorded text implies.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No differences, over at least twenty consultations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedSystemPromptEqualsTheReferences()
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
                string wanted = SystemOf(step);
                ImmutableArray<string> tools = ExportedPromptFacts.ListedTools(wanted);
                bool messages = wanted.Contains("Messages from other sides", StringComparison.Ordinal);
                var talk = new BattleTalkWording(wanted.Contains("In a battle between two commanders, the Messages section lists", StringComparison.Ordinal), true);
                var input = new BattleSystemPromptInput(workspace, tools, !wanted.Contains("Submit your final JSON only", StringComparison.Ordinal), wanted.Contains("\"exitBattle\"", StringComparison.Ordinal), messages, talk);
                string mine = BattleSystemPrompt.Build(input);
                prompts++;
                foreach (string marker in StrategicMarkers.Where(marker => mine.Contains(marker, StringComparison.OrdinalIgnoreCase)))
                {
                    differences.Add($"{name} {seatName}: the prompt holds the strategic marker {marker}");
                }

                if (!string.Equals(mine, wanted, StringComparison.Ordinal))
                {
                    differences.Add($"{name} {seatName} beat {battle.Beat}: {FirstDifference(wanted, mine)}");
                }
            }
        }

        Assert.True(prompts >= 20, $"Only {prompts} prompts were compared.");
        Assert.True(differences.Count == 0, $"{differences.Count} of {prompts} differ. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Reads the recorded system message.</summary>
    /// <remarks>
    /// <para>Purpose: The first message of a recorded consultation is its system prompt.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The recorded consultation.</param>
    private static string SystemOf(ExportedAiStep step) => ExportedBattleAi.Text(step.Json.GetProperty("prompt").EnumerateArray().First(entry => entry[0].GetString() == "system")[1]);

    /// <summary>Describes where two texts first differ.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a failure readable.</para>
    /// <para>When to use: By the test, on a difference.</para>
    /// <para>Expected outcome: The line number and both lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The recorded text.</param>
    /// <param name="mine">The port's text.</param>
    private static string FirstDifference(string wanted, string mine)
    {
        string[] left = wanted.Split('\n');
        string[] right = mine.Split('\n');
        for (int line = 0; line < Math.Max(left.Length, right.Length); line++)
        {
            string a = line < left.Length ? left[line] : "<end>";
            string b = line < right.Length ? right[line] : "<end>";
            if (!string.Equals(a, b, StringComparison.Ordinal))
            {
                return $"line {line + 1}: wanted [{Cut(a)}] got [{Cut(b)}]";
            }
        }

        return "none";
    }

    /// <summary>Shortens a long line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a failure message short.</para>
    /// <para>When to use: By <see cref="FirstDifference"/>.</para>
    /// <para>Expected outcome: The line, cut at seven hundred characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    private static string Cut(string line) => line.Length <= 700 ? line : line[..700] + "...";
}
