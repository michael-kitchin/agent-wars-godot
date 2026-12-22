using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Connections;

/// <summary>Checks what the sign-in does when somebody sits between the client and the host, and when the host cannot prove itself.</summary>
/// <remarks>
/// <para>Purpose: Proves that a relay with a certificate of its own is refused when there is a password or a token, that the client refuses a host whose proof is missing or wrong, and says plainly what stays possible with no password.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SignInRelayTests
{
    /// <summary>A password that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: An invented value, never a real password.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A usable password.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Password = "a long invented password";

    /// <summary>A relay with a certificate of its own breaks the password's proof, so the host refuses it.</summary>
    [Fact]
    public async Task ARelayWithItsOwnCertificateIsRefusedWhenThereIsAPassword()
    {
        await using var rig = new SignInRig(Password);
        await using var relay = new Relay(rig.Port);
        Task<GateAdmission?> admitting = rig.AcceptAsync();
        SocketTransport<SignInClientMessage, SignInHostMessage> client = await SignInRig.ConnectClientAsync(relay.Port);

        Task<SignInResult> signingIn = SignInClient.RunAsync(client, new SignInAttempt("Halyard", Password, [], null), new ManualTimeProvider(), TestContext.Current.CancellationToken);
        await rig.AdvanceUntilAsync(Task.WhenAll(admitting, signingIn));

        Assert.Null(await admitting);
        Assert.Equal(RefusalReason.WrongPassword, (await signingIn).Refusal!.Reason);
        Assert.Empty(rig.Register.Players());
    }

    /// <summary>A relay also breaks the token's proof.</summary>
    [Fact]
    public async Task ARelayWithItsOwnCertificateIsRefusedWhenThePlayerHoldsAToken()
    {
        await using var rig = new SignInRig();
        await using var relay = new Relay(rig.Port);
        SignInAttempt rejoin = rig.Rejoining("Halyard");
        Task<GateAdmission?> admitting = rig.AcceptAsync();
        SocketTransport<SignInClientMessage, SignInHostMessage> client = await SignInRig.ConnectClientAsync(relay.Port);

        Task<SignInResult> signingIn = SignInClient.RunAsync(client, rejoin, new ManualTimeProvider(), TestContext.Current.CancellationToken);
        await rig.AdvanceUntilAsync(Task.WhenAll(admitting, signingIn));

        Assert.Null(await admitting);
        Assert.Equal(RefusalReason.SeatNotKept, (await signingIn).Refusal!.Reason);
    }

    /// <summary>With no password and no token nothing proves which host answered, which the warning says, so a relay goes unnoticed.</summary>
    [Fact]
    public async Task AWithoutAPasswordARelayGoesUnnoticedAsTheWarningSays()
    {
        await using var rig = new SignInRig();
        await using var relay = new Relay(rig.Port);
        Task<GateAdmission?> admitting = rig.AcceptAsync();
        SocketTransport<SignInClientMessage, SignInHostMessage> client = await SignInRig.ConnectClientAsync(relay.Port);

        SignInResult result = await SignInClient.RunAsync(client, SignInAttempt.Plain("Halyard"), new ManualTimeProvider(), TestContext.Current.CancellationToken);

        Assert.Equal(SignInOutcome.SignedIn, result.Outcome);
        await result.Transport!.DisposeAsync();
        await (await admitting)!.Transport.DisposeAsync();
    }

    /// <summary>A replayed request, sent on a new connection, fails because the host's nonce is new.</summary>
    [Fact]
    public async Task AReplayedRequestIsRefused()
    {
        await using var rig = new SignInRig(Password);
        (SocketTransport<SignInClientMessage, SignInHostMessage> first, Task<GateAdmission?> firstAdmitting) = await rig.OpenAsync();
        Greeting greeting = Assert.IsType<Greeting>(await first.ReceiveAsync(TestContext.Current.CancellationToken));
        byte[] clientNonce = new byte[32];
        PasswordKey key = PasswordKey.Create(Password, greeting.Salt);
        var context = new ProofContext(SignInProtocol.Number, first.Fingerprint, greeting.Nonce, clientNonce, greeting.Salt, greeting.RunId);
        var request = new SignInRequest(SignInProtocol.Number, SignInProtocol.GameVersion, "Halyard", clientNonce, [], SignInProof.Create(ProofKind.ClientPassword, key.Bytes, context, null), null, null);
        await first.SendAsync(request, TestContext.Current.CancellationToken);
        GateAdmission admitted = (await rig.AdvanceAndTakeAsync(firstAdmitting))!;

        (SocketTransport<SignInClientMessage, SignInHostMessage> second, Task<GateAdmission?> secondAdmitting) = await rig.OpenAsync();
        await second.ReceiveAsync(TestContext.Current.CancellationToken);
        await second.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Null(await rig.AdvanceAndTakeAsync(secondAdmitting));
        Assert.Equal(RefusalReason.WrongPassword, Assert.IsType<Refused>(await second.ReceiveAsync(TestContext.Current.CancellationToken)).Reason);
        await admitted.Transport.DisposeAsync();
        await first.DisposeAsync();
        await second.DisposeAsync();
    }

    /// <summary>A request with one changed nonce fails, because the proof covers it.</summary>
    [Fact]
    public async Task ATamperedNonceIsRefused()
    {
        await using var rig = new SignInRig(Password);
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();
        Greeting greeting = Assert.IsType<Greeting>(await client.ReceiveAsync(TestContext.Current.CancellationToken));
        byte[] clientNonce = new byte[32];
        PasswordKey key = PasswordKey.Create(Password, greeting.Salt);
        var context = new ProofContext(SignInProtocol.Number, client.Fingerprint, greeting.Nonce, clientNonce, greeting.Salt, greeting.RunId);
        byte[] proof = SignInProof.Create(ProofKind.ClientPassword, key.Bytes, context, null);
        byte[] changed = [.. clientNonce];
        changed[0] ^= 1;

        await client.SendAsync(new SignInRequest(SignInProtocol.Number, SignInProtocol.GameVersion, "Halyard", changed, [], proof, null, null), TestContext.Current.CancellationToken);

        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        await client.DisposeAsync();
    }

    /// <summary>The host's own proof sent back as the client's is refused, because the labels differ.</summary>
    [Fact]
    public async Task TheHostsProofSentBackAsTheClientsIsRefused()
    {
        await using var rig = new SignInRig(Password);
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await rig.OpenAsync();
        Greeting greeting = Assert.IsType<Greeting>(await client.ReceiveAsync(TestContext.Current.CancellationToken));
        byte[] clientNonce = new byte[32];
        PasswordKey key = PasswordKey.Create(Password, greeting.Salt);
        var context = new ProofContext(SignInProtocol.Number, client.Fingerprint, greeting.Nonce, clientNonce, greeting.Salt, greeting.RunId);
        byte[] hostProof = SignInProof.Create(ProofKind.HostPassword, key.Bytes, context, null);

        await client.SendAsync(new SignInRequest(SignInProtocol.Number, SignInProtocol.GameVersion, "Halyard", clientNonce, [], hostProof, null, null), TestContext.Current.CancellationToken);

        Assert.Null(await rig.AdvanceAndTakeAsync(admitting));
        await client.DisposeAsync();
    }

    /// <summary>A host that sends no proof to a client that proved the password is refused by the client, with the sentence for it.</summary>
    [Fact]
    public async Task AHostWithNoProofIsRefusedByTheClient() =>
        await AssertClientRefusesAsync(passwordRequired: true, (_, _, _) => null);

    /// <summary>A host that proves with a certificate other than its own is refused by the client.</summary>
    [Fact]
    public async Task AHostProofMadeForAnotherCertificateIsRefusedByTheClient() =>
        await AssertClientRefusesAsync(passwordRequired: true, (key, context, _) =>
        {
            var other = new ProofContext(context.ProtocolNumber, new byte[32], context.HostNonce, context.ClientNonce, context.Salt, context.RunId);
            return SignInProof.Create(ProofKind.HostPassword, key.Bytes, other, null);
        });

    /// <summary>A host that sends the client's own proof back is refused by the client.</summary>
    [Fact]
    public async Task AHostThatEchoesTheClientsProofIsRefusedByTheClient() =>
        await AssertClientRefusesAsync(passwordRequired: true, (_, _, request) => request.PasswordProof);

    /// <summary>Runs a scripted host that answers with a chosen proof, and checks that the client stops with the sentence for a wrong host.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the setup that the three tests above share.</para>
    /// <para>When to use: By those tests.</para>
    /// <para>Expected outcome: The client's result is <see cref="SignInOutcome.WrongHost"/> with the fixed sentence and no transport.</para>
    /// </remarks>
    /// <param name="passwordRequired">What the greeting says.</param>
    /// <param name="proofOf">Makes the host's proof from the key, the context and the request.</param>
    private static async Task AssertClientRefusesAsync(bool passwordRequired, Func<PasswordKey, ProofContext, SignInRequest, byte[]?> proofOf)
    {
        await using var rig = new SignInRig(Password);
        Task<SocketTransport<SignInHostMessage, SignInClientMessage>> accepting = rig.AcceptRawAsync();
        SocketTransport<SignInClientMessage, SignInHostMessage> client = await SignInRig.ConnectClientAsync(rig.Port);
        SocketTransport<SignInHostMessage, SignInClientMessage> host = await accepting;
        byte[] salt = new byte[16];
        salt[0] = 7;
        byte[] hostNonce = new byte[32];
        hostNonce[0] = 9;
        byte[] runId = new byte[16];
        await host.SendAsync(new Greeting(SignInProtocol.Number, SignInProtocol.GameVersion, passwordRequired, hostNonce, salt, runId), TestContext.Current.CancellationToken);

        Task<SignInResult> signingIn = SignInClient.RunAsync(client, new SignInAttempt("Halyard", Password, [], null), new ManualTimeProvider(), TestContext.Current.CancellationToken);
        var request = (SignInRequest)(await host.ReceiveAsync(TestContext.Current.CancellationToken))!;
        var context = new ProofContext(SignInProtocol.Number, host.Fingerprint, hostNonce, request.Nonce, salt, runId);
        PasswordKey key = PasswordKey.Create(Password, salt);
        await host.SendAsync(new Welcome("someone", proofOf(key, context, request), SignInStage.Match), TestContext.Current.CancellationToken);

        SignInResult result = await signingIn;
        Assert.Equal(SignInOutcome.WrongHost, result.Outcome);
        Assert.Equal("This is not the host you were looking for, or someone is in between.", result.Message);
        Assert.Null(result.Transport);
        await host.DisposeAsync();
    }

    /// <summary>Something between a client and a host, with a certificate of its own, that passes every byte on.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the attacker who sits between the two computers and shows the client a certificate that is not the host's.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: Accepts one client and copies decrypted bytes in both directions until either side closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Relay : IAsyncDisposable
    {
        /// <summary>The relay's own listener.</summary>
        /// <remarks>
        /// <para>Purpose: The client connects here and not to the host.</para>
        /// <para>When to use: By <see cref="Port"/> and the pump.</para>
        /// <para>Expected outcome: Listens on this computer.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly SocketListener _listener = new(0);

        /// <summary>The relay's own certificate.</summary>
        /// <remarks>
        /// <para>Purpose: Shows the client a fingerprint that is not the host's.</para>
        /// <para>When to use: By the pump.</para>
        /// <para>Expected outcome: A certificate made for this relay.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly HostCertificate _certificate = HostCertificate.Create(TimeProvider.System);

        /// <summary>The copying of the bytes.</summary>
        /// <remarks>
        /// <para>Purpose: Lets the disposal wait for it.</para>
        /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
        /// <para>Expected outcome: Ends when a connection closes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Task _pumping;

        /// <summary>Starts a relay in front of a host.</summary>
        /// <remarks>
        /// <para>Purpose: Makes the relay ready for one client.</para>
        /// <para>When to use: Before the client connects.</para>
        /// <para>Expected outcome: The relay listens and will connect to the host when a client arrives.</para>
        /// </remarks>
        /// <param name="hostPort">The port of the real host.</param>
        public Relay(int hostPort) => _pumping = Task.Run(() => PumpAsync(hostPort));

        /// <summary>The port that the client connects to.</summary>
        /// <remarks>
        /// <para>Purpose: Where the client believes the host is.</para>
        /// <para>When to use: By the tests.</para>
        /// <para>Expected outcome: A free port.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Port => _listener.Port;

        /// <summary>Stops the relay.</summary>
        /// <remarks>
        /// <para>Purpose: Releases the port and the certificate.</para>
        /// <para>When to use: At the end of a test.</para>
        /// <para>Expected outcome: Nothing is left open.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            _listener.Dispose();
            await _pumping.WaitAsync(TimeSpan.FromMinutes(2)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            _certificate.Dispose();
        }

        /// <summary>Accepts the client, connects to the host and copies bytes both ways.</summary>
        /// <remarks>
        /// <para>Purpose: The whole work of the relay.</para>
        /// <para>When to use: Started by the constructor.</para>
        /// <para>Expected outcome: Ends when either side closes or the listener is disposed.</para>
        /// </remarks>
        /// <param name="hostPort">The port of the real host.</param>
        private async Task PumpAsync(int hostPort)
        {
            try
            {
                using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(5));
                TcpClient accepted = await _listener.AcceptAsync(cancellation.Token);
                var toHost = new TcpClient();
                await toHost.ConnectAsync(IPAddress.Loopback, hostPort, cancellation.Token);
                await using SecureConnection clientSide = await SecureChannel.AcceptAsync(accepted, _certificate, new ManualTimeProvider(), cancellation.Token);
                await using SecureConnection hostSide = await SecureChannel.ConnectAsync(toHost, new ManualTimeProvider(), cancellation.Token);
                Task up = CopyAsync(clientSide, hostSide, cancellation.Token);
                Task down = CopyAsync(hostSide, clientSide, cancellation.Token);
                await Task.WhenAny(up, down);
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException or SocketException or SecureChannelException)
            {
                // The relay ends with the test.
            }
        }

        /// <summary>Copies decrypted bytes from one connection to the other.</summary>
        /// <remarks>
        /// <para>Purpose: Passes every line on, as an attacker who does not change anything would.</para>
        /// <para>When to use: By <see cref="PumpAsync"/>, once for each direction.</para>
        /// <para>Expected outcome: Ends when the source closes.</para>
        /// </remarks>
        /// <param name="from">The source.</param>
        /// <param name="to">The destination.</param>
        /// <param name="cancellationToken">Ends the copy.</param>
        private static async Task CopyAsync(SecureConnection from, SecureConnection to, CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[4096];
            while (true)
            {
                int read = await from.Stream.ReadAsync(buffer, cancellationToken);
                if (read == 0)
                {
                    return;
                }

                await to.Stream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                await to.Stream.FlushAsync(cancellationToken);
            }
        }
    }
}
