using System.Collections.Immutable;
using System.Text.Json.Nodes;

namespace AgentWars.Core.ModelCalls;

/// <summary>What a caller wants to ask a model.</summary>
/// <remarks>
/// <para>Purpose: The messages and options of one call. The client builds the body from it and the seat's choices.</para>
/// <para>When to use: Pass it to <see cref="OpenRouterClient.SendAsync"/>. A <see cref="JsonObject"/> can be changed, so the caller must not touch a request until its call ends. The client copies what it needs before its first await.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatRequest
{
    /// <summary>The chat messages, each with a <c>role</c> and <c>content</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The conversation so far.</para>
    /// <para>When to use: Always. The system message comes first, because the cache mark goes on it.</para>
    /// <para>Expected outcome: Sent in this order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<JsonObject> Messages { get; init; }

    /// <summary>The caller's name for the call, which the observer sees.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the calls of one consultation apart in lines and logs.</para>
    /// <para>When to use: Always. Use a short fixed phrase, and never put a key in it.</para>
    /// <para>Expected outcome: Never sent to the service.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Label { get; init; }

    /// <summary>The tools that the model may call, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The tool definitions in OpenRouter's JSON.</para>
    /// <para>When to use: In a tool round.</para>
    /// <para>Expected outcome: Left out of the body when the model does not take tools.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonArray? Tools { get; init; }

    /// <summary>How the model should use its tools, or null to send nothing. It does not need <see cref="Tools"/>, because the reference's repair call sends none without them.</summary>
    /// <remarks>
    /// <para>Purpose: The choice differs from round to round, so the request names it and not the model's profile.</para>
    /// <para>When to use: With tools, or in the final and repair calls, which send <c>none</c>.</para>
    /// <para>Expected outcome: Left out of the body when the model does not take it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ToolChoice? ToolChoice { get; init; }

    /// <summary>The whole <c>response_format</c> value, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for a reply that follows a JSON schema.</para>
    /// <para>When to use: For a reply that a program reads.</para>
    /// <para>Expected outcome: Left out of the body when the model does not take it or rejected it earlier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonObject? ResponseFormat { get; init; }

    /// <summary>Receives the attempts, resends and lines of the call, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the AI commander show and count what happened during the call.</para>
    /// <para>When to use: When someone reads the lines or the counts.</para>
    /// <para>Expected outcome: Called from pool threads, in order for one call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IModelCallObserver? Observer { get; init; }

    /// <summary>Copies the messages, tools and response format.</summary>
    /// <remarks>
    /// <para>Purpose: A node can have only one parent and can be changed by its owner, so the client works on its own copy.</para>
    /// <para>When to use: At the start of a send, before the first await.</para>
    /// <para>Expected outcome: An equal request that shares no node with this one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ChatRequest Snapshot() => this with
    {
        Messages = [.. Messages.Select(m => (JsonObject)m.DeepClone())],
        Tools = (JsonArray?)Tools?.DeepClone(),
        ResponseFormat = (JsonObject?)ResponseFormat?.DeepClone(),
    };
}
