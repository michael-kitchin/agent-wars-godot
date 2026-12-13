namespace AgentWars.Core.ModelCalls;

/// <summary>One finished attempt to reach the model.</summary>
/// <remarks>
/// <para>Purpose: What the observer is told about each request that was sent.</para>
/// <para>When to use: Created by the transport, once it is known whether the attempt is retried.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ModelCallAttempt
{
    /// <summary>The caller's name for the call, such as the consultation it belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the attempts of one call.</para>
    /// <para>When to use: When counting or showing attempts.</para>
    /// <para>Expected outcome: The label of the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Label { get; init; }

    /// <summary>The number of this request in its call, starting at 1.</summary>
    /// <remarks>
    /// <para>Purpose: Counts every send of the transport, the resend after a 402 included.</para>
    /// <para>When to use: To order the attempts of a call.</para>
    /// <para>Expected outcome: 1 for the first send. It starts again when a rejected parameter leads to a new send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Attempt { get; init; }

    /// <summary>How the attempt ended.</summary>
    /// <remarks>
    /// <para>Purpose: The one value to count by.</para>
    /// <para>When to use: In statistics for each seat.</para>
    /// <para>Expected outcome: One of the six outcomes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ModelCallOutcome Outcome { get; init; }

    /// <summary>The HTTP status, or null when no reply arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the kinds of HTTP failure apart.</para>
    /// <para>When to use: When the outcome is Ok or Http.</para>
    /// <para>Expected outcome: A status such as 200 or 429.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? HttpStatus { get; init; }

    /// <summary>How long the attempt took.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how slow a model or provider is.</para>
    /// <para>When to use: In statistics.</para>
    /// <para>Expected outcome: The time from the send to the last piece or the failure, without the retry delay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TimeSpan Duration { get; init; }

    /// <summary>The provider that answered, when the reply named one.</summary>
    /// <remarks>
    /// <para>Purpose: A slow or failing provider can be named.</para>
    /// <para>When to use: In statistics and logs.</para>
    /// <para>Expected outcome: The provider's name, or null when there was no reply or it named none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Provider { get; init; }

    /// <summary>Whether another request follows this one.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a failure that the player never notices from one that ended the call.</para>
    /// <para>When to use: When counting failures.</para>
    /// <para>Expected outcome: True after a retryable failure and after a 402 that is sent again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsRetried { get; init; }
}
