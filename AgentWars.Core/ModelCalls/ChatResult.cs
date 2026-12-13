namespace AgentWars.Core.ModelCalls;

/// <summary>The result of a chat call.</summary>
/// <remarks>
/// <para>Purpose: Holds a <see cref="ChatCompletion"/> or an error text, never both. HTTP and network failures are described here and never thrown. Cancellation throws.</para>
/// <para>When to use: Returned by <see cref="OpenRouterClient.SendAsync"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Completion">The reply, or null on failure.</param>
/// <param name="Error">The text for a player, or null on success.</param>
/// <param name="HttpStatus">The HTTP status of a failed reply, or null.</param>
public sealed record ChatResult(ChatCompletion? Completion, string? Error, int? HttpStatus)
{
    /// <summary>Makes a successful result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the either-or rule in one place.</para>
    /// <para>When to use: When a reply was parsed.</para>
    /// <para>Expected outcome: A result with no error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="completion">The reply.</param>
    public static ChatResult Success(ChatCompletion completion) => new(completion, null, null);

    /// <summary>Makes a failed result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the either-or rule in one place.</para>
    /// <para>When to use: When a call failed.</para>
    /// <para>Expected outcome: A result with an error and no completion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The text for a player.</param>
    /// <param name="httpStatus">The HTTP status, or null.</param>
    public static ChatResult Failure(string error, int? httpStatus = null) => new(null, error, httpStatus);
}
