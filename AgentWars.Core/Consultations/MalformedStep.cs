namespace AgentWars.Core.Consultations;

/// <summary>The decision about one reply that may be unusable.</summary>
/// <remarks>
/// <para>Purpose: Tells the tool loop to go on, to repeat the round or to stop.</para>
/// <para>When to use: Returned by <see cref="MalformedCompletion.ResolveAsync"/>.</para>
/// <para>Expected outcome: A usable reply has no retry and no error.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Retry">Whether the round is repeated.</param>
/// <param name="RetryCount">How many retries have been made, including this one.</param>
/// <param name="Corrective">A message to add before the retry, or null.</param>
/// <param name="Error">The reason to stop, or null.</param>
internal sealed record MalformedStep(bool Retry, int RetryCount, string? Corrective, string? Error)
{
    /// <summary>The step for a reply that can be used.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the round go on.</para>
    /// <para>When to use: For nearly every reply.</para>
    /// <para>Expected outcome: No retry, no message and no error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly MalformedStep Usable = new(false, 0, null, null);
}
