namespace AgentWars.Host.Clients;

/// <summary>A sign-in that did not succeed, for callers that want an exception.</summary>
/// <remarks>
/// <para>Purpose: Carries the sentence of the sign-in's result and nothing else, so no address or text of the host is in it.</para>
/// <para>When to use: Thrown by the connect call of the console and the tests.</para>
/// <para>Expected outcome: The message is one sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="outcome">How the sign-in ended.</param>
/// <param name="message">The sentence.</param>
public sealed class SignInRefusedException(SignInOutcome outcome, string message) : Exception(message)
{
    /// <summary>How the sign-in ended.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller decide what to do.</para>
    /// <para>When to use: In a catch.</para>
    /// <para>Expected outcome: Never <see cref="SignInOutcome.SignedIn"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SignInOutcome Outcome { get; } = outcome;
}
