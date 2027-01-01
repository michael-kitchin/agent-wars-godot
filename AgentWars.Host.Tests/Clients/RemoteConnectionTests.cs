using System.Net.Sockets;
using AgentWars.Core.Network;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Keys;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Keys;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Checks the client's connection to a host on another computer.</summary>
/// <remarks>
/// <para>Purpose: The connection must sign in, come back with its token after a loss and never retry after a goodbye, a refusal, another certificate or another run. Every host here is a scripted one behind a real TLS socket and the real sign-in, and every clock is moved by hand.</para>
/// <para>When to use: Runs with the host tests. Every wait is for a condition.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RemoteConnectionTests : IDisposable
{
    /// <summary>A password that the host and the player share. Made up for tests.</summary>
    private const string Password = "a long made-up password for tests";

    /// <summary>A folder of its own for the list of recent games.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>Removes the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The folder is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => _folder.Dispose();

    /// <summary>A signed-in connection carries the requests of the player and the updates of the host.</summary>
    [Fact]
    public async Task ASignedInConnectionCarriesRequestsAndUpdates()
    {
        await using var host = new RemoteHostRig();
        await using RemoteConnection connection = Make(host, new ManualTimeProvider());

        (RemoteHostRig.GateAdmissionHandle admitted, RemoteState state) = await ConnectAsync(host, connection);

        Assert.Equal(RemoteStage.SignedIn, state.Stage);
        await admitted.SendAsync(new MatchStarting("western_europe", 2));
        Assert.Equal(new MatchStarted("western_europe", 2), await NextAsync(connection));
        await connection.Client!.Lobby.ChatAsync("hello");
        Assert.Equal(new LobbyChatRequest("hello"), await admitted.ReceiveAsync());
    }

    /// <summary>A lost connection is restored with the token, with no password, and nothing that was on its way is sent again.</summary>
    [Fact]
    public async Task ALostConnectionIsRestoredWithTheTokenAndNoPassword()
    {
        await using var host = new RemoteHostRig(Password);
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), Password);
        (RemoteHostRig.GateAdmissionHandle first, _) = await ConnectAsync(host, connection);
        await first.GiveSeatAsync(1);
        await first.SendAsync(new MatchStarting("before", 1));
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        SeatClient firstClient = connection.Client!;
        await firstClient.Lobby.ChatAsync("sent into a connection that is about to break");
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();

        await first.Transport.DisposeAsync();
        RemoteHostRig.GateAdmissionHandle second = (await accepting)!;
        await Waiting.UntilAsync(() => !ReferenceEquals(connection.Client, firstClient), "the new client");

        Assert.Equal(first.PlayerId, second.PlayerId);
        Assert.Equal(RemoteStage.SignedIn, connection.State.Stage);
        await second.SendAsync(new MatchStarting("after", 1));
        Assert.IsType<SeatTokenArrived>(await NextAsync(connection));
        Assert.Equal(new MatchStarted("before", 1), await NextAsync(connection));
        Assert.Equal(new MatchStarted("after", 1), await NextAsync(connection));
        await connection.Client!.Lobby.LeaveSeatAsync();
        Assert.Equal(new LobbyLeaveSeatRequest(), await second.ReceiveAsync());
        Assert.Equal([RemoteStage.Connecting, RemoteStage.SignedIn, RemoteStage.Reconnecting, RemoteStage.SignedIn], Changes(connection).Select(state => state.Stage));
    }

    /// <summary>Ten attempts that find no host end with the player's choice to try again, which then works.</summary>
    [Fact]
    public async Task TenFailedAttemptsEndAndThePlayerMayTryAgainByHand()
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        var stamps = new List<long>();
        bool hostIsUp = true;
        await using var connection = new RemoteConnection(host.Address, new SignInAttempt("Ada", null, [], null), new RemoteConnectionOptions
        {
            Time = clock,
            Connect = (address, token) =>
            {
                lock (stamps)
                {
                    stamps.Add(clock.GetTimestamp());
                }

                return hostIsUp ? SocketConnector.ConnectOnceAsync(address, token) : throw new SocketException((int)SocketError.ConnectionRefused);
            },
        });
        (RemoteHostRig.GateAdmissionHandle admitted, _) = await ConnectAsync(host, connection);
        await admitted.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        hostIsUp = false;

        await admitted.Transport.DisposeAsync();
        await Waiting.UntilAsync(() =>
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            return connection.State.Stage == RemoteStage.Ended;
        }, "the end of the attempts");

        Assert.Equal(RemoteEnd.GaveUp, connection.State.End);
        Assert.True(connection.State.CanRetry);
        long[] at = [.. stamps];
        Assert.Equal(1 + ReconnectSchedule.Attempts, at.Length);
        for (int attempt = 2; attempt <= ReconnectSchedule.Attempts; attempt++)
        {
            TimeSpan gap = TimeSpan.FromTicks(at[attempt] - at[attempt - 1]);
            Assert.True(gap >= ReconnectSchedule.WaitBefore(attempt), $"Attempt {attempt} came after {gap}.");
        }

        hostIsUp = true;
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();
        connection.Retry();
        Assert.NotNull(await accepting);
        await Waiting.UntilAsync(() => connection.State.Stage == RemoteStage.SignedIn, "the restored connection");
    }

    /// <summary>The waits between attempts are 1, 2, 4, 8 and then 15 seconds, and the first attempt follows at once.</summary>
    [Fact]
    public void TheWaitsBetweenAttemptsGrowAndThenStayFlat()
    {
        Assert.Equal(
            [0, 1, 2, 4, 8, 15, 15, 15, 15, 15],
            Enumerable.Range(1, ReconnectSchedule.Attempts).Select(attempt => (int)ReconnectSchedule.WaitBefore(attempt).TotalSeconds));
    }

    /// <summary>A goodbye stops the retries, and the list keeps the token only when the seat could still be had.</summary>
    /// <param name="reason">The host's reason.</param>
    /// <param name="tokenKept">Whether the list keeps the token.</param>
    [Theory]
    [InlineData(GoodbyeReason.Removed, false)]
    [InlineData(GoodbyeReason.HostLeft, false)]
    [InlineData(GoodbyeReason.HostStopped, false)]
    [InlineData(GoodbyeReason.MatchOver, true)]
    [InlineData(GoodbyeReason.Replaced, true)]
    public async Task AGoodbyeStopsTheRetries(GoodbyeReason reason, bool tokenKept)
    {
        await using var host = new RemoteHostRig();
        var recent = new RecentGames(_folder.Path, new XorKeyCipher());
        int connects = 0;
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), recent: recent, connects: () => connects++);
        (RemoteHostRig.GateAdmissionHandle admitted, _) = await ConnectAsync(host, connection);
        await admitted.GiveSeatAsync(1);

        await admitted.SendAsync(new Goodbye(reason));
        await admitted.Transport.DisposeAsync();
        await Waiting.UntilAsync(() => connection.State.Stage == RemoteStage.Ended, "the end");

        Assert.Equal(RemoteEnd.Goodbye, connection.State.End);
        Assert.Equal(reason, connection.State.Goodbye);
        Assert.Equal(1, connects);
        Assert.Equal(tokenKept, recent.Entries.Single().HasToken);
        Assert.False(connection.State.CanRetry);
        ClientUpdate? last = null;
        await Waiting.UntilAsync(() => connection.TryRead(out last) && last is GoodbyeArrived, "the goodbye");
        Assert.Equal(new GoodbyeArrived(reason), last);
    }

    /// <summary>A host that goes silent counts as lost and is retried, with no goodbye to stop it.</summary>
    [Fact]
    public async Task ALostHeartbeatIsRetried()
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        await using RemoteConnection connection = Make(host, clock);
        (RemoteHostRig.GateAdmissionHandle first, _) = await ConnectAsync(host, connection);
        await first.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        SeatClient firstClient = connection.Client!;
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();

        // One second at a time, so that the heartbeat's timer is armed again before the next step.
        await Waiting.UntilAsync(
            () =>
            {
                clock.Advance(TimeSpan.FromSeconds(1));
                return accepting.IsCompleted;
            },
            "the host to be reached again");
        Assert.NotNull(await accepting);
        await Waiting.UntilAsync(() => !ReferenceEquals(connection.Client, firstClient) && connection.State.Stage == RemoteStage.SignedIn, "the restored connection");
    }

    /// <summary>A host with another certificate at the same address gets no proof and ends the attempts.</summary>
    [Fact]
    public async Task AnotherCertificateEndsTheAttemptsAndGetsNoProof()
    {
        await using var host = new RemoteHostRig();
        await using var impostor = new RemoteHostRig();
        int connects = 0;
        await using var connection = new RemoteConnection(host.Address, new SignInAttempt("Ada", null, [], null), new RemoteConnectionOptions
        {
            Time = new ManualTimeProvider(),
            Connect = (address, token) => SocketConnector.ConnectOnceAsync(Interlocked.Increment(ref connects) == 1 ? address : impostor.Address, token),
        });
        (RemoteHostRig.GateAdmissionHandle first, _) = await ConnectAsync(host, connection);
        await first.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        Task<SocketTransport<SignInHostMessage, SignInClientMessage>> accepting = impostor.AcceptRawAsync();

        await first.Transport.DisposeAsync();
        await Waiting.UntilAsync(() => connection.State.Stage == RemoteStage.Ended, "the end");

        Assert.Equal(RemoteEnd.WrongHost, connection.State.End);
        Assert.Equal(RefusalTexts.WrongHost, connection.State.Message);
        Assert.Equal(2, connects);
        Assert.Null(await ReceiveOrNullAsync(await accepting));
    }

    /// <summary>A host of another run at the same address, with the same certificate, gets no proof either, and the token is kept.</summary>
    [Fact]
    public async Task AnotherRunAtTheSameAddressGetsNoProofAndTheTokenIsKept()
    {
        await using var host = new RemoteHostRig();
        await using var other = new RemoteHostRig(certificate: host.Certificate);
        var recent = new RecentGames(_folder.Path, new XorKeyCipher());
        int connects = 0;
        await using var connection = new RemoteConnection(host.Address, new SignInAttempt("Ada", null, [], null), new RemoteConnectionOptions
        {
            Time = new ManualTimeProvider(),
            Recent = recent,
            Connect = (address, token) => SocketConnector.ConnectOnceAsync(Interlocked.Increment(ref connects) == 1 ? address : other.Address, token),
        });
        (RemoteHostRig.GateAdmissionHandle first, _) = await ConnectAsync(host, connection);
        await first.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = other.AcceptAsync();

        await first.Transport.DisposeAsync();
        await Waiting.UntilAsync(() => connection.State.Stage == RemoteStage.Ended, "the end");

        Assert.Equal(RemoteEnd.OtherRun, connection.State.End);
        Assert.Null(await accepting);
        Assert.True(recent.Entries.Single().HasToken);
    }

    /// <summary>A player who holds no seat has no token, so a lost connection ends at once and is not retried.</summary>
    [Fact]
    public async Task APlayerWithoutASeatDoesNotComeBack()
    {
        await using var host = new RemoteHostRig();
        int connects = 0;
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), connects: () => connects++);
        (RemoteHostRig.GateAdmissionHandle admitted, _) = await ConnectAsync(host, connection);

        await admitted.Transport.DisposeAsync();
        await Waiting.UntilAsync(() => connection.State.Stage == RemoteStage.Ended, "the end");

        Assert.Equal(RemoteEnd.LostWithoutSeat, connection.State.End);
        Assert.Equal(1, connects);
    }

    /// <summary>A host that no longer keeps the seat refuses the rejoin, which ends the attempts and drops the token.</summary>
    [Fact]
    public async Task ARefusedRejoinEndsTheAttemptsAndDropsTheToken()
    {
        await using var host = new RemoteHostRig();
        var recent = new RecentGames(_folder.Path, new XorKeyCipher());
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), recent: recent);
        (RemoteHostRig.GateAdmissionHandle first, _) = await ConnectAsync(host, connection);
        await first.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        host.Register.EndToken(first.PlayerId);
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();

        await first.Transport.DisposeAsync();
        await Waiting.UntilAsync(() => connection.State.Stage == RemoteStage.Ended, "the end");

        Assert.Equal(RemoteEnd.Refused, connection.State.End);
        Assert.Equal(RefusalReason.SeatNotKept, connection.State.Refusal);
        Assert.Null(await accepting);
        Assert.False(recent.Entries.Single().HasToken);
        Assert.Null(connection.Token);
    }

    /// <summary>A first connection that is cut before the greeting, or after it, when no time is left for another try, ends as a host that did not answer.</summary>
    /// <param name="sendGreeting">Whether the host sends its greeting before it cuts.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AFirstConnectionCutDuringTheSignInEndsAsNoAnswer(bool sendGreeting)
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        // The time for the first connection is used up before the sign-in starts, so the cut is the last word.
        await using RemoteConnection connection = Make(host, clock, connects: () => clock.Advance(new RemoteConnectionOptions().FirstConnectTimeout));
        Task<SocketTransport<SignInHostMessage, SignInClientMessage>> accepting = host.AcceptRawAsync();
        Task<RemoteState> connecting = connection.ConnectAsync(TestContext.Current.CancellationToken);
        SocketTransport<SignInHostMessage, SignInClientMessage> raw = await accepting;
        if (sendGreeting)
        {
            await raw.SendAsync(new Greeting(SignInProtocol.Number, SignInProtocol.GameVersion, false, new byte[32], new byte[16], new byte[16]), TestContext.Current.CancellationToken);
        }

        await raw.DisposeAsync();
        RemoteState state = await connecting;

        Assert.Equal(RemoteStage.Ended, state.Stage);
        Assert.Equal(RemoteEnd.NoAnswer, state.End);
        Assert.Equal(RefusalTexts.NoAnswer, state.Message);
    }

    /// <summary>A host that answers with a line that is not a greeting ends as something that is not a host.</summary>
    [Fact]
    public async Task AnAnswerThatIsNoGreetingEndsAsNotAHost()
    {
        await using var host = new RemoteHostRig();
        await using RemoteConnection connection = Make(host, new ManualTimeProvider());
        Task<SocketTransport<SignInHostMessage, SignInClientMessage>> accepting = host.AcceptRawAsync();
        Task<RemoteState> connecting = connection.ConnectAsync(TestContext.Current.CancellationToken);
        SocketTransport<SignInHostMessage, SignInClientMessage> raw = await accepting;
        await raw.SendAsync(new Refused(RefusalReason.Full, 0, string.Empty, null), TestContext.Current.CancellationToken);
        await using (raw)
        {
            RemoteState state = await connecting;
            Assert.Equal(RemoteEnd.NotAHost, state.End);
        }
    }

    /// <summary>A first connection that breaks during the handshake ends as unreachable.</summary>
    [Fact]
    public async Task AFirstConnectionCutDuringTheHandshakeEndsAsUnreachable()
    {
        using var listener = new SocketListener(0);
        Task dropping = Task.Run(async () => (await listener.AcceptAsync(TestContext.Current.CancellationToken)).Dispose(), TestContext.Current.CancellationToken);
        await using var connection = new RemoteConnection(new HostAddress("127.0.0.1", listener.Port), new SignInAttempt("Ada", null, [], null), new RemoteConnectionOptions { Time = new ManualTimeProvider() });

        RemoteState state = await connection.ConnectAsync(TestContext.Current.CancellationToken);
        await dropping;

        Assert.Equal(RemoteEnd.Unreachable, state.End);
    }

    /// <summary>An attempt to come back that is cut during the sign-in is retried after the wait, and the next one succeeds.</summary>
    [Fact]
    public async Task AnAttemptCutDuringTheSignInIsRetried()
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        await using RemoteConnection connection = Make(host, clock);
        (RemoteHostRig.GateAdmissionHandle first, _) = await ConnectAsync(host, connection);
        await first.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => connection.Token is not null, "the token");
        SeatClient firstClient = connection.Client!;
        Task<SocketTransport<SignInHostMessage, SignInClientMessage>> cutting = host.AcceptRawAsync();

        await first.Transport.DisposeAsync();
        await (await cutting).DisposeAsync();
        await Waiting.UntilAsync(() => connection.State is { Stage: RemoteStage.Reconnecting, Attempt: 2 } && clock.WaitingTimers >= 1, "the second attempt");
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();
        clock.Advance(ReconnectSchedule.WaitBefore(2));

        Assert.NotNull(await accepting);
        await Waiting.UntilAsync(() => !ReferenceEquals(connection.Client, firstClient) && connection.State.Stage == RemoteStage.SignedIn, "the restored connection");
    }

    /// <summary>The seat's token reaches the list of recent games, and the password never does.</summary>
    [Fact]
    public async Task TheListOfRecentGamesKeepsTheTokenAndNeverThePassword()
    {
        await using var host = new RemoteHostRig(Password);
        var recent = new RecentGames(_folder.Path, new XorKeyCipher());
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), Password, recent);
        (RemoteHostRig.GateAdmissionHandle admitted, _) = await ConnectAsync(host, connection);

        await admitted.GiveSeatAsync(1);
        await Waiting.UntilAsync(() => recent.Entries.Single().HasToken, "the token in the list");

        RecentGame entry = recent.Entries.Single();
        Assert.Equal(host.Port, entry.Port);
        Assert.Equal(host.RunId, entry.RunId);
        Assert.DoesNotContain(Password, entry.ToString(), StringComparison.Ordinal);
        byte[] file = File.ReadAllBytes(Path.Combine(_folder.Path, RecentGames.FileName));
        Assert.False(file.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(Password)) >= 0);
    }

    /// <summary>A host that sends a line over the limit loses its client, which is not held up or hurt by it.</summary>
    [Fact]
    public async Task AHostThatSendsAnOverlongLineLosesTheClient()
    {
        // The hostile host writes its bytes without the program's own sender, which refuses such a line.
        await using TlsPair pair = await TlsPair.CreateAsync(TestContext.Current.CancellationToken);
        await using var client = new SeatClient(pair.Client, new ManualTimeProvider());

        await pair.HostRaw.Stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(new string('x', SocketLimits.MaxLineBytes + 10)), TestContext.Current.CancellationToken);

        await client.Closed;
        Assert.False(client.TryRead(out ClientUpdate? update) && update is not ConnectionClosed);
    }

    /// <summary>Closing twice is harmless and leaves the state closed.</summary>
    [Fact]
    public async Task ClosingTwiceIsHarmless()
    {
        await using var host = new RemoteHostRig();
        RemoteConnection connection = Make(host, new ManualTimeProvider());
        await ConnectAsync(host, connection);

        await connection.DisposeAsync();
        await connection.DisposeAsync();

        Assert.Equal(RemoteEnd.Closed, connection.State.End);
    }

    /// <summary>Makes a connection to a scripted host.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test short.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A connection on the given clock that counts the connections it opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">The host.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="password">The password, or null.</param>
    /// <param name="recent">The list of recent games, or null.</param>
    /// <param name="connects">Called for each connection that is opened, or null.</param>
    private static RemoteConnection Make(RemoteHostRig host, ManualTimeProvider clock, string? password = null, RecentGames? recent = null, Action? connects = null) =>
        new(host.Address, new SignInAttempt("Ada", password, [], null), new RemoteConnectionOptions
        {
            Time = clock,
            Recent = recent,
            Connect = (address, token) =>
            {
                connects?.Invoke();
                return SocketConnector.ConnectOnceAsync(address, token);
            },
        });

    /// <summary>Connects and waits for the host to admit the player.</summary>
    /// <remarks>
    /// <para>Purpose: The accept must be waiting before the client connects.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The host's end of the connection and the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">The host.</param>
    /// <param name="connection">The connection.</param>
    private static async Task<(RemoteHostRig.GateAdmissionHandle Admitted, RemoteState State)> ConnectAsync(RemoteHostRig host, RemoteConnection connection)
    {
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();
        RemoteState state = await connection.ConnectAsync(TestContext.Current.CancellationToken);
        return ((await accepting)!, state);
    }

    /// <summary>Waits for the next update of a connection.</summary>
    /// <remarks>
    /// <para>Purpose: Updates arrive from a task of the client, and a test waits for one.</para>
    /// <para>When to use: After something that must produce an update.</para>
    /// <para>Expected outcome: The oldest update.</para>
    /// <para>Exceptions: An assertion failure after five minutes.</para>
    /// </remarks>
    /// <param name="connection">The connection.</param>
    private static async Task<ClientUpdate> NextAsync(RemoteConnection connection)
    {
        ClientUpdate? update = null;
        await Waiting.UntilAsync(() => connection.TryRead(out update), "an update");
        return update!;
    }

    /// <summary>Reads every change of state that is waiting.</summary>
    /// <remarks>
    /// <para>Purpose: A test checks the steps that a screen would have seen.</para>
    /// <para>When to use: After the connection has settled.</para>
    /// <para>Expected outcome: The changes, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="connection">The connection.</param>
    private static List<RemoteState> Changes(RemoteConnection connection)
    {
        var changes = new List<RemoteState>();
        while (connection.TryReadState(out RemoteState? state))
        {
            changes.Add(state!);
        }

        return changes;
    }

    /// <summary>Reads from a host's transport and gives null when it was closed without a message.</summary>
    /// <remarks>
    /// <para>Purpose: A client that sends no proof closes its end, which may read as the end of the stream or as a broken connection.</para>
    /// <para>When to use: To prove that nothing was sent.</para>
    /// <para>Expected outcome: Null when no message arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the raw connection.</param>
    private static async Task<SignInClientMessage?> ReceiveOrNullAsync(SocketTransport<SignInHostMessage, SignInClientMessage> transport)
    {
        try
        {
            return await transport.ReceiveAsync(TestContext.Current.CancellationToken);
        }
        catch (Exception exception) when (exception is IOException or FormatException or ObjectDisposedException)
        {
            return null;
        }
    }
}
