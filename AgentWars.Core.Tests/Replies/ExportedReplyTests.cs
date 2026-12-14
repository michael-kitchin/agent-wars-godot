using System.Text.Json;
using AgentWars.Core.Briefings;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Maps;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Reads the final reply of every exported consultation.</summary>
/// <remarks>
/// <para>Purpose: The export stores what each reply gave: the strategy and the broadcast of its answer. The reader must find the same text in the reply, and must find an envelope in every reply that gave an answer.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences in the 140 consultations.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedReplyTests
{
    [Fact]
    public void EveryReadableReplyGivesTheExportedStrategyAndBroadcast()
    {
        List<string> differences = [];
        int read = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                JsonElement answer = step.Json.GetProperty("answer");
                string? content = FinalReply(step.Json.GetProperty("exchanges"));
                string where = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {step.Json.GetProperty("seat").GetString()}";
                if (!answer.TryGetProperty("success", out JsonElement success) || !success.GetBoolean() || content is null)
                {
                    continue;
                }

                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, step.Json.GetProperty("seat").GetString())].Id;
                ToolFlags flags = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step)));
                var context = new ReplyContext(MapCodes.For(map), CommanderView.For(map, state, seat).Units, false, flags.ProductionEnabled);
                ParsedReply? reply = ReplyReader.Read(content, context);
                read++;
                if (reply is null)
                {
                    differences.Add($"{where}: no envelope found");
                    continue;
                }

                CompareText(differences, where, "strategy", answer, reply.Strategy);
                CompareText(differences, where, "propaganda", answer, reply.Propaganda);
            }
        }

        Assert.True(read > 100, $"only {read} replies were read");
        Assert.True(differences.Count == 0, string.Join('\n', differences.Take(15)));
    }

    private static void CompareText(List<string> differences, string where, string field, JsonElement answer, string got)
    {
        string wanted = answer.TryGetProperty(field, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
        if (!string.Equals(wanted, got, StringComparison.Ordinal))
        {
            differences.Add($"{where}: {field} was \"{got}\", wanted \"{wanted}\"");
        }
    }

    private static string? FinalReply(JsonElement exchanges) =>
        exchanges.EnumerateArray().Reverse()
            .Select(exchange => exchange.TryGetProperty("reply", out JsonElement reply) && reply.TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null)
            .FirstOrDefault(text => text is not null);
}
