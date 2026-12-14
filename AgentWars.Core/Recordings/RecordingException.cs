namespace AgentWars.Core.Recordings;

/// <summary>A recording cannot be opened or read.</summary>
/// <remarks>
/// <para>Purpose: Carries one <see cref="RecordingProblem"/> with the sentence a player reads. The message never holds a path or a text of the file.</para>
/// <para>When to use: Thrown by the recording reader in place of any database, file or JSON exception.</para>
/// <para>Expected outcome: <see cref="Exception.Message"/> is one of the sentences of <see cref="RecordingMessages"/>. The cause is never chained, because exceptions of the file readers can quote the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingException : Exception
{
    /// <summary>Makes an exception with no problem named.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the reader.</para>
    /// <para>Expected outcome: The damaged recording problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingException()
        : this(RecordingProblem.Damaged)
    {
    }

    /// <summary>Makes an exception with a message.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the reader.</para>
    /// <para>Expected outcome: The message is kept, and the problem is damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    public RecordingException(string message)
        : base(message)
    {
        Problem = RecordingProblem.Damaged;
    }

    /// <summary>Makes an exception with a message and a cause.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the reader.</para>
    /// <para>Expected outcome: The message and the cause are kept, and the problem is damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public RecordingException(string message, Exception innerException)
        : base(message, innerException)
    {
        Problem = RecordingProblem.Damaged;
    }

    /// <summary>Makes an exception for a problem, with its standard sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the sentence next to the problem.</para>
    /// <para>When to use: By the reader, for every refusal that needs no map name.</para>
    /// <para>Expected outcome: The message is <see cref="RecordingMessages.For(RecordingProblem)"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="problem">The reason.</param>
    public RecordingException(RecordingProblem problem)
        : base(RecordingMessages.For(problem))
    {
        Problem = problem;
    }

    /// <summary>Makes an exception for a problem, with its own sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a refusal that names the installed map carry its own text.</para>
    /// <para>When to use: By the map checks.</para>
    /// <para>Expected outcome: The problem and message are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="problem">The reason.</param>
    /// <param name="message">The sentence for the player.</param>
    public RecordingException(RecordingProblem problem, string message)
        : base(message)
    {
        Problem = problem;
    }

    /// <summary>Gets the reason.</summary>
    /// <remarks>
    /// <para>Purpose: Lets callers log the reason and test it without comparing a sentence.</para>
    /// <para>When to use: In a catch block.</para>
    /// <para>Expected outcome: One value of <see cref="RecordingProblem"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingProblem Problem { get; }
}
