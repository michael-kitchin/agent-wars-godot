using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The reply of a model.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ordersChatCompletion.ts</c>. Every field may be missing or have the wrong type, and parsing never throws.</para>
/// <para>When to use: Read from <see cref="ChatResult.Completion"/>.</para>
/// <para>Expected outcome: A reply without a message is still a completion, with <see cref="HasMessage"/> false, because the reference counts its cost before it gives up.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatCompletion
{
    /// <summary>The text of the reply, or null.</summary>
    public string? Content { get; init; }

    /// <summary>The tools that the model asked for. Empty when there are none.</summary>
    public ImmutableArray<ChatToolCall> ToolCalls { get; init; } = [];

    /// <summary>Why the model stopped, or null.</summary>
    public string? FinishReason { get; init; }

    /// <summary>Why the provider says the model stopped, or null.</summary>
    public string? NativeFinishReason { get; init; }

    /// <summary>The provider that answered, or null.</summary>
    public string? Provider { get; init; }

    /// <summary>The cost and tokens, or null when the reply gives none.</summary>
    public ChatUsage? Usage { get; init; }

    /// <summary>Whether the first choice has a message.</summary>
    public bool HasMessage { get; init; }

    /// <summary>Parses a reply body.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the fields that the AI commander needs, defensively.</para>
    /// <para>When to use: On the body of a 2xx reply.</para>
    /// <para>Expected outcome: The completion, or null when the body is not JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The reply body.</param>
    public static ChatCompletion? Parse(string body)
    {
        GameLog.Debug("Parsing a completion of {0} characters", body.Length);
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement root = document.RootElement;
            JsonElement choice = First(Member(root, "choices"));
            JsonElement message = Member(choice, "message");
            return new ChatCompletion
            {
                Content = Text(Member(message, "content")),
                ToolCalls = ToolCallsOf(Member(message, "tool_calls")),
                FinishReason = Text(Member(choice, "finish_reason")),
                NativeFinishReason = Text(Member(choice, "native_finish_reason")),
                Provider = Text(Member(root, "provider")),
                Usage = UsageOf(Member(root, "usage")),
                HasMessage = message.ValueKind == JsonValueKind.Object,
            };
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "The reply body was not valid JSON");
            return null;
        }
    }

    /// <summary>Reads the tool calls of a message.</summary>
    private static ImmutableArray<ChatToolCall> ToolCallsOf(JsonElement calls)
    {
        if (calls.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        ImmutableArray<ChatToolCall>.Builder found = ImmutableArray.CreateBuilder<ChatToolCall>();
        foreach (JsonElement call in calls.EnumerateArray())
        {
            JsonElement function = Member(call, "function");
            JsonElement arguments = Member(function, "arguments");
            string argumentsText = arguments.ValueKind switch
            {
                JsonValueKind.String => arguments.GetString() ?? string.Empty,
                JsonValueKind.Undefined or JsonValueKind.Null => string.Empty,
                _ => arguments.GetRawText(),
            };
            found.Add(new ChatToolCall(Text(Member(call, "id")) ?? string.Empty, Text(Member(function, "name")) ?? string.Empty, argumentsText));
        }

        return found.ToImmutable();
    }

    /// <summary>Reads the usage object, or null when the reply has none.</summary>
    private static ChatUsage? UsageOf(JsonElement usage)
    {
        if (usage.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement details = Member(usage, "prompt_tokens_details");
        return new ChatUsage(
            Number(Member(usage, "cost")),
            Count(Member(usage, "prompt_tokens")),
            Count(Member(usage, "completion_tokens")),
            Count(Member(details, "cached_tokens")),
            Count(Member(details, "cache_write_tokens")));
    }

    /// <summary>Reads a member, or gives an undefined element.</summary>
    private static JsonElement Member(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) ? value : default;

    /// <summary>Gives the first element of an array, or an undefined element.</summary>
    private static JsonElement First(JsonElement element) =>
        element.ValueKind == JsonValueKind.Array && element.GetArrayLength() > 0 ? element[0] : default;

    /// <summary>Reads a string, or null for any other kind.</summary>
    private static string? Text(JsonElement element) => element.ValueKind == JsonValueKind.String ? element.GetString() : null;

    /// <summary>Reads a number, or null for any other kind.</summary>
    private static double? Number(JsonElement element) =>
        element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double value) && double.IsFinite(value) ? value : null;

    /// <summary>Reads a whole number that fits an int, or null.</summary>
    private static int? Count(JsonElement element) =>
        Number(element) is { } value && value is >= int.MinValue and <= int.MaxValue ? (int)value : null;
}
