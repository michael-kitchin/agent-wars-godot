namespace AgentWars.Core.ModelCalls;

/// <summary>Receives what happens during a model call.</summary>
/// <remarks>
/// <para>Contract: Calls arrive on the thread that runs the call, one at a time for a call. An implementation must not throw and must not block.</para>
/// <para>When to use: The AI commander implements it to show the lines and count the calls.</para>
/// <para>Expected outcome: One <see cref="AttemptFinished"/> for each request, and one <see cref="FallbackUsed"/> for each resend.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IModelCallObserver
{
    /// <summary>Tells that a request has finished.</summary>
    /// <remarks>
    /// <para>Contract: Called once for each request that was sent, when it is known whether it is retried.</para>
    /// <para>When to use: Only the transport calls it.</para>
    /// <para>Expected outcome: The observer records the attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attempt">The finished attempt.</param>
    void AttemptFinished(ModelCallAttempt attempt);

    /// <summary>Tells that a resend with a change really follows.</summary>
    /// <remarks>
    /// <para>Contract: Called only when the resend is about to be sent.</para>
    /// <para>When to use: Only the client calls it.</para>
    /// <para>Expected outcome: The observer counts the fallback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fallback">What changed.</param>
    void FallbackUsed(ModelCallFallback fallback);

    /// <summary>Gives one line for the player's activity log.</summary>
    /// <remarks>
    /// <para>Contract: The line holds no key. Failed attempts are errors, and resends are not.</para>
    /// <para>When to use: Only the client and the transport call it.</para>
    /// <para>Expected outcome: The observer shows the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The sentence.</param>
    /// <param name="isError">True when the line reports a failure.</param>
    void LineWritten(string line, bool isError);
}
