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
    public required string Label { get; init; }

    /// <summary>The number of this request in its call, starting at 1.</summary>
    public required int Attempt { get; init; }

    /// <summary>How the attempt ended.</summary>
    public required ModelCallOutcome Outcome { get; init; }

    /// <summary>The HTTP status, or null when no reply arrived.</summary>
    public required int? HttpStatus { get; init; }

    /// <summary>How long the attempt took.</summary>
    public required TimeSpan Duration { get; init; }

    /// <summary>The provider that answered, when the reply named one.</summary>
    public required string? Provider { get; init; }

    /// <summary>Whether another request follows this one.</summary>
    public required bool IsRetried { get; init; }
}
