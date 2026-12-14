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
    /// <summary>Reads the final reply of every successful exported consultation and compares its strategy and broadcast with the exported answer.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the reader finds the same envelope text the reference stored, in all four exported matches.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: For each consultation that has an answer and a reply, rebuilds the seat's state before the turn and reads the last reply with a context made from the seat's view. Every reply gives an envelope whose strategy and propaganda equal the exported ones, more than 100 replies are read, and the list of differences is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Records a difference when a field of the read reply is not the exported text.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two comparisons of the test (strategy and propaganda) to one rule: a field that is missing or not a string in the export counts as empty text.</para>
    /// <para>When to use: Once for each text field of each reply read.</para>
    /// <para>Expected outcome: Adds one line that names the consultation, the field, the text got and the text wanted when the two differ by an ordinal comparison, and adds nothing when they are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list the lines are added to.</param>
    /// <param name="where">The match, turn and seat of the consultation.</param>
    /// <param name="field">The name of the field in the export.</param>
    /// <param name="answer">The exported answer.</param>
    /// <param name="got">The text the reader gave.</param>
    private static void CompareText(List<string> differences, string where, string field, JsonElement answer, string got)
    {
        string wanted = answer.TryGetProperty(field, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
        if (!string.Equals(wanted, got, StringComparison.Ordinal))
        {
            differences.Add($"{where}: {field} was \"{got}\", wanted \"{wanted}\"");
        }
    }

    /// <summary>Finds the text of the last reply in a consultation that has one.</summary>
    /// <remarks>
    /// <para>Purpose: The final reply of a consultation is the last exchange with text content, and exchanges that only called tools have none.</para>
    /// <para>When to use: To get the text that the reader is given.</para>
    /// <para>Expected outcome: The content of the last exchange whose reply holds a string, or null when no exchange has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exchanges">The exported exchanges of the consultation, as a JSON array.</param>
    private static string? FinalReply(JsonElement exchanges) =>
        exchanges.EnumerateArray().Reverse()
            .Select(exchange => exchange.TryGetProperty("reply", out JsonElement reply) && reply.TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null)
            .FirstOrDefault(text => text is not null);
}
