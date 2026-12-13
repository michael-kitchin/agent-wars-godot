namespace AgentWars.Core.Storage;

/// <summary>A match file could not be created, written or read.</summary>
/// <remarks>
/// <para>Purpose: Gives every storage failure one type, with a message for the player that names the file or folder.</para>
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
}
