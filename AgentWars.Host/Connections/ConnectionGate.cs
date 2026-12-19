using System.Security.Cryptography;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Connections;

/// <summary>Owns a connection until it has signed in.</summary>
/// <remarks>
/// <para>Purpose: No session sees a connection that has not proved the password (or the token) and the version. The gate greets, reads one sign-in, answers one reason at a time (version, password or token, map, full), and only then raises the line limit and gives the connection the game's messages. It never logs a password, a proof, a token, a nonce or an address.</para>
/// <para>When to use: One for each run of a host, called by the accept loop for each connection once its handshake has finished. Connections of this process skip it.</para>
/// <para>Expected outcome: An admission, or null after a refusal, which has been sent and counted, and the transport closed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="secrets">The run's ID and the current password.</param>
/// <param name="register">The players of this run.</param>
/// <param name="requiredMapId">The map that the match is played on, or null while the host plays none.</param>
/// <param name="refusals">The log of refused connections.</param>
/// <param name="time">The clock, so tests can move time by hand.</param>
internal sealed class ConnectionGate(SignInSecrets secrets, PlayerRegister register, string? requiredMapId, RefusalLog refusals, TimeProvider time)
{
    /// <summary>The wrong passwords of each address.</summary>
    /// <remarks>
    /// <para>Purpose: Blocks passwords from an address that guesses.</para>
    /// <para>When to use: By <see cref="AdmitAsync"/>.</para>
    /// <para>Expected outcome: Never asked about a valid token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FailureLedger _failures = new(time);

    /// <summary>The map that every player needs.</summary>
    private volatile string? _requiredMapId = requiredMapId;

    /// <summary>The reason to refuse every sign-in as a number, or -1, so that any thread may read it.</summary>
    private int _refusesAll = -1;

    /// <summary>What the host is doing, which a welcome tells.</summary>
    /// <remarks>
    /// <para>Purpose: The client's next screen.</para>
    /// <para>When to use: Set by the code that owns the sessions, read by <see cref="AdmitAsync"/>.</para>
    /// <para>Expected outcome: The match, until a lobby exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private volatile SignInStage _stage = SignInStage.Match;

    /// <summary>What the host is doing now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the owner of the sessions say lobby or match.</para>
    /// <para>When to use: Set when the stage changes.</para>
    /// <para>Expected outcome: Read by the next sign-in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SignInStage Stage
    {
        get => _stage;
        set => _stage = value;
    }

    /// <summary>The map that every player needs, or null when no match or lobby has chosen one.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted game's lobby may change its map, and a player who lacks the new one is refused with the missing-map sentence.</para>
    /// <para>When to use: Set by a hosted game whenever the map of its lobby or match is known. Read for each sign-in, from any thread.</para>
    /// <para>Expected outcome: The initial value is the one given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? RequiredMapId
    {
        get => _requiredMapId;
        set => _requiredMapId = value;
    }

    /// <summary>The reason to refuse every sign-in that proved its password or token, or null to admit them.</summary>
    /// <remarks>
    /// <para>Purpose: Between two matches nothing is kept to show a player who signs in, so they are told that the match is over.</para>
    /// <para>When to use: Set by a hosted game after a match ended and cleared when the next lobby opens.</para>
    /// <para>Expected outcome: The refusal comes after the password or token check, so a stranger learns nothing about the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RefusalReason? RefusesAll
    {
        get => Volatile.Read(ref _refusesAll) is var code && code >= 0 ? (RefusalReason)code : null;
        set => Volatile.Write(ref _refusesAll, value is { } reason ? (int)reason : -1);
    }

    /// <summary>Tells whether a seat is open for a new player.</summary>
    /// <remarks>
    /// <para>Purpose: A match that is running has a fixed number of seats, so a stranger who signs in when none is open could only wait, and is refused. A lobby has no such check, and neither has a rejoin with a token.</para>
    /// <para>When to use: Set by the code that owns the running session. It is read on the gate's own tasks, so it must be safe to call from any thread.</para>
    /// <para>Expected outcome: Null means that every new player is let in while there is room.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? SeatOpen { get; set; }

    /// <summary>The log of refused connections.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the accept loop count the connections that it closes before the gate sees them.</para>
    /// <para>When to use: By the accept loop.</para>
    /// <para>Expected outcome: The log that the gate was made with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RefusalLog Refusals => refusals;

    /// <summary>The clock of the gate.</summary>
    /// <remarks>
    /// <para>Purpose: The accept loop's ten seconds for an unsigned connection run on the same clock as the gate's waits.</para>
    /// <para>When to use: By the accept loop.</para>
    /// <para>Expected outcome: The clock that the gate was made with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeProvider Time => time;

    /// <summary>The wrong passwords of each address, for tests.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see the bound on remembered addresses.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: The gate's own ledger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal FailureLedger Failures => _failures;

    /// <summary>Runs the sign-in of one connection.</summary>
    /// <remarks>
    /// <para>Purpose: Greets, reads the sign-in, decides, answers, and hands over a connection that may play.</para>
    /// <para>When to use: By the accept loop, under a token that ends when the unsigned connection's ten seconds are over or the match ends.</para>
    /// <para>Expected outcome: An admission, or null when the connection was refused or went away. A refusal is sent within two seconds of its own limit, counted in the log, and the transport is closed.</para>
    /// </remarks>
    /// <param name="transport">The transport of the connection, with the sign-in messages and the small line limit.</param>
    /// <param name="addressKey">The key of the peer's address, for the limits. Never logged.</param>
    /// <param name="cancellationToken">Ends the sign-in when its time is over or the host stops.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled. The transport is closed.</exception>
    public async Task<GateAdmission?> AdmitAsync(SocketTransport<SignInHostMessage, SignInClientMessage> transport, string addressKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transport);
        try
        {
            PasswordState password = secrets.Current;
            byte[] hostNonce = RandomNumberGenerator.GetBytes(ProofContext.NonceBytes);
            await transport.SendAsync(new Greeting(SignInProtocol.Number, SignInProtocol.GameVersion, password.Required, hostNonce, password.Salt, secrets.RunId), cancellationToken).ConfigureAwait(false);
            SignInClientMessage? received;
            try
            {
                received = await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (FormatException)
            {
                received = null;
            }

            if (received is not SignInRequest request)
            {
                return await RefuseAsync(transport, new Refusal(RefusalReason.NotAHost, null), cancellationToken).ConfigureAwait(false);
            }

            Verdict verdict = await DecideAsync(request, password, hostNonce, transport.Fingerprint, addressKey, cancellationToken).ConfigureAwait(false);
            if (verdict.Refusal is { } refusal)
            {
                return await RefuseAsync(transport, refusal, cancellationToken).ConfigureAwait(false);
            }

            return await WelcomeAsync(transport, verdict, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException or System.Net.Sockets.SocketException)
        {
            // The connection ended or ran out of time before it signed in. Nothing about it is logged.
            await transport.DisposeAsync().ConfigureAwait(false);
            if (exception is OperationCanceledException)
            {
                throw;
            }

            refusals.Record(RefusalReason.NotAHost);
            return null;
        }
    }

    /// <summary>Decides on one sign-in.</summary>
    /// <remarks>
    /// <para>Purpose: Answers one reason at a time, in this order: version, password or token, map, full. A missing map is told only after the password, so a stranger learns nothing about the match.</para>
    /// <para>When to use: By <see cref="AdmitAsync"/>.</para>
    /// <para>Expected outcome: A refusal, or the connection that was added to the register and the host's proof.</para>
    /// </remarks>
    /// <param name="request">The client's sign-in.</param>
    /// <param name="password">The key and salt that the greeting carried.</param>
    /// <param name="hostNonce">The nonce of the greeting.</param>
    /// <param name="fingerprint">The fingerprint of this host's own certificate.</param>
    /// <param name="addressKey">The key of the peer's address.</param>
    /// <param name="cancellationToken">Ends the wait after a wrong password.</param>
    private async Task<Verdict> DecideAsync(SignInRequest request, PasswordState password, byte[] hostNonce, byte[] fingerprint, string addressKey, CancellationToken cancellationToken)
    {
        if (request.ProtocolNumber != SignInProtocol.Number || !string.Equals(request.GameVersion, SignInProtocol.GameVersion, StringComparison.Ordinal))
        {
            return Verdict.Refuse(RefusalReason.OtherVersion);
        }

        ProofContext context;
        try
        {
            context = new ProofContext(SignInProtocol.Number, fingerprint, hostNonce, request.Nonce, password.Salt, secrets.RunId);
        }
        catch (ArgumentException)
        {
            return Verdict.Refuse(RefusalReason.NotAHost);
        }

        byte[]? hostProof = null;
        string? rejoining = null;
        if (request.PlayerId is { } playerId && request.TokenProof is { } tokenProof)
        {
            byte[]? token = register.TokenOf(playerId);
            if (token is null || !SignInProof.Matches(SignInProof.Create(ProofKind.ClientToken, token, context, playerId), tokenProof))
            {
                return await FailAsync(RefusalReason.SeatNotKept, addressKey, cancellationToken).ConfigureAwait(false);
            }

            hostProof = SignInProof.Create(ProofKind.HostToken, token, context, playerId);
            rejoining = playerId;
        }
        else if (password.Key is { } key)
        {
            if (_failures.IsBlocked(addressKey))
            {
                return Verdict.Refuse(RefusalReason.TooManyTries);
            }

            if (!SignInProof.Matches(SignInProof.Create(ProofKind.ClientPassword, key.Bytes, context, null), request.PasswordProof))
            {
                return await FailAsync(RefusalReason.WrongPassword, addressKey, cancellationToken).ConfigureAwait(false);
            }

            hostProof = SignInProof.Create(ProofKind.HostPassword, key.Bytes, context, null);
        }
        else if (request.PasswordProof is not null)
        {
            return Verdict.Refuse(RefusalReason.NoPasswordNeeded);
        }

        if (RefusesAll is { } closed)
        {
            return Verdict.Refuse(closed);
        }

        if (RequiredMapId is { } required && !KnownMaps(request).Contains(required, StringComparer.Ordinal))
        {
            return Verdict.Refuse(RefusalReason.MissingMap, required);
        }

        if (rejoining is null && SeatOpen is { } seatOpen && !seatOpen())
        {
            return Verdict.Refuse(RefusalReason.EverySeatTaken);
        }

        PlayerConnection? connection = rejoining is not null
            ? register.TryRejoin(rejoining)
            : register.TryAdd(Cleaned(request.Name), SignInLimits.MaxSignedIn, [.. KnownMaps(request)]);
        return connection is { } admitted
            ? new Verdict(null, admitted, hostProof)
            : Verdict.Refuse(rejoining is not null ? RefusalReason.SeatNotKept : RefusalReason.Full);
    }

    /// <summary>Counts a failure and refuses after a wait.</summary>
    /// <remarks>
    /// <para>Purpose: A wrong password or token proof counts against the address and is answered after a second, so guessing is slow.</para>
    /// <para>When to use: By <see cref="DecideAsync"/>.</para>
    /// <para>Expected outcome: A refusal with the reason.</para>
    /// </remarks>
    /// <param name="reason">The reason to tell.</param>
    /// <param name="addressKey">The key of the peer's address.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    private async Task<Verdict> FailAsync(RefusalReason reason, string addressKey, CancellationToken cancellationToken)
    {
        _failures.Record(addressKey);
        await Task.Delay(SignInLimits.WrongPasswordDelay, time, cancellationToken).ConfigureAwait(false);
        return Verdict.Refuse(reason);
    }

    /// <summary>Lists the client's maps that this game knows, at most the allowed number.</summary>
    /// <remarks>
    /// <para>Purpose: A stranger's list is bounded and filtered before it is compared.</para>
    /// <para>When to use: By <see cref="DecideAsync"/>.</para>
    /// <para>Expected outcome: Only IDs of the catalog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The sign-in.</param>
    private static IEnumerable<string> KnownMaps(SignInRequest request) =>
        request.MapIds.Take(SignInLimits.MaxMapIds).Where(MapCatalog.Exists);

    /// <summary>Cleans a player's name.</summary>
    /// <remarks>
    /// <para>Purpose: Names are cleaned as nicknames are, and an empty one becomes Player.</para>
    /// <para>When to use: By <see cref="DecideAsync"/>.</para>
    /// <para>Expected outcome: A name of 1 to 16 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name that was sent.</param>
    private static string Cleaned(string name)
    {
        string cleaned = Nicknames.Normalize(name);
        return cleaned.Length == 0 ? "Player" : cleaned;
    }

    /// <summary>Sends the refusal, counts it and closes the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a sign-in that the gate decided against. Sending takes at most the limit for refusals, whatever the client does.</para>
    /// <para>When to use: By <see cref="AdmitAsync"/>.</para>
    /// <para>Expected outcome: Null, the transport closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The transport.</param>
    /// <param name="refusal">The reason and its detail.</param>
    /// <param name="cancellationToken">Ends the send when the host stops.</param>
    private async Task<GateAdmission?> RefuseAsync(SocketTransport<SignInHostMessage, SignInClientMessage> transport, Refusal refusal, CancellationToken cancellationToken)
    {
        refusals.Record(refusal.Reason);
        try
        {
            using var limit = new CancellationTokenSource(SignInLimits.RefusalSendLimit, time);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
            await transport.SendAsync(new Refused(refusal.Reason, SignInProtocol.Number, SignInProtocol.GameVersion, refusal.Detail), linked.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException or System.Net.Sockets.SocketException)
        {
            // A client that does not read, or has gone, gets nothing more.
            GameLog.Debug("A refusal could not be sent");
        }
        finally
        {
            await transport.DisposeAsync().ConfigureAwait(false);
        }

        return null;
    }

    /// <summary>Sends the welcome and gives the connection the game's messages.</summary>
    /// <remarks>
    /// <para>Purpose: Raises the line limit before the welcome, so the first long line of the client is never read under the small limit.</para>
    /// <para>When to use: By <see cref="AdmitAsync"/> for an accepted sign-in.</para>
    /// <para>Expected outcome: An admission whose transport tells the register when it ends. If the welcome cannot be sent, the player is counted out again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The transport.</param>
    /// <param name="verdict">The accepted verdict.</param>
    /// <param name="cancellationToken">Ends the send.</param>
    private async Task<GateAdmission?> WelcomeAsync(SocketTransport<SignInHostMessage, SignInClientMessage> transport, Verdict verdict, CancellationToken cancellationToken)
    {
        PlayerConnection connection = verdict.Connection!.Value;
        try
        {
            transport.RaiseLineLimit();
            await transport.SendAsync(new Welcome(connection.PlayerId, verdict.HostProof, _stage), cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            register.Disconnect(connection);
            throw;
        }

        return new GateAdmission(new RegisteredTransport(transport.Reframe<HostMessage, ClientMessage>(), register, connection), connection.PlayerId);
    }

    /// <summary>The reason for a refusal and what it names.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the facts of a <see cref="Refused"/>.</para>
    /// <para>When to use: Inside the gate.</para>
    /// <para>Expected outcome: Never leaves the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Reason">The reason.</param>
    /// <param name="Detail">The map ID for a missing map, or null.</param>
    private sealed record Refusal(RefusalReason Reason, string? Detail);

    /// <summary>The gate's decision on one sign-in.</summary>
    /// <remarks>
    /// <para>Purpose: Either a refusal, or the connection that was added to the register and the host's proof for it.</para>
    /// <para>When to use: Inside the gate.</para>
    /// <para>Expected outcome: Never leaves the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Refusal">The refusal, or null for an admission.</param>
    /// <param name="Connection">The connection that was added, for an admission.</param>
    /// <param name="HostProof">The host's proof, or null when the client sent none.</param>
    private sealed record Verdict(Refusal? Refusal, PlayerConnection? Connection, byte[]? HostProof)
    {
        /// <summary>Makes a refusal.</summary>
        /// <param name="reason">The reason.</param>
        /// <param name="detail">What the refusal names, or null.</param>
        public static Verdict Refuse(RefusalReason reason, string? detail = null) => new(new Refusal(reason, detail), null, null);
    }
}
