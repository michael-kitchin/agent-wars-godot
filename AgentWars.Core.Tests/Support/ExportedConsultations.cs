using System.Collections.Immutable;
using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>One call of a tool in an exported consultation.</summary>
/// <remarks>
/// <para>Purpose: Gives a test the call, in the order the model made it, with the reference's answer.</para>
/// <para>When to use: Built by <see cref="ExportedConsultations.ToolCalls"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The consultation that made the call.</param>
/// <param name="Index">The place of the call among the calls of its consultation, from zero.</param>
/// <param name="Name">The tool name.</param>
/// <param name="Arguments">The arguments text as the model wrote it.</param>
/// <param name="Answer">The answer text that the reference sent back, or null when the consultation ended before an answer came.</param>
internal sealed record ExportedToolCall(ExportedAiStep Step, int Index, string Name, string Arguments, string? Answer);

/// <summary>Reads the prompts and tool calls out of the exported consultations.</summary>
/// <remarks>
/// <para>Purpose: Gives the prompt and tool tests one place to find a system prompt, a named section of it, or every call of a tool.</para>
/// <para>When to use: Called from the prompt and tool tests.</para>
/// <para>Expected outcome: The same values in the same order on every call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ExportedConsultations
{
    /// <summary>Lists the consultations of a match in play order.</summary>
    /// <remarks>
    /// <para>Purpose: Skips the other kinds of step.</para>
    /// <para>When to use: Called by the helpers below and by tests.</para>
    /// <para>Expected outcome: The steps whose kind is consult.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    public static IEnumerable<ExportedAiStep> Consultations(ExportedAiMatch match) => match.Steps.Where(step => step.Kind == "consult");

    /// <summary>Returns the text of one message of a consultation's prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the system or user text from its line places.</para>
    /// <para>When to use: Called by tests that compare a prompt.</para>
    /// <para>Expected outcome: The message text, joined with newlines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The consultation.</param>
    /// <param name="position">The place of the message, 0 for the system prompt.</param>
    public static string PromptMessage(ExportedAiStep step, int position) =>
        ExportedAi.Text(step.Json.GetProperty("prompt")[position][1]);

    /// <summary>Returns the system prompt of a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The first message is the system prompt.</para>
    /// <para>When to use: Called by tests that compare the system prompt.</para>
    /// <para>Expected outcome: The system prompt text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The consultation.</param>
    public static string SystemPrompt(ExportedAiStep step) => PromptMessage(step, 0);

    /// <summary>Returns a named section of a prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare one part of a prompt.</para>
    /// <para>When to use: Called by tests of one prompt part.</para>
    /// <para>Expected outcome: The lines that follow the heading, up to the next heading of the same or a higher level, with no code fence counted as a heading. Null when no such heading exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">The prompt text.</param>
    /// <param name="heading">The heading line, such as <c># Rules</c> or <c>## Combat</c>.</param>
    public static string? Section(string prompt, string heading)
    {
        string[] lines = prompt.Split('\n');
        int level = heading.TakeWhile(character => character == '#').Count();
        int start = Array.IndexOf(lines, heading);
        if (start < 0)
        {
            return null;
        }

        bool fenced = false;
        List<string> body = [];
        foreach (string line in lines.Skip(start + 1))
        {
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
            }

            if (!fenced && line.StartsWith('#') && line.TakeWhile(character => character == '#').Count() is int found && found <= level && line.Length > found && line[found] == ' ')
            {
                break;
            }

            body.Add(line);
        }

        return string.Join('\n', body);
    }

    /// <summary>Lists the calls of one tool in one match.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs each call with the answer that came back in the next exchange.</para>
    /// <para>When to use: Called by tool tests.</para>
    /// <para>Expected outcome: The calls in the order of their consultations and then of the model's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    /// <param name="tool">The tool name.</param>
    public static IEnumerable<ExportedToolCall> ToolCalls(ExportedAiMatch match, string tool)
    {
        foreach (ExportedAiStep step in Consultations(match))
        {
            ImmutableArray<JsonElement> exchanges = [.. step.Json.GetProperty("exchanges").EnumerateArray()];
            int index = 0;
            for (int at = 0; at < exchanges.Length; at++)
            {
                if (!exchanges[at].GetProperty("reply").TryGetProperty("tool_calls", out JsonElement calls) || calls.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement call in calls.EnumerateArray())
                {
                    JsonElement function = call.GetProperty("function");
                    string name = function.GetProperty("name").GetString() ?? string.Empty;
                    if (name == tool)
                    {
                        yield return new ExportedToolCall(step, index, name, function.GetProperty("arguments").GetString() ?? string.Empty, AnswerOf(exchanges, at, call.GetProperty("id").GetString() ?? string.Empty));
                    }

                    index++;
                }
            }
        }
    }

    /// <summary>Finds the answer to one call.</summary>
    /// <remarks>
    /// <para>Purpose: The answers are the tool messages added to the next exchange.</para>
    /// <para>When to use: Called by <see cref="ToolCalls"/>.</para>
    /// <para>Expected outcome: The answer text, or null when no tool message answers the call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exchanges">The exchanges of the consultation.</param>
    /// <param name="at">The place of the exchange with the call.</param>
    /// <param name="id">The call id.</param>
    private static string? AnswerOf(ImmutableArray<JsonElement> exchanges, int at, string id)
    {
        if (at + 1 >= exchanges.Length)
        {
            return null;
        }

        foreach (JsonElement message in exchanges[at + 1].GetProperty("added").EnumerateArray())
        {
            if (message.TryGetProperty("tool_call_id", out JsonElement callId) && callId.GetString() == id)
            {
                return ExportedAi.Text(message.GetProperty("content"));
            }
        }

        return null;
    }
}
