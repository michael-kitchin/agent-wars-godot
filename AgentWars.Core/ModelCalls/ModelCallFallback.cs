namespace AgentWars.Core.ModelCalls;

/// <summary>A one-time change that a call made to get an answer.</summary>
/// <remarks>
/// <para>Purpose: Lets the observer count what the AI commander's log will show.</para>
/// <para>When to use: In <see cref="IModelCallObserver.FallbackUsed"/>.</para>
/// <para>Expected outcome: One of the seven values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ModelCallFallback
{
    /// <summary>The same request was sent again after a network error.</summary>
    /// <remarks>
    /// <para>Purpose: Counts unstable connections.</para>
    /// <para>When to use: Reported when the second request really follows.</para>
    /// <para>Expected outcome: The body is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NetworkRetry,

    /// <summary>The same request was sent again after a retryable HTTP status.</summary>
    /// <remarks>
    /// <para>Purpose: Counts moments when the service was busy.</para>
    /// <para>When to use: Reported when the second request really follows 408, 429, 502, 503 or 504.</para>
    /// <para>Expected outcome: The body is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HttpStatusRetry,

    /// <summary>The request was sent again with a smaller reply size that the account can afford.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the key's account is nearly empty.</para>
    /// <para>When to use: Reported after a 402 that names an affordable size.</para>
    /// <para>Expected outcome: The key asks for no more than that size from then on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CreditClamp,

    /// <summary>A <c>required</c> tool choice was sent again as <c>auto</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the model does not take a required tool call.</para>
    /// <para>When to use: Reported after the model rejected <c>tool_choice</c>.</para>
    /// <para>Expected outcome: The model is remembered when the resend succeeds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ToolChoiceAuto,

    /// <summary>The response format and its plugin were left out of a resend.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the model does not take a response format, although its row says so.</para>
    /// <para>When to use: Reported after a 400, 404 or 422.</para>
    /// <para>Expected outcome: The model is remembered when the resend succeeds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StructuredOutputDropped,

    /// <summary>The cache mark was left out of a resend.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that prompts to this model are no longer cached explicitly.</para>
    /// <para>When to use: Reported after an error that names <c>cache_control</c>.</para>
    /// <para>Expected outcome: The model is remembered at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CacheBreakpointDropped,

    /// <summary>Two user messages in a row were joined into one.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the model wants the roles to alternate.</para>
    /// <para>When to use: Reported after an error about consecutive user messages.</para>
    /// <para>Expected outcome: The model is remembered at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SituationMessagesJoined,
}
