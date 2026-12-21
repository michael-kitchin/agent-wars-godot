using System.Net;
using System.Net.Sockets;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A host's gate and a way to sign in to it over a real encrypted connection on this computer.</summary>
/// <remarks>
/// <para>Purpose: Lets the sign-in tests run the real handshake, the real gate and the real sign-in client with no session and no accept loop, on a clock that the test moves by hand.</para>
/// <para>When to use: In tests of the gate, the sign-in client and the proofs.</para>
/// <para>Expected outcome: Each call makes one connection and returns what the gate and the client came to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SignInRig : IAsyncDisposable
{
    /// <summary>The longest that any wait of a test may take, so a fault cannot hang the run.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a hang into a failure.</para>
    /// <para>When to use: By every wait of this class.</para>
    /// <para>Expected outcome: Five minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan HangLimit = TimeSpan.FromMinutes(5);

    /// <summary>The listener that connections come to.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts the sockets of the tests.</para>
    /// <para>When to use: By <see cref="SignInAsync"/>.</para>
    /// <para>Expected outcome: Listens on this computer on a free port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SocketListener _listener = new(0);

    /// <summary>Whether the certificate belongs to another rig, so this one must not dispose it.</summary>
    /// <remarks>
    /// <para>Purpose: A test of a host that was replaced uses two rigs with one certificate.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: False when the rig made its own certificate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly bool _sharesCertificate;

    /// <summary>Makes a rig.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the gate with the given password and map.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A rig with its own certificate, register and clock.</para>
    /// </remarks>
    /// <param name="password">The password of the host, or null for none.</param>
    /// <param name="mapId">The map that players must have, or null.</param>
    public SignInRig(string? password = null, string? mapId = null, HostCertificate? certificate = null)
    {
        _sharesCertificate = certificate is not null;
        Certificate = certificate ?? HostCertificate.Create(TimeProvider.System);
        Secrets = new SignInSecrets(password);
        Gate = new ConnectionGate(Secrets, Register, mapId, new RefusalLog(Clock), Clock);
    }

    /// <summary>The clock of the gate.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test move the time of the delays and the windows.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: Starts at its own fixed time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ManualTimeProvider Clock { get; } = new();

    /// <summary>The players of the run.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look at the register and give a player a token.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The register of the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerRegister Register { get; } = new();

    /// <summary>The run's ID and password.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the run's ID and change the password.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The secrets of the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SignInSecrets Secrets { get; }

    /// <summary>The gate.</summary>
    /// <remarks>
    /// <para>Purpose: The object under test.</para>
    /// <para>When to use: By tests that call it directly.</para>
    /// <para>Expected outcome: The gate of this rig.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ConnectionGate Gate { get; }

    /// <summary>The certificate of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test replace it by another.</para>
    /// <para>When to use: By <see cref="SignInAsync"/>.</para>
    /// <para>Expected outcome: A certificate made for this rig.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostCertificate Certificate { get; }

    /// <summary>The port of the listener.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test put something between the client and the host.</para>
    /// <para>When to use: By tests with a relay.</para>
    /// <para>Expected outcome: A free port, chosen by the system.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Port => _listener.Port;

    /// <summary>Accepts one connection and gives its host end to the test, with no gate.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test play the host's side by hand, such as a host that cannot prove itself.</para>
    /// <para>When to use: By tests of the client's checks.</para>
    /// <para>Expected outcome: The host's transport with the small line limit, once a client has connected and shaken hands.</para>
    /// </remarks>
    public async Task<SocketTransport<SignInHostMessage, SignInClientMessage>> AcceptRawAsync()
    {
        CancellationToken token = new CancellationTokenSource(HangLimit).Token;
        TcpClient accepted = await _listener.AcceptAsync(token);
        // The handshake's limit is not what these tests check, and a busy machine can take longer than it, so its clock never moves.
        SecureConnection hostSide = await SecureChannel.AcceptAsync(accepted, Certificate, new ManualTimeProvider(), token);
        return new SocketTransport<SignInHostMessage, SignInClientMessage>(hostSide, SignInLimits.UnsignedLineBytes);
    }

    /// <summary>Accepts one connection and runs the gate on it.</summary>
    /// <remarks>
    /// <para>Purpose: The host's side of a sign-in that the test starts from the client's side, possibly through a relay.</para>
    /// <para>When to use: Before the client connects.</para>
    /// <para>Expected outcome: A task that ends with the gate's answer.</para>
    /// </remarks>
    /// <param name="address">The address key that the gate counts failures under.</param>
    public Task<GateAdmission?> AcceptAsync(string address = "127.0.0.1") => Task.Run(async () =>
    {
        SocketTransport<SignInHostMessage, SignInClientMessage> host = await AcceptRawAsync();
        return await Gate.AdmitAsync(host, address, new CancellationTokenSource(HangLimit).Token);
    });

    /// <summary>Connects a client to a port on this computer and shakes hands.</summary>
    /// <remarks>
    /// <para>Purpose: The client's side of a connection, to the host or to a relay.</para>
    /// <para>When to use: After <see cref="AcceptAsync"/> or <see cref="AcceptRawAsync"/> has been started.</para>
    /// <para>Expected outcome: The client's transport with the small line limit.</para>
    /// </remarks>
    /// <param name="port">The port to connect to.</param>
    public static async Task<SocketTransport<SignInClientMessage, SignInHostMessage>> ConnectClientAsync(int port)
    {
        CancellationToken token = new CancellationTokenSource(HangLimit).Token;
        var plain = new TcpClient();
        await plain.ConnectAsync(IPAddress.Loopback, port, token);
        // The handshake's limit is not what these tests check, and a busy machine can take longer than it, so its clock never moves.
        SecureConnection clientSide = await SecureChannel.ConnectAsync(plain, new ManualTimeProvider(), token);
        return new SocketTransport<SignInClientMessage, SignInHostMessage>(clientSide, SignInLimits.UnsignedLineBytes);
    }

    /// <summary>Opens a connection to the gate and gives the client's end to the test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test play the client's side by hand, such as a client of another version or one that sends a game request first.</para>
    /// <para>When to use: By tests that need to say exactly what the client sends.</para>
    /// <para>Expected outcome: The client's transport with the small line limit, and the gate's work on the other end, already started.</para>
    /// </remarks>
    /// <param name="address">The address key that the gate counts failures under.</param>
    public async Task<(SocketTransport<SignInClientMessage, SignInHostMessage> Client, Task<GateAdmission?> Admitting)> OpenAsync(string address = "127.0.0.1")
    {
        Task<GateAdmission?> admitting = AcceptAsync(address);
        return (await ConnectClientAsync(Port), admitting);
    }

    /// <summary>Moves the manual clock until a task is done.</summary>
    /// <remarks>
    /// <para>Purpose: The wait that follows a wrong password runs on the manual clock, so it ends only when the test moves that clock.</para>
    /// <para>When to use: By tests that wait for a sign-in that is refused for a wrong proof.</para>
    /// <para>Expected outcome: The task is complete when this returns.</para>
    /// </remarks>
    /// <param name="task">The task to wait for.</param>
    public async Task AdvanceUntilAsync(Task task)
    {
        ArgumentNullException.ThrowIfNull(task);
        CancellationToken token = new CancellationTokenSource(HangLimit).Token;
        while (!task.IsCompleted)
        {
            // Only a timer due within the step is moved. The ten seconds of a sign-in wait on the same clock, and a slow handshake must not let them run out while the loop spins.
            if (Clock.TimersDueWithin(SignInLimits.WrongPasswordDelay) > 0)
            {
                Clock.Advance(SignInLimits.WrongPasswordDelay);
            }

            await Task.WhenAny(task, Task.Delay(TimeSpan.FromMilliseconds(5), token));
        }

        await task;
    }

    /// <summary>Moves the manual clock until the gate is done with a connection, and returns what it admitted.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test that plays the client by hand end with the gate's answer.</para>
    /// <para>When to use: After the client's side of a hand-made sign-in.</para>
    /// <para>Expected outcome: The admission, or null.</para>
    /// </remarks>
    /// <param name="admitting">The gate's work on the connection.</param>
    public async Task<GateAdmission?> AdvanceAndTakeAsync(Task<GateAdmission?> admitting)
    {
        ArgumentNullException.ThrowIfNull(admitting);
        await AdvanceUntilAsync(admitting);
        return await admitting;
    }

    /// <summary>Signs in to the gate from a client on this computer.</summary>
    /// <remarks>
    /// <para>Purpose: Runs both sides of one sign-in at once, with the real sign-in client.</para>
    /// <para>When to use: By a test, once for each connection.</para>
    /// <para>Expected outcome: What the gate admitted, or null, and what the client came to.</para>
    /// </remarks>
    /// <param name="attempt">What the player brings.</param>
    /// <param name="address">The address key that the gate counts failures under.</param>
    public async Task<(GateAdmission? Admission, SignInResult Result)> SignInAsync(SignInAttempt attempt, string address = "127.0.0.1")
    {
        (SocketTransport<SignInClientMessage, SignInHostMessage> client, Task<GateAdmission?> admitting) = await OpenAsync(address);
        Task<SignInResult> signingIn = SignInClient.RunAsync(client, attempt, new ManualTimeProvider(), CancellationToken.None);
        await AdvanceUntilAsync(Task.WhenAll(admitting, signingIn));
        return (await admitting, await signingIn);
    }

    /// <summary>Makes a sign-in attempt for a player who rejoins.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a made-up player a token in the register and returns what the player would keep.</para>
    /// <para>When to use: By tests of the token's proof.</para>
    /// <para>Expected outcome: A token for a player who is away.</para>
    /// </remarks>
    /// <param name="name">The player's name.</param>
    public SignInAttempt Rejoining(string name)
    {
        PlayerConnection? first = Register.TryAdd(name, 100) ?? throw new InvalidOperationException("The register is full.");
        byte[] token = Register.IssueToken(first.Value.PlayerId)!;
        Register.Disconnect(first.Value);
        return new SignInAttempt(name, null, [], new RejoinToken(Secrets.RunId, first.Value.PlayerId, token));
    }

    /// <summary>Closes the listener and the certificate.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the port.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: Nothing is left open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        _listener.Dispose();
        if (!_sharesCertificate)
        {
            Certificate.Dispose();
        }

        return ValueTask.CompletedTask;
    }
}
