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
    /// <remarks>
    /// <para>Purpose: The answer that the AI commander reads.</para>
    /// <para>When to use: When the model gave text instead of tool calls, or beside them.</para>
    /// <para>Expected outcome: The text as the model wrote it, which may be empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Content { get; init; }

    /// <summary>The tools that the model asked for. Empty when there are none.</summary>
    /// <remarks>
    /// <para>Purpose: The work that the model wants done before it goes on.</para>
    /// <para>When to use: In a tool round.</para>
    /// <para>Expected outcome: The calls in the model's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ChatToolCall> ToolCalls { get; init; } = [];

    /// <summary>Why the model stopped, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a finished reply from one that was cut off.</para>
    /// <para>When to use: To notice a reply that reached its size limit, which reads <c>length</c>.</para>
    /// <para>Expected outcome: OpenRouter's normalized reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FinishReason { get; init; }

    /// <summary>Why the provider says the model stopped, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the provider's own word, which can be more exact than the normalized one.</para>
    /// <para>When to use: In logs, when a reply looks wrong.</para>
    /// <para>Expected outcome: The provider's text, unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? NativeFinishReason { get; init; }

    /// <summary>The provider that answered, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which provider served the model.</para>
    /// <para>When to use: In logs and statistics.</para>
    /// <para>Expected outcome: The provider's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Provider { get; init; }

    /// <summary>The cost and tokens, or null when the reply gives none.</summary>
    /// <remarks>
    /// <para>Purpose: The numbers behind the cost of a seat.</para>
    /// <para>When to use: When adding up what a match costs.</para>
    /// <para>Expected outcome: A record whose members may each be null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatUsage? Usage { get; init; }

    /// <summary>Whether the first choice has a message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a reply without a message apart from a failed call, because its cost still counts.</para>
    /// <para>When to use: Before reading <see cref="Content"/> or <see cref="ToolCalls"/>.</para>
    /// <para>Expected outcome: False when <c>choices</c> is missing or empty, or its message is not an object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
            using JsonDocument document = ReplyJson.Parse(body);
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
    /// <remarks>
    /// <para>Purpose: Accepts calls with missing parts, so one bad call does not lose the others.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: One entry for each item, with empty text for a missing part and raw JSON for arguments that are not text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
    /// <remarks>
    /// <para>Purpose: Reads the cost and the cached tokens, which are in a nested object.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The usage, with null for each number that is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
    /// <remarks>
    /// <para>Purpose: Lets a read go several levels deep without a check at each level.</para>
    /// <para>When to use: For every object member.</para>
    /// <para>Expected outcome: The value, or an element of kind <see cref="JsonValueKind.Undefined"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonElement Member(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) ? value : default;

    /// <summary>Gives the first element of an array, or an undefined element.</summary>
    /// <remarks>
    /// <para>Purpose: OpenRouter sends one choice, in an array.</para>
    /// <para>When to use: For <c>choices</c>.</para>
    /// <para>Expected outcome: The first element, or an element of kind <see cref="JsonValueKind.Undefined"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonElement First(JsonElement element) =>
        element.ValueKind == JsonValueKind.Array && element.GetArrayLength() > 0 ? element[0] : default;

    /// <summary>Reads a string, or null for any other kind.</summary>
    /// <remarks>
    /// <para>Purpose: A model or provider may send another type.</para>
    /// <para>When to use: For every text field.</para>
    /// <para>Expected outcome: The text, unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? Text(JsonElement element) => element.ValueKind == JsonValueKind.String ? element.GetString() : null;

    /// <summary>Reads a number, or null for any other kind.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a number that is too large for a double out of the totals.</para>
    /// <para>When to use: For the cost, and by <see cref="Count"/>.</para>
    /// <para>Expected outcome: A finite number or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static double? Number(JsonElement element) =>
        element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double value) && double.IsFinite(value) ? value : null;

    /// <summary>Reads a whole number that fits an int, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Token counts are whole numbers, but a provider may write them with a decimal point.</para>
    /// <para>When to use: For every token count.</para>
    /// <para>Expected outcome: The number without its fraction, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int? Count(JsonElement element) =>
        Number(element) is { } value && value is >= int.MinValue and <= int.MaxValue ? (int)value : null;
}
