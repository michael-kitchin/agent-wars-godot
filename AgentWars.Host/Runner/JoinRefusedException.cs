namespace AgentWars.Host.Runner;

/// <summary>A sign-in that the host refused, or no host to sign in to, with one sentence for the player.</summary>
/// <remarks>
/// <para>Purpose: Lets the program end a refused join with that sentence and exit code 1, with no exception type and no stack trace under it.</para>
/// <para>When to use: Thrown by the join mode when the connection ended before a seat was taken, and by a scripted client when the host refuses a request such as a claim for a taken seat.</para>
/// <para>Expected outcome: The message names no address and holds no secret.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class JoinRefusedException : InvalidOperationException
{
    /// <summary>Makes the exception.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the sentence.</para>
    /// <para>When to use: When the connection ended before a seat was taken.</para>
    /// <para>Expected outcome: The message is the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    public JoinRefusedException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception without a message.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the join.</para>
    /// <para>Expected outcome: A default message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JoinRefusedException()
    {
    }

    /// <summary>Makes the exception with a cause.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the join.</para>
    /// <para>Expected outcome: The message and the cause are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    /// <param name="innerException">The cause.</param>
    public JoinRefusedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
