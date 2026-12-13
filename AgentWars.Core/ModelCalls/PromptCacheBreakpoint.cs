using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The cache mark and the joined opening messages.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>promptCacheBreakpoint.ts</c>. Some models need a cache mark on the system message, and some reject two user messages in a row.</para>
/// <para>When to use: When building a chat body, and when reading an error.</para>
/// <para>Expected outcome: Every function leaves its input as it was and returns a list that may share nodes with it, so the caller clones what it adds to a body.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PromptCacheBreakpoint
{
    /// <summary>Whether a model needs an explicit cache mark.</summary>
    /// <remarks>
    /// <para>Purpose: Only models from these two vendors take one.</para>
    /// <para>When to use: When building a body.</para>
    /// <para>Expected outcome: True for IDs that start with <c>anthropic/</c> or <c>google/</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model ID.</param>
    public static bool UsesExplicitCache(string modelId)
    {
        GameLog.Trace("Checking explicit cache use for {0}", modelId);
        return modelId.StartsWith("anthropic/", StringComparison.Ordinal) || modelId.StartsWith("google/", StringComparison.Ordinal);
    }

    /// <summary>Marks the system message, rewritten as one text block.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the provider where the cacheable part of the prompt ends.</para>
    /// <para>When to use: For a model that <see cref="UsesExplicitCache"/>, unless it rejected the mark.</para>
    /// <para>Expected outcome: A new list whose first message has a content of one text block with <c>cache_control</c>. The list is the input when its first message is not a system message with text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="messages">The messages.</param>
    public static IReadOnlyList<JsonObject> ApplySystemBreakpoint(IReadOnlyList<JsonObject> messages)
    {
        GameLog.Debug("Applying the system cache mark to {0} messages", messages.Count);
        if (messages.Count == 0 || TextOf(messages[0], "system") is not { } text)
        {
            return messages;
        }

        var marked = (JsonObject)messages[0].DeepClone();
        marked["content"] = new JsonArray(new JsonObject
        {
            ["type"] = "text",
            ["text"] = text,
            ["cache_control"] = new JsonObject { ["type"] = "ephemeral" },
        });
        return [marked, .. messages.Skip(1)];
    }

    /// <summary>Joins the two opening user messages with a newline.</summary>
    /// <remarks>
    /// <para>Purpose: Some models reject two user messages in a row.</para>
    /// <para>When to use: For a model that rejected them.</para>
    /// <para>Expected outcome: A new list with the messages at indexes 1 and 2 joined, when both are user messages with text. Otherwise the input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="messages">The messages.</param>
    public static IReadOnlyList<JsonObject> JoinOpeningUserMessages(IReadOnlyList<JsonObject> messages)
    {
        GameLog.Debug("Joining the opening user messages of {0} messages", messages.Count);
        if (messages.Count < 3 || TextOf(messages[1], "user") is not { } lead || TextOf(messages[2], "user") is not { } situation)
        {
            return messages;
        }

        var joined = new JsonObject { ["role"] = "user", ["content"] = $"{lead}\n{situation}" };
        return [messages[0], joined, .. messages.Skip(3)];
    }

    /// <summary>Whether an error says that the cache mark was rejected.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isCacheBreakpointRejection</c>. The match is case-sensitive, as in the reference.</para>
    /// <para>When to use: On the error text of a failed call.</para>
    /// <para>Expected outcome: True when the text names <c>cache_control</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The error text.</param>
    public static bool IsCacheRejection(string error)
    {
        GameLog.Trace("Checking for a cache mark rejection");
        return error.Contains("cache_control", StringComparison.Ordinal);
    }

    /// <summary>Whether an error says that two user messages in a row were rejected.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isConsecutiveUserMessageRejection</c>.</para>
    /// <para>When to use: On the error text of a failed call.</para>
    /// <para>Expected outcome: True for any of the four phrases, ignoring case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The error text.</param>
    public static bool IsConsecutiveUserRejection(string error)
    {
        GameLog.Trace("Checking for a consecutive user message rejection");
        string[] phrases = ["roles must alternate", "consecutive user", "two user messages", "user messages in a row"];
        return phrases.Any(p => error.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Reads the text content of a message with the given role.</summary>
    /// <remarks>
    /// <para>Purpose: Only a message with plain text can be marked or joined.</para>
    /// <para>When to use: Before changing a message.</para>
    /// <para>Expected outcome: The text, or null for another role or for content in blocks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? TextOf(JsonObject message, string role) =>
        message["role"] is JsonValue r && r.TryGetValue(out string? actual) && string.Equals(actual, role, StringComparison.Ordinal)
        && message["content"] is JsonValue c && c.TryGetValue(out string? text)
            ? text
            : null;
}
