using System.Threading.Channels;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Transports;

/// <summary>Both ends of one in-process connection.</summary>
/// <remarks>
/// <para>Purpose: Gives the host its end and a client its end, joined by two channels.</para>
/// <para>When to use: In the console program's local mode and in tests.</para>
/// <para>Expected outcome: Messages sent on one end arrive on the other.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HostEnd">The host's end: it sends host messages and receives client messages.</param>
/// <param name="ClientEnd">The client's end: it sends client messages and receives host messages.</param>
public sealed record InProcessConnection(
    ITransport<HostMessage, ClientMessage> HostEnd,
    ITransport<ClientMessage, HostMessage> ClientEnd)
{
    /// <summary>Makes a connected pair of ends.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the two channels and wraps them as two transports.</para>
    /// <para>When to use: Once for each client.</para>
    /// <para>Expected outcome: Two open ends. The channels are unbounded, so a send never waits. A client that stops reading is therefore never cut off, and its unread messages stay in memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static InProcessConnection Create()
    {
        GameLog.Debug("Creating an in-process connection");
        Channel<HostMessage> toClient = Channel.CreateUnbounded<HostMessage>();
        Channel<ClientMessage> toHost = Channel.CreateUnbounded<ClientMessage>();
        return new InProcessConnection(
            new InProcessTransport<HostMessage, ClientMessage>(toClient, toHost),
            new InProcessTransport<ClientMessage, HostMessage>(toHost, toClient));
    }
}
