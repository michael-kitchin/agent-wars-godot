using System.Net.Sockets;
using System.Security.Cryptography;
using AgentWars.Core.Logging;
using AgentWars.Core.Network;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>A client's connection to a host on another computer, which comes back by itself.</summary>
/// <remarks>
/// <para>Purpose: Connects, runs the handshake, signs in, and gives a <see cref="SeatClient"/> the transport. When the connection is lost it signs in again with the player's token, up to <see cref="ReconnectSchedule.Attempts"/> times, and gives the new connection to a new <see cref="SeatClient"/>, so the pairing of views and playbacks starts afresh. It stops at once for a goodbye, a refusal, another certificate or another run, and for a player who holds no seat, because nothing proves that player again.</para>
/// <para>When to use: One for each joined game, by the console's join mode and by the game's join and lobby screens. Call <see cref="ConnectAsync"/> once, then poll <see cref="TryRead"/> and <see cref="TryReadState"/> from the screen's thread and send requests through <see cref="Client"/>.</para>
/// <para>Expected outcome: The password is used for the first sign-in only and is dropped after it. A request that was on its way when the connection broke is not sent again. Nothing here logs an address, a name, a token or the text of a connection error.</para>
/// <para>Exceptions: <see cref="ConnectAsync"/> throws <see cref="OperationCanceledException"/> when it is cancelled. Everything else ends in a state.</para>
/// </remarks>
public sealed class RemoteConnection : IAsyncDisposable
{
    /// <summary>The host's address, as typed.</summary>
    private readonly HostAddress _address;

    /// <summary>The clock, the network and the list of recent games.</summary>
    private readonly RemoteConnectionOptions _options;

    /// <summary>Guards the fields that the supervisor, the reading threads and the screen share.</summary>
    private readonly object _gate = new();

    /// <summary>Ends the supervisor and every attempt.</summary>
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>Holds the state and the changes that a screen has not read.</summary>
    private readonly RemoteStateKeeper _states = new();

    /// <summary>The clients that updates may still be read from, oldest first. The screen reads the first.</summary>
    private readonly Queue<SeatClient> _clients = new();

    /// <summary>What the player brings. The password is dropped once the first sign-in succeeded.</summary>
    private SignInAttempt _attempt;

    /// <summary>The client of the connection that is up now, or the last one.</summary>
    private SeatClient? _active;

    /// <summary>The fingerprint of the certificate seen at the first sign-in. Another one ends the attempts.</summary>
    private byte[]? _fingerprint;

    /// <summary>The ID of the host's run that the token belongs to.</summary>
    private byte[]? _runId;

    /// <summary>The player's ID in that run.</summary>
    private string? _playerId;

    /// <summary>The token that opens the player's seat, or null while the player holds none.</summary>
    private RejoinToken? _token;

    /// <summary>The goodbye of the connection that is up, or null.</summary>
    private GoodbyeReason? _goodbye;

    /// <summary>The task that watches the connection and brings it back.</summary>
    private Task _supervisor = Task.CompletedTask;

    /// <summary>Whether <see cref="DisposeAsync"/> has run.</summary>
    private int _disposed;

    /// <summary>The host's address, as this connection was told it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client offer to copy the address that other players join by.</para>
    /// <para>When to use: By the Players tab of a joined client.</para>
    /// <para>Expected outcome: The address given at construction. It holds no password and no token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostAddress Address => _address;

    /// <summary>Makes a connection that has not connected yet.</summary>
    /// <remarks>
    /// <para>Purpose: Names the host, what the player brings and, for tests, the clock and the network.</para>
    /// <para>When to use: Once for each game that is joined.</para>
    /// <para>Expected outcome: Nothing is connected until <see cref="ConnectAsync"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The host's address.</param>
    /// <param name="attempt">The name, the password and, for a player who comes back, the token.</param>
    /// <param name="options">The clock and the network, or null for the system's.</param>
    public RemoteConnection(HostAddress address, SignInAttempt attempt, RemoteConnectionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        _address = address;
        _attempt = attempt;
        _options = options ?? new RemoteConnectionOptions();
        _token = attempt.Rejoin;
        _runId = attempt.Rejoin?.RunId;
        _playerId = attempt.Rejoin?.PlayerId;
    }

    /// <summary>The state now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a screen draw its banner.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: The newest state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RemoteState State => _states.Current;

    /// <summary>The client of the connection that is up, to send requests through.</summary>
    /// <remarks>
    /// <para>Purpose: Orders, lobby requests and the controls go out through it.</para>
    /// <para>When to use: After <see cref="ConnectAsync"/> signed in. A request sent while reconnecting is dropped and not sent again.</para>
    /// <para>Expected outcome: Null before the first sign-in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatClient? Client
    {
        get
        {
            lock (_gate)
            {
                return _active;
            }
        }
    }

    /// <summary>The token that opens the player's seat, once one arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the screen know whether a lost connection can be restored.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: Null for a player who holds no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RejoinToken? Token
    {
        get
        {
            lock (_gate)
            {
                return _token;
            }
        }
    }

    /// <summary>Connects and signs in once.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the first connection. A host that has not started yet is tried again until the first connection timeout.</para>
    /// <para>When to use: Once, before anything is read.</para>
    /// <para>Expected outcome: The state after the attempt: signed in, or ended with the reason. A signed-in connection is watched from then on.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token is cancelled.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the attempt.</param>
    public async Task<RemoteState> ConnectAsync(CancellationToken cancellationToken)
    {
        _states.Set(new RemoteState(RemoteStage.Connecting, 0, RemoteEnd.None, null, string.Empty));
        SocketTransport<SignInClientMessage, SignInHostMessage> transport;
        try
        {
            transport = await ConnectionRetry.RunAsync(token => _options.Connect(_address, token), _options.FirstConnectTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (SecureChannelException)
        {
            return _states.End(RemoteEnd.Unreachable, RemoteTexts.NotSecure);
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or SocketException)
        {
            return _states.End(RemoteEnd.Unreachable, RemoteTexts.Unreachable);
        }

        lock (_gate)
        {
            _fingerprint = transport.Fingerprint;
        }

        SignInResult result = await SignInClient.RunAsync(transport, _attempt, _options.Time, cancellationToken).ConfigureAwait(false);
        if (result.Outcome != SignInOutcome.SignedIn)
        {
            return _states.EndFor(result);
        }

        _attempt = _attempt with { Password = null };
        Adopt(result);
        _supervisor = Task.Run(() => SuperviseAsync(false), CancellationToken.None);
        return State;
    }

    /// <summary>Tries again by hand after every attempt failed.</summary>
    /// <remarks>
    /// <para>Purpose: A player may ask for another round after the last attempt.</para>
    /// <para>When to use: When <see cref="RemoteState.CanRetry"/> is true.</para>
    /// <para>Expected outcome: A new round of attempts starts. Nothing happens in any other state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Retry()
    {
        lock (_gate)
        {
            if (!_states.Current.CanRetry || _token is null || !_supervisor.IsCompleted || _lifetime.IsCancellationRequested)
            {
                return;
            }

            _supervisor = Task.Run(() => SuperviseAsync(true), CancellationToken.None);
        }
    }

    /// <summary>Takes the next update, if there is one.</summary>
    /// <remarks>
    /// <para>Purpose: Reads from every connection in turn: the old one until it is empty, then the one that replaced it.</para>
    /// <para>When to use: Once each frame, until it returns false. The end of a connection is not an update here, and <see cref="State"/> tells it.</para>
    /// <para>Expected outcome: True with the oldest update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">Receives the update.</param>
    public bool TryRead(out ClientUpdate? update)
    {
        while (true)
        {
            SeatClient? head;
            lock (_gate)
            {
                head = _clients.Count > 0 ? _clients.Peek() : null;
            }

            if (head is null)
            {
                update = null;
                return false;
            }

            // Closed is read first, because everything of a connection is queued before it closes.
            bool closed = head.Closed.IsCompleted;
            if (head.TryRead(out update))
            {
                if (update is ConnectionClosed)
                {
                    continue;
                }

                return true;
            }

            lock (_gate)
            {
                if (!closed || _clients.Count < 2)
                {
                    return false;
                }

                _clients.Dequeue();
            }
        }
    }

    /// <summary>Takes the next change of state, if there is one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a screen react to each step: reconnecting 1, reconnecting 2, signed in.</para>
    /// <para>When to use: Once each frame, until it returns false.</para>
    /// <para>Expected outcome: True with the oldest change that was not read. At most 64 are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">Receives the state.</param>
    public bool TryReadState(out RemoteState? state)
    {
        return _states.TryRead(out state);
    }

    /// <summary>Closes the connection and stops every attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the game from this side.</para>
    /// <para>When to use: When the player leaves or the screen closes. Calling it again does nothing.</para>
    /// <para>Expected outcome: The connection is closed and the state is ended with <see cref="RemoteEnd.Closed"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        await _lifetime.CancelAsync().ConfigureAwait(false);
        await _supervisor.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        SeatClient[] clients;
        lock (_gate)
        {
            clients = [.. _clients];
        }

        foreach (SeatClient client in clients)
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }

        if (State.Stage != RemoteStage.Ended)
        {
            _states.Set(new RemoteState(RemoteStage.Ended, 0, RemoteEnd.Closed, null, string.Empty));
        }

        _lifetime.Dispose();
    }

    /// <summary>Watches the connection and brings it back when it is lost.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for the connection to close, decides whether the player may come back and runs the attempts.</para>
    /// <para>When to use: Started after a sign-in, and by <see cref="Retry"/>.</para>
    /// <para>Expected outcome: Returns when the connection ended for good or the client was disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reconnectFirst">Whether to start with the attempts, as <see cref="Retry"/> does.</param>
    private async Task SuperviseAsync(bool reconnectFirst)
    {
        CancellationToken token = _lifetime.Token;
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (!reconnectFirst && !await WatchAsync(token).ConfigureAwait(false))
                {
                    return;
                }

                reconnectFirst = false;
                if (!await ReconnectAsync(token).ConfigureAwait(false))
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            GameLog.Debug("The connection was closed from this side");
        }
    }

    /// <summary>Waits for the connection to close and says whether the player may come back.</summary>
    /// <remarks>
    /// <para>Purpose: A goodbye or a missing token ends the game. Anything else, such as a lost heartbeat, is a break that may be mended.</para>
    /// <para>When to use: By <see cref="SuperviseAsync"/>.</para>
    /// <para>Expected outcome: True when the attempts should start.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the connection is disposed.</para>
    /// </remarks>
    /// <param name="token">Ends the wait.</param>
    private async Task<bool> WatchAsync(CancellationToken token)
    {
        SeatClient client = Client!;
        await client.Closed.WaitAsync(token).ConfigureAwait(false);
        await client.DisposeAsync().ConfigureAwait(false);
        GoodbyeReason? goodbye;
        RejoinToken? rejoin;
        lock (_gate)
        {
            goodbye = _goodbye;
            rejoin = _token;
        }

        if (goodbye is { } reason)
        {
            if (RemoteTexts.ForgetsToken(reason))
            {
                ForgetToken();
            }

            _states.End(RemoteEnd.Goodbye, RemoteTexts.For(reason), reason);
            return false;
        }

        if (rejoin is null)
        {
            _states.End(RemoteEnd.LostWithoutSeat, RemoteTexts.LostWithoutSeat);
            return false;
        }

        GameLog.Info("The connection to the host was lost");
        return true;
    }

    /// <summary>Runs one round of attempts to come back.</summary>
    /// <remarks>
    /// <para>Purpose: Connects again, checks that the certificate is the one of the first connection before any proof is sent, and signs in with the token.</para>
    /// <para>When to use: By <see cref="SuperviseAsync"/>.</para>
    /// <para>Expected outcome: True when the connection is back. False when the game ended for a reason: a refusal, another certificate or run, or no attempt left.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the connection is disposed.</para>
    /// </remarks>
    /// <param name="token">Ends the attempts.</param>
    private async Task<bool> ReconnectAsync(CancellationToken token)
    {
        for (int attempt = 1; attempt <= ReconnectSchedule.Attempts; attempt++)
        {
            _states.Set(new RemoteState(RemoteStage.Reconnecting, attempt, RemoteEnd.None, null, string.Empty));
            if (attempt > 1)
            {
                await Task.Delay(ReconnectSchedule.WaitBefore(attempt), _options.Time, token).ConfigureAwait(false);
            }

            SocketTransport<SignInClientMessage, SignInHostMessage> transport;
            try
            {
                transport = await _options.Connect(_address, token).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is SocketException or SecureChannelException or IOException or TimeoutException)
            {
                GameLog.Debug("Attempt {0} to come back found no host ({1})", attempt, exception.GetType().Name);
                continue;
            }

            if (!SameCertificate(transport.Fingerprint))
            {
                // No proof has been sent: the sign-in has not started.
                await transport.DisposeAsync().ConfigureAwait(false);
                _states.End(RemoteEnd.WrongHost, RefusalTexts.WrongHost);
                return false;
            }

            SignInResult result = await SignInClient.RunAsync(transport, AttemptWithToken(), _options.Time, token).ConfigureAwait(false);
            if (result.Outcome == SignInOutcome.SignedIn)
            {
                Adopt(result);
                return true;
            }

            if (result.Outcome is not (SignInOutcome.NotAHost or SignInOutcome.NoAnswer))
            {
                if (result.Refusal?.Reason == RefusalReason.SeatNotKept)
                {
                    ForgetToken();
                }

                _states.EndFor(result);
                return false;
            }
        }

        _states.End(RemoteEnd.GaveUp, RemoteTexts.GaveUp);
        return false;
    }

    /// <summary>Takes a signed-in transport into use.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a new <see cref="SeatClient"/> the transport, queues it for the screen and remembers the host.</para>
    /// <para>When to use: After every successful sign-in.</para>
    /// <para>Expected outcome: The state is signed in, with the host's stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The sign-in that succeeded.</param>
    private void Adopt(SignInResult result)
    {
        var client = new SeatClient(result.Transport!, _options.Time, Observe);
        lock (_gate)
        {
            _runId = result.RunId ?? _runId;
            _playerId = result.Welcome!.PlayerId;
            _goodbye = null;
            _active = client;
            _clients.Enqueue(client);
        }

        Remember();
        _states.Set(new RemoteState(RemoteStage.SignedIn, 0, RemoteEnd.None, null, string.Empty) { HostStage = result.Welcome!.Stage });
    }

    /// <summary>Notes the updates that matter to the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a seat's token and the host's goodbye, whether or not the screen has polled yet.</para>
    /// <para>When to use: Called on a reading thread for each update.</para>
    /// <para>Expected outcome: Quick; nothing is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    private void Observe(ClientUpdate update)
    {
        switch (update)
        {
            case SeatTokenArrived arrived:
                lock (_gate)
                {
                    if (_runId is not null && _playerId is not null)
                    {
                        _token = new RejoinToken(_runId, _playerId, arrived.Token);
                    }
                }

                Remember();
                break;
            case GoodbyeArrived goodbye:
                lock (_gate)
                {
                    _goodbye = goodbye.Reason;
                }

                break;
        }
    }

    /// <summary>Makes the attempt for a sign-in with the token.</summary>
    /// <remarks>
    /// <para>Purpose: A player who comes back brings no password.</para>
    /// <para>When to use: Before each attempt to come back.</para>
    /// <para>Expected outcome: The attempt with the token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SignInAttempt AttemptWithToken()
    {
        lock (_gate)
        {
            return _attempt with { Password = null, Rejoin = _token };
        }
    }

    /// <summary>Tells whether a certificate is the one that was seen first.</summary>
    /// <remarks>
    /// <para>Purpose: A host keeps its certificate for a run, so another one is another host or someone in between.</para>
    /// <para>When to use: After each handshake that comes back.</para>
    /// <para>Expected outcome: True for the same fingerprint, compared in constant time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fingerprint">The fingerprint of this handshake.</param>
    private bool SameCertificate(byte[] fingerprint)
    {
        lock (_gate)
        {
            return _fingerprint is not null && CryptographicOperations.FixedTimeEquals(_fingerprint, fingerprint);
        }
    }

    /// <summary>Writes the host and the token to the list of recent games.</summary>
    /// <remarks>
    /// <para>Purpose: A later run can offer Rejoin.</para>
    /// <para>When to use: After a sign-in and when a seat's token arrives.</para>
    /// <para>Expected outcome: Nothing when no list was given. The password is never part of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Remember()
    {
        RejoinToken? token = Token;
        _options.Recent?.Remember(_address.Host, _address.Port, _attempt.Name, token);
    }

    /// <summary>Drops the token here and in the list of recent games.</summary>
    /// <remarks>
    /// <para>Purpose: The token no longer opens a seat.</para>
    /// <para>When to use: When the host removed the player, left, stopped, or says the seat is not kept.</para>
    /// <para>Expected outcome: No token is left; the host stays on the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ForgetToken()
    {
        lock (_gate)
        {
            _token = null;
        }

        _options.Recent?.ForgetToken(_address.Host, _address.Port);
    }
}
