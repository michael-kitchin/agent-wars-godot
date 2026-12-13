using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The sentences about failed attempts and resends.</summary>
/// <remarks>
/// <para>Purpose: Keeps the wording of the reference in one place.</para>
/// <para>When to use: After an attempt fails, and before a resend with a smaller reply size.</para>
/// <para>Expected outcome: The same text as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ModelCallLines
{
    /// <summary>Builds the line for one failed attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Names the attempt and says whether another follows. A timeout and a stall are never described as retried.</para>
    /// <para>When to use: After an attempt fails and before the transport retries or returns.</para>
    /// <para>Expected outcome: One sentence, such as <c>Model call network error (attempt 1 of 2). Retrying...</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The cause is <see cref="ModelCallOutcome.Ok"/> or <see cref="ModelCallOutcome.Cancelled"/>.</exception>
    /// <param name="cause">Timeout, Http, Network or StreamStall.</param>
    /// <param name="attempt">The number of the attempt.</param>
    /// <param name="maxAttempts">How many attempts a call may use.</param>
    /// <param name="willRetry">Whether another attempt follows.</param>
    /// <param name="timeout">The limit that fired, for a timeout.</param>
    /// <param name="httpStatus">The status, for an HTTP failure.</param>
    public static string Failure(ModelCallOutcome cause, int attempt, int maxAttempts, bool willRetry, TimeSpan? timeout = null, int? httpStatus = null)
    {
        GameLog.Trace("Building failure line for {0}, attempt {1} of {2}", cause, attempt, maxAttempts);
        string label = string.Create(CultureInfo.InvariantCulture, $"(attempt {attempt} of {maxAttempts})");
        string ending = cause == ModelCallOutcome.StreamStall || (cause == ModelCallOutcome.Http && !willRetry && attempt < maxAttempts)
            ? "Not retried."
            : willRetry ? "Retrying..." : "No retries left.";
        switch (cause)
        {
            case ModelCallOutcome.Timeout:
                // The reference rounds with JavaScript's Math.round, which takes halves up.
                long seconds = (long)Math.Floor((timeout ?? TimeSpan.Zero).TotalSeconds + 0.5);
                return string.Create(CultureInfo.InvariantCulture, $"Model call timed out after {seconds}s {label}. Not retried.");
            case ModelCallOutcome.Http:
                return string.Create(CultureInfo.InvariantCulture, $"Model call failed with HTTP {httpStatus ?? 0} {label}. {ending}");
            case ModelCallOutcome.StreamStall:
                return $"Model response stream stalled {label}. Not retried.";
            case ModelCallOutcome.Network:
                return $"Model call network error {label}. {ending}";
            default:
                throw new ArgumentOutOfRangeException(nameof(cause), cause, "Not a failure.");
        }
    }

    /// <summary>Builds the line that announces a resend with a smaller reply size.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player why the reply size changed.</para>
    /// <para>When to use: Before the resend that follows a 402 that named an affordable size.</para>
    /// <para>Expected outcome: <c>OpenRouter credit headroom: retrying with max_tokens=N.</c></para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxTokens">The size of the resend.</param>
    public static string CreditHeadroom(int maxTokens)
    {
        GameLog.Trace("Building headroom line for {0}", maxTokens);
        return string.Create(CultureInfo.InvariantCulture, $"OpenRouter credit headroom: retrying with max_tokens={maxTokens}.");
    }
}
