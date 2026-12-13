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
    /// <summary>The same request was sent again after a network error or a retryable status.</summary>
    NetworkRetry,

    /// <summary>The same request was sent again after a retryable HTTP status.</summary>
    HttpStatusRetry,

    /// <summary>The request was sent again with a smaller reply size that the account can afford.</summary>
    CreditClamp,

    /// <summary>A <c>required</c> tool choice was sent again as <c>auto</c>.</summary>
    ToolChoiceAuto,

    /// <summary>The response format and its plugin were left out of a resend.</summary>
    StructuredOutputDropped,

    /// <summary>The cache mark was left out of a resend.</summary>
    CacheBreakpointDropped,

    /// <summary>Two user messages in a row were joined into one.</summary>
    SituationMessagesJoined,
}
