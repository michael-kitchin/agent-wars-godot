using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Transports;

/// <summary>Runs the handshake that makes a connection encrypted, for each side.</summary>
/// <remarks>
/// <para>Purpose: The only place that turns a connected socket into a stream. Everything after it reads and writes through <see cref="SecureConnection"/>, so a plain connection cannot be made by accident, and there is no setting that turns the handshake off.</para>
/// <para>When to use: The host calls <see cref="AcceptAsync"/> for each accepted socket, in the connection's own task. A client calls <see cref="ConnectAsync"/> once it is connected.</para>
/// <para>Expected outcome: A <see cref="SecureConnection"/>, or a <see cref="SecureChannelException"/> with no detail of the peer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SecureChannel
{
    /// <summary>Answers a handshake as the host.</summary>
    /// <remarks>
    /// <para>Purpose: Presents the host's certificate, asks for no certificate of the client, and allows no renegotiation and no resumption. Each run makes its own certificate, so a resumed session gains nothing, and without it a TLS 1.3 host on Windows sends no session tickets after the handshake, which a client that has read nothing would hold unread and which Windows handles as a renegotiation inside a read. The socket is closed when this fails.</para>
    /// <para>When to use: Once for each accepted socket.</para>
    /// <para>Expected outcome: The connection, with the fingerprint of the host's own certificate.</para>
    /// </remarks>
    /// <param name="client">The accepted socket, which the result now owns.</param>
    /// <param name="certificate">The certificate of this run.</param>
    /// <param name="time">The clock of the time limit.</param>
    /// <param name="cancellationToken">Ends the handshake.</param>
    /// <exception cref="SecureChannelException">The peer did not finish a TLS handshake in time.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static Task<SecureConnection> AcceptAsync(TcpClient client, HostCertificate certificate, TimeProvider time, CancellationToken cancellationToken) =>
        RunAsync(client, time, async (stream, token) =>
        {
            var options = new SslServerAuthenticationOptions
            {
                ServerCertificate = certificate.Certificate,
                ClientCertificateRequired = false,
                EnabledSslProtocols = SecureChannelSettings.Protocols,
                AllowRenegotiation = false,
                AllowTlsResume = false,
                CertificateRevocationCheckMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck,
            };
            await stream.AuthenticateAsServerAsync(options, token).ConfigureAwait(false);
            return certificate.Fingerprint;
        }, cancellationToken);

    /// <summary>Starts a handshake as the client.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the certificate of the host, whatever it is, to finish the handshake, and returns its fingerprint. The host made the certificate itself, so it has an error of name or chain, and the player is not asked about it.</para>
    /// <para>When to use: Once for each connected socket of a client. The connection counts as unchecked until the sign-in has compared the fingerprint, and a client with no password and no token never checks it.</para>
    /// <para>Expected outcome: The connection, with the SHA-256 hash of the certificate that the peer showed. The socket is closed when this fails.</para>
    /// </remarks>
    /// <param name="client">The connected socket, which the result now owns.</param>
    /// <param name="time">The clock of the time limit.</param>
    /// <param name="cancellationToken">Ends the handshake.</param>
    /// <exception cref="SecureChannelException">The peer showed no certificate, or did not finish a TLS handshake in time.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static Task<SecureConnection> ConnectAsync(TcpClient client, TimeProvider time, CancellationToken cancellationToken) =>
        RunAsync(client, time, async (stream, token) =>
        {
            var options = new SslClientAuthenticationOptions
            {
                TargetHost = SecureChannelSettings.TargetHost,
                EnabledSslProtocols = SecureChannelSettings.Protocols,
                AllowRenegotiation = false,
                AllowTlsResume = false,
                CertificateRevocationCheckMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck,
                // Only an absent certificate is refused. Every other error is expected, because the host made the certificate itself.
                RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null,
            };
            await stream.AuthenticateAsClientAsync(options, token).ConfigureAwait(false);
            return SHA256.HashData((stream.RemoteCertificate ?? throw new SecureChannelException()).GetRawCertData());
        }, cancellationToken);

    /// <summary>Runs one handshake with the time limit and the cleanup.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what both sides share: the stream over the socket, the limit of 10 seconds, and the conversion of every failure to one exception that names no one.</para>
    /// <para>When to use: By the two public methods.</para>
    /// <para>Expected outcome: The connection with the fingerprint the step returned.</para>
    /// </remarks>
    /// <param name="client">The socket, closed on any failure.</param>
    /// <param name="time">The clock of the limit.</param>
    /// <param name="authenticate">The side's handshake, which returns the fingerprint.</param>
    /// <param name="cancellationToken">Ends the handshake.</param>
    /// <exception cref="SecureChannelException">The handshake failed or ran out of time.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private static async Task<SecureConnection> RunAsync(TcpClient client, TimeProvider time, Func<SslStream, CancellationToken, Task<byte[]>> authenticate, CancellationToken cancellationToken)
    {
        SslStream? stream = null;
        long started = time.GetTimestamp();
        try
        {
            client.NoDelay = true;
            stream = new SslStream(client.GetStream(), leaveInnerStreamOpen: false);
            using var timer = new CancellationTokenSource(SecureChannelSettings.HandshakeTimeout, time);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timer.Token);
            byte[] fingerprint = await authenticate(stream, limit.Token).ConfigureAwait(false);
            return new SecureConnection(client, stream, fingerprint);
        }
        catch (Exception exception)
        {
            if (stream is not null)
            {
                await stream.DisposeAsync().ConfigureAwait(false);
            }

            client.Dispose();
            cancellationToken.ThrowIfCancellationRequested();

            // Only the kind is logged, because the text of these exceptions can quote the peer's address or bytes.
            GameLog.Info("A secure connection was not set up ({0})", exception.GetType().Name);
            // The clock decides, because a computer that stood still can report the other side's hang-up before its own limit.
            throw new SecureChannelException(time.GetElapsedTime(started) >= SecureChannelSettings.HandshakeTimeout);
        }
    }
}
