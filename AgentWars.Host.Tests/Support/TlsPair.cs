using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>Two ends of one encrypted loopback connection.</summary>
/// <remarks>
/// <para>Purpose: Gives a transport test both transports of a real handshake on a free port, and the client's connection for writing exact bytes inside TLS.</para>
/// <para>When to use: Made by <see cref="CreateAsync"/> and disposed with <c>await using</c>.</para>
/// <para>Expected outcome: Disposal closes both ends, the listener and the certificate.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TlsPair : IAsyncDisposable
{
    /// <summary>The listener that accepted the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Stays open as long as the connection.</para>
    /// <para>When to use: By disposal only.</para>
    /// <para>Expected outcome: A listener on a free port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SocketListener _listener;

    /// <summary>The certificate of the host's end.</summary>
    /// <remarks>
    /// <para>Purpose: Lives as long as the connection.</para>
    /// <para>When to use: By disposal only.</para>
    /// <para>Expected outcome: A certificate made for this pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HostCertificate _certificate;

    /// <summary>Keeps the parts together.</summary>
    /// <remarks>
    /// <para>Purpose: Takes parts that are already connected, because a constructor cannot await.</para>
    /// <para>When to use: From <see cref="CreateAsync"/>.</para>
    /// <para>Expected outcome: A pair that owns all parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="listener">The listener.</param>
    /// <param name="certificate">The host's certificate.</param>
    /// <param name="host">The host's transport.</param>
    /// <param name="client">The client's transport.</param>
    /// <param name="raw">The client's connection under <paramref name="client"/>.</param>
    private TlsPair(SocketListener listener, HostCertificate certificate, SocketTransport<HostMessage, ClientMessage> host, SocketTransport<ClientMessage, HostMessage> client, SecureConnection raw, SecureConnection hostRaw)
    {
        HostRaw = hostRaw;
        _listener = listener;
        _certificate = certificate;
        Host = host;
        Client = client;
        Raw = raw;
    }

    /// <summary>The host's end.</summary>
    /// <remarks>
    /// <para>Purpose: Is the transport under test.</para>
    /// <para>When to use: To send and receive as the host.</para>
    /// <para>Expected outcome: An open transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SocketTransport<HostMessage, ClientMessage> Host { get; }

    /// <summary>The client's end.</summary>
    /// <remarks>
    /// <para>Purpose: Sends and receives as a client would.</para>
    /// <para>When to use: In place of <see cref="Raw"/>, which shares its stream.</para>
    /// <para>Expected outcome: An open transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SocketTransport<ClientMessage, HostMessage> Client { get; }

    /// <summary>The client's connection, for writing exact bytes inside TLS.</summary>
    /// <remarks>
    /// <para>Purpose: Writes lines with no framing of its own, as a hostile or odd client would.</para>
    /// <para>When to use: Through its stream, while nothing receives on <see cref="Client"/>.</para>
    /// <para>Expected outcome: A connected client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SecureConnection Raw { get; }

    /// <summary>The host's end of the secure connection, for a test that writes bytes as a hostile host would.</summary>
    public SecureConnection HostRaw { get; }

    /// <summary>The client's socket under <see cref="Raw"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see that bytes from the host have arrived and wait unread, which nothing above the socket shows.</para>
    /// <para>When to use: Only to read <see cref="TcpClient.Available"/>. Reading or closing it would bypass the transport.</para>
    /// <para>Expected outcome: The connected socket, until the pair is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TcpClient ClientSocket { get; init; }

    /// <summary>The port of the listener.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test connect another socket.</para>
    /// <para>When to use: When a test needs a second connection.</para>
    /// <para>Expected outcome: A free port, listening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port => _listener.Port;

    /// <summary>Connects a client to a new listener and runs both handshakes.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the pair for a test.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A connected pair.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the connect and the handshakes.</param>
    /// <param name="hostLineLimit">The longest line that the host's end accepts at first.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<TlsPair> CreateAsync(CancellationToken cancellationToken, int hostLineLimit = SocketLimits.MaxLineBytes)
    {
        var listener = new SocketListener(0);
        HostCertificate certificate = HostCertificate.Create(TimeProvider.System);
        var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, listener.Port, cancellationToken);
        TcpClient accepted = await listener.AcceptAsync(cancellationToken);
        // The handshake's limit is not what these tests check, and a busy machine can take longer than it, so its clock never moves.
        Task<SecureConnection> hosting = SecureChannel.AcceptAsync(accepted, certificate, new ManualTimeProvider(), cancellationToken);
        SecureConnection raw = await SecureChannel.ConnectAsync(client, new ManualTimeProvider(), cancellationToken);
        SecureConnection hostSide = await hosting;
        return new TlsPair(listener, certificate, new SocketTransport<HostMessage, ClientMessage>(hostSide, hostLineLimit), new SocketTransport<ClientMessage, HostMessage>(raw), raw, hostSide) { ClientSocket = client };
    }

    /// <summary>Writes exact bytes from the client while the host receives, and returns how that receive ended.</summary>
    /// <remarks>
    /// <para>Purpose: A peer that does not read can hold up a long write for good, because the system buffers only so much. Each TLS record of a long write waits for its own send, and a Windows Server check machine buffers less than the megabyte of the longest line on loopback, so a test that wrote the whole line before the host read never got to the read. The host here reads while the client writes, as a real host does.</para>
    /// <para>When to use: For bytes that the host refuses, such as a line over the limit, which the host stops reading partway through. The host's end is closed afterwards, which ends a write that still waits, cleanly or with a reset.</para>
    /// <para>Expected outcome: The exception of the receive, or null when it returned. A receive or write that hangs fails after five minutes instead of holding the test run.</para>
    /// </remarks>
    /// <param name="bytes">The bytes, written inside TLS exactly as given.</param>
    /// <param name="cancellationToken">Cancels the receive and the write.</param>
    /// <exception cref="TimeoutException">The receive or the write did not end in five minutes.</exception>
    public async Task<Exception?> HostReceivesWhileWritingAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        TimeSpan hangLimit = TimeSpan.FromMinutes(5);
        Task<ClientMessage?> receiving = Host.ReceiveAsync(cancellationToken);
        Task writing = Raw.Stream.WriteAsync(bytes, cancellationToken).AsTask();
        Exception? ending = await Record.ExceptionAsync(() => receiving.WaitAsync(hangLimit, cancellationToken));
        Assert.False(ending is TimeoutException, "The host's receive did not end.");

        await Host.DisposeAsync();
        try
        {
            await writing.WaitAsync(hangLimit, cancellationToken);
        }
        catch (IOException)
        {
            // The host closed with the rest of the write unread, so the socket was reset. The receive is what the caller checks.
        }

        return ending;
    }

    /// <summary>Closes both ends, the listener and the certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves no socket open after a test.</para>
    /// <para>When to use: By <c>await using</c>.</para>
    /// <para>Expected outcome: Everything is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        await Host.DisposeAsync();
        _listener.Dispose();
        _certificate.Dispose();
    }
}
