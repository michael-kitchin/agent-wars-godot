using System.Net.Sockets;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Sessions;

/// <summary>Tells a peer that went away from a connection that broke.</summary>
/// <remarks>
/// <para>Purpose: A player who closes the game window or loses the network ends the connection from the other side, and the host's reader or writer sees an input or output failure. That is an ordinary event of a match between computers, so it must not appear as an error in the log, while a failure of anything else still does.</para>
/// <para>When to use: By <see cref="ClientConnection"/> where its reader and writer log a failure.</para>
/// <para>Expected outcome: A failure of the kinds that a gone peer causes is logged as information, and every other failure as an error. Only the kind's name is logged, because the text of a connection's exception can quote an address or the input.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PeerLoss
{
    /// <summary>Whether an exception is what a peer that went away causes.</summary>
    /// <remarks>
    /// <para>Purpose: Separates a gone peer from a fault in the host or in the data.</para>
    /// <para>When to use: By <see cref="Log"/> and by tests.</para>
    /// <para>Expected outcome: True for an input or output failure, a socket failure and a disposed stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The failure.</param>
    public static bool IsPeerGone(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception is IOException or SocketException or ObjectDisposedException;
    }

    /// <summary>Logs the end of a client's reader or writer.</summary>
    /// <remarks>
    /// <para>Purpose: One place decides the level.</para>
    /// <para>When to use: In the catch of the reader and the writer.</para>
    /// <para>Expected outcome: An information line for a gone peer and an error line for any other failure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="what">What stopped, such as "Stopped writing to a client".</param>
    /// <param name="exception">The failure.</param>
    public static void Log(string what, Exception exception)
    {
        if (IsPeerGone(exception))
        {
            GameLog.Info("{0} ({1}), so the client has gone", what, exception.GetType().Name);
        }
        else
        {
            GameLog.Error("{0} ({1})", what, exception.GetType().Name);
        }
    }
}
