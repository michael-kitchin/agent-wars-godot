namespace AgentWars.Core.Storage;

/// <summary>A match file could not be created, written or read.</summary>
/// <remarks>
/// <para>Purpose: Gives every storage failure one type, with a message for the player, which names the file or folder except where a load gives a <see cref="Problem"/>.</para>
/// <para>When to use: Thrown by the storage code in place of any database or file system exception.</para>
/// <para>Expected outcome: The cause stays in <see cref="Exception.InnerException"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchStorageException : Exception
{
    /// <summary>Makes an exception with no message.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the storage code.</para>
    /// <para>Expected outcome: A default message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchStorageException()
    {
    }

    /// <summary>Makes an exception with a message.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a failure that has no inner cause.</para>
    /// <para>When to use: For a file that fails a check.</para>
    /// <para>Expected outcome: The message is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message for the player.</param>
    public MatchStorageException(string message)
        : base(message)
    {
    }

    /// <summary>Makes an exception with a message and a cause.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a failure and keeps the cause.</para>
    /// <para>When to use: When a database or file exception is caught.</para>
    /// <para>Expected outcome: The message and the cause are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message for the player.</param>
    /// <param name="innerException">The cause.</param>
    public MatchStorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Makes an exception that names the reason a file cannot be opened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller show <see cref="MatchFileMessages.For"/> and nothing of the exception's own text.</para>
    /// <para>When to use: For a file that fails one of the checks of a load.</para>
    /// <para>Expected outcome: The message holds the sentence of the problem and a detail that names no path. The problem may be null for a failure that is none of the listed ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message, without a path.</param>
    /// <param name="problem">The reason, or null when the failure is not one of the listed reasons.</param>
    /// <param name="innerException">The cause, if any.</param>
    public MatchStorageException(string message, MatchFileProblem? problem, Exception? innerException = null)
        : base(message, innerException)
    {
        Problem = problem;
    }

    /// <summary>Gets the reason the file cannot be opened.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the caller which sentence to show.</para>
    /// <para>When to use: In a handler of a load.</para>
    /// <para>Expected outcome: Null for a failure that is not one of the listed reasons, such as a full disk, a missing permission or a folder that cannot be made. The caller shows its general sentence then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchFileProblem? Problem { get; }
}
