using AgentWars.Core.Network;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A host that a test plays by hand, behind a real TLS socket and the real sign-in.</summary>
/// <remarks>
/// <para>Purpose: Tests of <see cref="RemoteConnection"/> need a host that can cut a connection at a chosen moment and send chosen messages, which a real hosted match cannot do on demand.</para>
/// <para>When to use: In tests of the client's connection. Each connection is accepted by one call of <see cref="AcceptAsync"/>.</para>
/// <para>Expected outcome: The gate of the host checks the sign-in as it does in a match. Everything after it is what the test sends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RemoteHostRig : IAsyncDisposable
{
    /// <summary>The sign-in side of the host.</summary>
    private readonly SignInRig _rig;

    /// <summary>Makes a host.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a listener on a free loopback port.</para>
    /// <para>When to use: Once for each host of a test.</para>
    /// <para>Expected outcome: A host that waits for <see cref="AcceptAsync"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="password">The password, or null for none.</param>
    /// <param name="certificate">A certificate to share with another host, or null for its own.</param>
    public RemoteHostRig(string? password = null, HostCertificate? certificate = null) => _rig = new SignInRig(password, null, certificate);

    /// <summary>The register of players.</summary>
    public PlayerRegister Register => _rig.Register;

    /// <summary>The certificate.</summary>
    public HostCertificate Certificate => _rig.Certificate;

    /// <summary>The run's ID.</summary>
    public byte[] RunId => _rig.Secrets.RunId;

    /// <summary>The address on this computer.</summary>
    public HostAddress Address => new("127.0.0.1", _rig.Port);

    /// <summary>The port.</summary>
    public int Port => _rig.Port;

    /// <summary>Starts waiting for one connection and its sign-in.</summary>
    /// <remarks>
    /// <para>Purpose: A test starts the accept before the client connects.</para>
    /// <para>When to use: Once before each connection that is meant to sign in.</para>
    /// <para>Expected outcome: A task that gives the admission, or null when the sign-in was refused or cut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<GateAdmissionHandle?> AcceptAsync() => Task.Run(async () =>
    {
        // A refusal waits on the host's own clock, which only moves here, and only when a timer is due.
        var admission = await _rig.AdvanceAndTakeAsync(_rig.AcceptAsync());
        return admission is null ? null : new GateAdmissionHandle(admission.Transport, admission.PlayerId, this);
    });

    /// <summary>Accepts a connection that stops after the handshake.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test cut a connection before the greeting.</para>
    /// <para>When to use: In place of <see cref="AcceptAsync"/>.</para>
    /// <para>Expected outcome: The raw transport, which the test may close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<SocketTransport<SignInHostMessage, SignInClientMessage>> AcceptRawAsync() => _rig.AcceptRawAsync();

    /// <summary>Closes the listener.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the port.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: Nothing is left open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => _rig.DisposeAsync();

    /// <summary>One admitted connection, which a test sends to and reads from.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test the host's end of a signed-in connection and the register's side of the player.</para>
    /// <para>When to use: Returned by <see cref="AcceptAsync"/>.</para>
    /// <para>Expected outcome: Messages sent here reach the client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Transport">The host's end.</param>
    /// <param name="PlayerId">The register's ID of the player.</param>
    /// <param name="Rig">The host.</param>
    internal sealed record GateAdmissionHandle(ITransport<HostMessage, ClientMessage> Transport, string PlayerId, RemoteHostRig Rig)
    {
        /// <summary>Gives the player a seat and sends its token.</summary>
        /// <remarks>
        /// <para>Purpose: A player who holds a seat has a token to come back with.</para>
        /// <para>When to use: After the sign-in.</para>
        /// <para>Expected outcome: The token is in the register and the client received it.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="seat">The seat number.</param>
        public async Task<byte[]> GiveSeatAsync(int seat)
        {
            byte[] token = Rig.Register.IssueToken(PlayerId, seat)!;
            await Transport.SendAsync(new SeatToken(new SeatId(seat), token), CancellationToken.None);
            return token;
        }

        /// <summary>Sends a message to the client.</summary>
        /// <remarks>
        /// <para>Purpose: Shorter in a test.</para>
        /// <para>When to use: Wherever a test sends.</para>
        /// <para>Expected outcome: The message is written.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="message">The message.</param>
        public Task SendAsync(HostMessage message) => Transport.SendAsync(message, CancellationToken.None);

        /// <summary>Reads the next message of the client.</summary>
        /// <remarks>
        /// <para>Purpose: Lets a test see what the client sent.</para>
        /// <para>When to use: Wherever a test reads.</para>
        /// <para>Expected outcome: The message, or null when the client closed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Task<ClientMessage?> ReceiveAsync() => Transport.ReceiveAsync(CancellationToken.None);
    }
}
