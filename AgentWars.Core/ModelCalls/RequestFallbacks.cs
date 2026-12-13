using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>One rejection that a resend can answer.</summary>
/// <remarks>
/// <para>Purpose: Names what a rule reads in an error, what is marked, what is reported and what the player is told.</para>
/// <para>When to use: In <see cref="RequestFallbacks.PreparedRules"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rejects">Tells whether an error text is this rejection.</param>
/// <param name="Quirk">What is marked for the model before the resend.</param>
/// <param name="Fallback">What the observer is told.</param>
/// <param name="Line">The line for the player's log.</param>
internal sealed record PreparedRule(Func<string, bool> Rejects, ModelQuirk Quirk, ModelCallFallback Fallback, string Line);

/// <summary>Decides which rejections get a one-time resend.</summary>
/// <remarks>
/// <para>Purpose: Ports the decisions of <c>postOrdersChatRequest</c>. The client sends. The nesting is, from the innermost:</para>
/// <para>1. Around every send: the <c>tool_choice</c> rule. It may apply again after a later rule sends a new body.</para>
/// <para>2. Around that: the cache rule, the joined messages rule, and the cache rule once more. Each is skipped when the model already has its mark. Each builds the body again from the request without the cache mark.</para>
/// <para>3. Outermost: the response format rule, which runs steps 1 and 2 again without the format.</para>
/// <para>When to use: By the client after a send fails.</para>
/// <para>Expected outcome: Pure answers from the status and the error text of a <see cref="ChatReply"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RequestFallbacks
{
    /// <summary>The line for a resend with automatic tool choice. Same as the reference.</summary>
    /// <remarks>
    /// <para>Purpose: A player sees why the call took longer.</para>
    /// <para>When to use: Before the resend.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ToolChoiceLine = "Model rejected a required tool call; retrying once with automatic tool choice.";

    /// <summary>The line for a resend without the response format. Same as the reference.</summary>
    /// <remarks>
    /// <para>Purpose: A player sees why the call took longer.</para>
    /// <para>When to use: Before the resend.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StructuredOutputLine = "Model rejected the structured JSON request; retrying once without it.";

    /// <summary>The rules of step 2, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The cache rule comes twice, because a joined resend can be rejected for the cache mark.</para>
    /// <para>When to use: By <see cref="ChatExchange"/>, after each reply.</para>
    /// <para>Expected outcome: Three rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly IReadOnlyList<PreparedRule> PreparedRules =
    [
        new(PromptCacheBreakpoint.IsCacheRejection, ModelQuirk.CacheBreakpointDropped, ModelCallFallback.CacheBreakpointDropped,
            "Model rejected the prompt cache mark; retrying once without it."),
        new(PromptCacheBreakpoint.IsConsecutiveUserRejection, ModelQuirk.SituationMessagesJoined, ModelCallFallback.SituationMessagesJoined,
            "Model rejected two user messages; retrying once with the situation joined."),
        new(PromptCacheBreakpoint.IsCacheRejection, ModelQuirk.CacheBreakpointDropped, ModelCallFallback.CacheBreakpointDropped,
            "Model rejected the prompt cache mark; retrying once without it."),
    ];

    /// <summary>Whether a status is one that a model uses to reject a parameter.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the tool choice rule and the response format rule.</para>
    /// <para>When to use: On the status of a failed reply.</para>
    /// <para>Expected outcome: True for 400, 404 and 422.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The status, or null.</param>
    public static bool IsRejectionStatus(int? status) => status is 400 or 404 or 422;

    /// <summary>Whether a failed reply rejects a <c>required</c> tool choice.</summary>
    /// <remarks>
    /// <para>Purpose: The model said that it does not take <c>tool_choice</c>.</para>
    /// <para>When to use: After a send that had <c>required</c>.</para>
    /// <para>Expected outcome: True for 400, 404 or 422 with <c>tool_choice</c> in the error, ignoring case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">The reply.</param>
    public static bool RejectsRequiredToolChoice(ChatReply reply)
    {
        GameLog.Trace("Checking for a tool choice rejection, status {0}", reply.Status);
        return reply.Error is { } error && IsRejectionStatus(reply.Status) && error.Contains("tool_choice", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether a failed reply rejects the response format.</summary>
    /// <remarks>
    /// <para>Purpose: Any 400, 404 or 422 that is not one of the two rules of step 2.</para>
    /// <para>When to use: After a send that had a response format and its step 1 and 2 resends.</para>
    /// <para>Expected outcome: True when the format should be left out of one more send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">The reply.</param>
    public static bool RejectsResponseFormat(ChatReply reply)
    {
        GameLog.Trace("Checking for a response format rejection, status {0}", reply.Status);
        return reply.Error is { } error
            && IsRejectionStatus(reply.Status)
            && !PromptCacheBreakpoint.IsCacheRejection(error)
            && !PromptCacheBreakpoint.IsConsecutiveUserRejection(error);
    }
}
