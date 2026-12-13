using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>What a body includes beyond the fixed fields.</summary>
/// <remarks>
/// <para>Purpose: The choices that the one-time resends change.</para>
/// <para>When to use: Pass it to <see cref="ChatRequestBody.Build"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IncludeFormat">Whether to send the response format and its plugin.</param>
/// <param name="ToolChoice">The tool choice to send, or null to send none.</param>
/// <param name="CacheMark">Whether to mark the system message.</param>
/// <param name="JoinMessages">Whether to join the two opening user messages.</param>
internal sealed record BodyChoices(bool IncludeFormat, ToolChoice? ToolChoice, bool CacheMark, bool JoinMessages);

/// <summary>Builds the JSON body of a chat request.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ordersChatRequestHelpers.ts</c> body building. Always sent: <c>model</c>, <c>messages</c> and <c>max_tokens</c>. Sent when they apply: <c>reasoning</c>, <c>provider</c>, <c>tools</c>, <c>tool_choice</c>, <c>response_format</c> with <c>plugins</c>, and the cache mark.</para>
/// <para>When to use: By the client, for every send and resend.</para>
/// <para>Expected outcome: A new body that shares no node with the request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ChatRequestBody
{
    /// <summary>Gives the tool choice that a request would send.</summary>
    /// <remarks>
    /// <para>Purpose: A tool choice is sent only when the model takes both tools and <c>tool_choice</c>. It does not need tools in the request. <c>required</c> becomes <c>auto</c> when the model rejected it earlier.</para>
    /// <para>When to use: Before building a body.</para>
    /// <para>Expected outcome: The choice, or null when none is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="profile">The model's profile.</param>
    /// <param name="requiredRejected">Whether the model rejected <c>required</c> before.</param>
    public static ToolChoice? EffectiveToolChoice(ChatRequest request, RequestProfile profile, bool requiredRejected)
    {
        if (request.ToolChoice is not { } choice || !profile.ToolCalling || !profile.ToolChoice)
        {
            return null;
        }

        return requiredRejected && choice == ToolChoice.Required ? ToolChoice.Auto : choice;
    }

    /// <summary>Builds a body.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the request, the seat's choices and the one-time changes together.</para>
    /// <para>When to use: For each send.</para>
    /// <para>Expected outcome: A body ready to serialize. Nitro changes the model ID and leaves out <c>provider</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request, already copied.</param>
    /// <param name="model">The seat's model.</param>
    /// <param name="profile">The model's profile.</param>
    /// <param name="choices">What to include.</param>
    /// <param name="maxTokens">The reply size.</param>
    public static JsonObject Build(ChatRequest request, SeatModel model, RequestProfile profile, BodyChoices choices, int maxTokens)
    {
        GameLog.Debug("Building a body for {0}, format {1}, tool choice {2}", model.ModelId, choices.IncludeFormat, choices.ToolChoice);
        IReadOnlyList<JsonObject> messages = request.Messages;
        if (choices.JoinMessages)
        {
            messages = PromptCacheBreakpoint.JoinOpeningUserMessages(messages);
        }

        if (choices.CacheMark)
        {
            messages = PromptCacheBreakpoint.ApplySystemBreakpoint(messages);
        }

        var body = new JsonObject
        {
            ["model"] = model.ModelId,
            ["messages"] = new JsonArray([.. messages.Select(m => m.DeepClone())]),
            ["max_tokens"] = maxTokens,
        };
        if (profile.ReasoningEffort is { } effort)
        {
            body["reasoning"] = new JsonObject { ["effort"] = effort };
        }

        ProviderRouting.Apply(body, profile.ProviderSort);
        if (request.Tools is not null && profile.ToolCalling)
        {
            body["tools"] = request.Tools.DeepClone();
        }

        if (choices.ToolChoice is { } toolChoice)
        {
            body["tool_choice"] = NameOf(toolChoice);
        }

        if (choices.IncludeFormat && request.ResponseFormat is not null)
        {
            body["response_format"] = request.ResponseFormat.DeepClone();
            body["plugins"] = new JsonArray(new JsonObject { ["id"] = "response-healing" });
        }

        return body;
    }

    /// <summary>Gives the frozen request text of a tool choice.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the request text independent of the enum's names.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: <c>auto</c>, <c>none</c> or <c>required</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a tool choice.</exception>
    private static string NameOf(ToolChoice choice) => choice switch
    {
        ToolChoice.Auto => "auto",
        ToolChoice.None => "none",
        ToolChoice.Required => "required",
        _ => throw new ArgumentOutOfRangeException(nameof(choice), choice, "Not a tool choice."),
    };
}
