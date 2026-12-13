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
    Ok,

    /// <summary>The server answered with another status.</summary>
    Http,

    /// <summary>The whole attempt took longer than the request limit.</summary>
    Timeout,

    /// <summary>The connection failed, or the body could not be decompressed.</summary>
    Network,

    /// <summary>The reply body stopped arriving, or took longer than its total limit.</summary>
    StreamStall,

    /// <summary>The caller cancelled the attempt.</summary>
    Cancelled,
}
