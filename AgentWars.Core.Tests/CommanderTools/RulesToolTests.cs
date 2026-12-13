using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Checks the <c>rules</c> tool.</summary>
/// <remarks>
/// <para>Purpose: Compares its answers with the reference's and ports the reference's own cases.</para>
/// <para>When to use: Runs in every run of the core tests.</para>
/// <para>Expected outcome: All 102 exported answers are equal as text, and bad topics give the error that lists the topics.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RulesToolTests
{
    /// <summary>Runs every exported call of the tool.</summary>
    /// <remarks>
    /// <para>Purpose: Catches any difference in a topic's text or in the answer's shape.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Each answer, written as the reference writes JSON, equals the exported one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedRulesAnswerIsEqual()
    {
        int calls = 0;
        List<string> differences = [];
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState state) = AiStates.Start(match);
            foreach (ExportedToolCall call in ExportedConsultations.ToolCalls(match, "rules"))
            {
                calls++;
                string mine = ReferenceJson.Write(RulesTool.Run(JsonNode.Parse(call.Arguments), map.Profile.Rules, state.Settings.Bonuses));
                if (mine != call.Answer)
                {
                    differences.Add($"{name} {call.Arguments}: wanted [{call.Answer}] got [{mine}]");
                }
            }
        }

        Assert.Equal(102, calls);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(2)));
    }

    /// <summary>Checks that an unknown or missing topic is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a tool that throws or answers with text for a bad topic.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: An error that lists every topic.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadTopicGetsTheListOfTopics()
    {
        string topics = "weather, movement, line-of-sight, casualties, stacking, naval, air, fortifications, missiles, mercenaries, resolution, combat-stats";
        foreach (string arguments in new[] { "{\"topic\":\"nope\"}", "{}", "{\"topic\":3}", "[]", "null" })
        {
            JsonObject answer = RulesTool.Run(JsonNode.Parse(arguments), MapCatalog.Global.Rules, MatchBonuses.Off);
            Assert.Equal("error", answer["status"]?.GetValue<string>());
            Assert.Equal($"Unknown topic. Topics: {topics}.", answer["error"]?.GetValue<string>());
        }

        Assert.Equal($"Call rules(topic) for a rule that is not printed above. Topics: {topics}.", RulesTool.PointerLine);
    }

    /// <summary>Checks that the weather topic is answered even when the match has no weather bonus.</summary>
    /// <remarks>
    /// <para>Purpose: The tool forces the weather rule open.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The text of the low weather rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWeatherTopicIsOpenWhenTheMatchHasNoWeatherBonus()
    {
        JsonObject answer = RulesTool.Run(JsonNode.Parse("{\"topic\":\"weather\"}"), MapCatalog.Global.Rules, MatchBonuses.Off);
        Assert.Equal("ok", answer["status"]?.GetValue<string>());
        Assert.StartsWith("Weather bonus is on", answer["text"]?.GetValue<string>(), StringComparison.Ordinal);
    }
}
