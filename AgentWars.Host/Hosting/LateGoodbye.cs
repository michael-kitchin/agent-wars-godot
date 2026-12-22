using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>Says the game's goodbye to a connection that reached a game that had closed.</summary>
/// <remarks>
/// <para>Purpose: A guest whose sign-in finished, but whom no stage had taken yet when the game closed, still reads why the game ended, instead of reading only that the connection was lost.</para>
/// <para>When to use: In place of a bare dispose of a transport that no stage took, when the game closed or its match failed.</para>
/// <para>Expected outcome: The goodbye is sent within the close limit of a connection, and the transport is disposed in every case.</para>
/// <para>Exceptions: None. A failed send is logged with its type only.</para>
/// </remarks>
internal static class LateGoodbye
{
    /// <summary>Sends the goodbye and disposes the transport.</summary>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="reason">Why the game ended.</param>
    public static async Task SayAsync(ITransport<HostMessage, ClientMessage> transport, GoodbyeReason reason)
    {
        ArgumentNullException.ThrowIfNull(transport);
        try
        {
            using var limit = new CancellationTokenSource(ClientConnection.CloseLimit);
            await transport.SendAsync(new Goodbye(reason), limit.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Debug("A late goodbye could not be sent ({0})", exception.GetType().Name);
        }
        finally
        {
            await transport.DisposeAsync().ConfigureAwait(false);
        }
    }
}
