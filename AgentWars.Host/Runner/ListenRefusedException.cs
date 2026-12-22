using System.Net.Sockets;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>A listener that could not be opened, with one sentence for the operator.</summary>
/// <remarks>
/// <para>Purpose: Lets the program end a busy or refused port with that sentence and exit code 1, with no exception type and no stack trace under it. The socket exception stays as the inner exception.</para>
/// <para>When to use: Thrown by the host and dedicated modes when opening their listener failed.</para>
/// <para>Expected outcome: The message names the port and holds no address or secret.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ListenRefusedException : InvalidOperationException
{
    /// <summary>Makes the exception for a listener that failed.</summary>
    /// <remarks>
    /// <para>Purpose: One place words the sentence for each way a listener fails.</para>
    /// <para>When to use: In the catch of a <see cref="SocketException"/> from opening a listener.</para>
    /// <para>Expected outcome: An exception whose message is <see cref="ListenTexts.For"/> and whose cause is the socket exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The socket exception.</param>
    /// <param name="port">The port that was asked for.</param>
    public static ListenRefusedException From(SocketException error, int port)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new ListenRefusedException(ListenTexts.For(error.SocketErrorCode, port), error);
    }

    /// <summary>Makes the exception with its sentence and cause.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the sentence.</para>
    /// <para>When to use: In the catch of a failed listener.</para>
    /// <para>Expected outcome: The message is the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    /// <param name="innerException">The socket exception.</param>
    public ListenRefusedException(string message, SocketException innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Makes the exception without a message.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the host.</para>
    /// <para>Expected outcome: A default message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ListenRefusedException()
    {
    }

    /// <summary>Makes the exception with a message.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the host.</para>
    /// <para>Expected outcome: The message is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    public ListenRefusedException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception with a cause.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the exception pattern.</para>
    /// <para>When to use: Not by the host.</para>
    /// <para>Expected outcome: The message and the cause are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    /// <param name="innerException">The cause.</param>
    public ListenRefusedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
