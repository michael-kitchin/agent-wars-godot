using AgentWars.Core.Network;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>Opens one secure connection to a host.</summary>
/// <remarks>
/// <para>Purpose: Lets a test put a scripted host or a cut connection in place of the real network.</para>
/// <para>When to use: Given in <see cref="RemoteConnectionOptions.Connect"/>.</para>
/// <para>Expected outcome: A transport over a finished handshake, with its fingerprint.</para>
/// <para>Exceptions: Whatever a failed connection throws, such as <see cref="System.Net.Sockets.SocketException"/> or <see cref="SecureChannelException"/>.</para>
/// </remarks>
/// <param name="address">The host's address.</param>
/// <param name="cancellationToken">Ends the attempt.</param>
public delegate Task<SocketTransport<Protocol.SignInClientMessage, Protocol.SignInHostMessage>> HostConnector(HostAddress address, CancellationToken cancellationToken);

/// <summary>The choices of a <see cref="RemoteConnection"/> that a player never sees.</summary>
/// <remarks>
/// <para>Purpose: Keeps the constructor short and lets tests move time and the network.</para>
/// <para>When to use: Pass nothing in the game. Tests set what they need.</para>
/// <para>Expected outcome: The defaults are the system clock, the real network and no list of recent games.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RemoteConnectionOptions
{
    /// <summary>The clock of every wait and limit.</summary>
    public TimeProvider Time { get; init; } = TimeProvider.System;

    /// <summary>Opens a connection. The default is <see cref="SocketConnector.ConnectOnceAsync"/>.</summary>
    public HostConnector Connect { get; init; } = SocketConnector.ConnectOnceAsync;

    /// <summary>How long the first connection keeps trying while nothing answers, so that either side may start first and a busy host gets more than one try.</summary>
    public TimeSpan FirstConnectTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The list that remembers the host and the token, or null to remember nothing.</summary>
    public RecentGames? Recent { get; init; }
}
