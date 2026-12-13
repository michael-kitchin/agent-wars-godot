namespace AgentWars.Core.ModelCalls;

/// <summary>How one attempt to reach the model ended.</summary>
/// <remarks>
/// <para>Purpose: Names the result of an attempt for the observer and for the log lines.</para>
/// <para>When to use: In <see cref="ModelCallAttempt"/>, and as the cause of a failure line.</para>
/// <para>Expected outcome: One of the six values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ModelCallOutcome
{
    /// <summary>The server answered with a 2xx status.</summary>
    /// <remarks>
    /// <para>Purpose: The normal case.</para>
    /// <para>When to use: When the body was read completely.</para>
    /// <para>Expected outcome: The body may still not be usable JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ok,

    /// <summary>The server answered with another status.</summary>
    /// <remarks>
    /// <para>Purpose: The service answered, and said no.</para>
    /// <para>When to use: For every status outside 200 to 299.</para>
    /// <para>Expected outcome: The attempt's status says which.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Http,

    /// <summary>The whole attempt took longer than the request limit.</summary>
    /// <remarks>
    /// <para>Purpose: The service or model is too slow.</para>
    /// <para>When to use: When the request limit was missed, before or during the body.</para>
    /// <para>Expected outcome: Not retried, because a second wait would be as long.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Timeout,

    /// <summary>The connection failed, or the body could not be decompressed.</summary>
    /// <remarks>
    /// <para>Purpose: The service could not be reached, or its reply was damaged.</para>
    /// <para>When to use: When no limit was missed and nobody cancelled.</para>
    /// <para>Expected outcome: Retried once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Network,

    /// <summary>The reply body stopped arriving, or took longer than its total limit.</summary>
    /// <remarks>
    /// <para>Purpose: The service began to answer and then went quiet.</para>
    /// <para>When to use: When the idle limit or the body's total limit was missed.</para>
    /// <para>Expected outcome: Not retried.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StreamStall,

    /// <summary>The caller cancelled the attempt.</summary>
    /// <remarks>
    /// <para>Purpose: The match ended or the consultation's deadline passed.</para>
    /// <para>When to use: When the caller's token was cancelled during the attempt.</para>
    /// <para>Expected outcome: The call throws after this attempt is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Cancelled,
}
