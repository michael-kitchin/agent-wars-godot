namespace AgentWars.Host.Runner;

/// <summary>A load that the command line or the match file refuses, with one sentence for the player.</summary>
/// <remarks>
/// <para>Purpose: Lets the program end such a load with the usage line and exit code 2 even though the file is only read after the command line was parsed.</para>
/// <para>When to use: Thrown by the load of the console, for a problem of the file, a seat list that does not fit the file or a model list of the wrong length.</para>
/// <para>Expected outcome: The message holds no path and no key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LoadRefusedException : FormatException
{
    /// <summary>Makes the exception.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the sentence.</para>
    /// <para>When to use: When a load is refused.</para>
    /// <para>Expected outcome: The message is the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence, with no path.</param>
    public LoadRefusedException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception without a message.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the load.</para>
    /// <para>Expected outcome: A default message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LoadRefusedException()
    {
    }

    /// <summary>Makes the exception with a cause.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the load, which never chains a cause that could hold a path.</para>
    /// <para>Expected outcome: The message and the cause are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    /// <param name="innerException">The cause.</param>
    public LoadRefusedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
