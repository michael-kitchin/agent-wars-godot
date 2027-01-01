using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests of a player's first connection to a host that is slow to answer.</summary>
/// <remarks>
/// <para>Purpose: Proves that a host that is busy or still starting is tried again until the time for the first connection is over, and that an answer which will not change is not.</para>
/// <para>When to use: Run them after a change to <see cref="FirstConnection"/>.</para>
/// <para>Expected outcome: The player is signed in by a later try, or reads the reason of the last one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FirstConnectionTests
{
    /// <summary>The time that the first connection has.</summary>
    private static readonly TimeSpan Limit = new RemoteConnectionOptions().FirstConnectTimeout;

    /// <summary>A handshake that ran out of time is tried again, and the next try signs in.</summary>
    [Fact]
    public async Task AHandshakeThatRanOutOfTimeIsTriedAgain()
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        int connects = 0;
        await using RemoteConnection connection = Make(host, clock, (address, token) =>
            Interlocked.Increment(ref connects) == 1 ? throw new SecureChannelException(timedOut: true) : SocketConnector.ConnectOnceAsync(address, token));
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();

        RemoteState state = await AdvanceUntilDoneAsync(clock, connection.ConnectAsync(TestContext.Current.CancellationToken));

        Assert.Equal(RemoteStage.SignedIn, state.Stage);
        Assert.NotNull(await accepting);
        Assert.Equal(2, connects);
    }

    /// <summary>A sign-in that the host cut off is tried again with the password, and the next try signs in.</summary>
    [Fact]
    public async Task ASignInThatWasCutIsTriedAgainWithThePassword()
    {
        const string password = "an invented password";
        await using var host = new RemoteHostRig(password);
        var clock = new ManualTimeProvider();
        await using RemoteConnection connection = Make(host, clock, SocketConnector.ConnectOnceAsync, password);
        Task<SocketTransport<SignInHostMessage, SignInClientMessage>> cutting = host.AcceptRawAsync();
        Task<RemoteState> connecting = connection.ConnectAsync(TestContext.Current.CancellationToken);

        await (await cutting).DisposeAsync();
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();
        RemoteState state = await AdvanceUntilDoneAsync(clock, connecting);

        Assert.Equal(RemoteStage.SignedIn, state.Stage);
        Assert.NotNull(await accepting);
    }

    /// <summary>A host that never finishes a handshake ends the tries when the time is over, with the reason of the last one.</summary>
    [Fact]
    public async Task TheTriesEndWhenTheTimeIsOver()
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        int connects = 0;
        await using RemoteConnection connection = Make(host, clock, (_, _) =>
        {
            connects++;
            clock.Advance(SecureChannelSettings.HandshakeTimeout);
            throw new SecureChannelException(timedOut: true);
        });

        RemoteState state = await AdvanceUntilDoneAsync(clock, connection.ConnectAsync(TestContext.Current.CancellationToken));

        Assert.Equal(RemoteEnd.Unreachable, state.End);
        Assert.Equal(RemoteTexts.NotSecure, state.Message);
        Assert.Equal((int)(Limit / SecureChannelSettings.HandshakeTimeout), connects);
    }

    /// <summary>Something that fails the handshake at once is no host, so it is not tried again.</summary>
    [Fact]
    public async Task AFailedHandshakeIsNotTriedAgain()
    {
        await using var host = new RemoteHostRig();
        int connects = 0;
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), (_, _) =>
        {
            connects++;
            throw new SecureChannelException();
        });

        RemoteState state = await connection.ConnectAsync(TestContext.Current.CancellationToken);

        Assert.Equal(RemoteTexts.NotSecure, state.Message);
        Assert.Equal(1, connects);
    }

    /// <summary>A refusal is an answer, so a wrong password is sent once.</summary>
    [Fact]
    public async Task ARefusalIsNotTriedAgain()
    {
        await using var host = new RemoteHostRig("an invented password");
        int connects = 0;
        await using RemoteConnection connection = Make(host, new ManualTimeProvider(), (address, token) =>
        {
            connects++;
            return SocketConnector.ConnectOnceAsync(address, token);
        }, "another password");
        Task<RemoteHostRig.GateAdmissionHandle?> accepting = host.AcceptAsync();

        RemoteState state = await connection.ConnectAsync(TestContext.Current.CancellationToken);

        Assert.Equal(RefusalReason.WrongPassword, state.Refusal);
        Assert.Null(await accepting);
        Assert.Equal(1, connects);
    }

    /// <summary>A player who cancels during the wait before another try is not kept waiting.</summary>
    [Fact]
    public async Task CancellingEndsTheTries()
    {
        await using var host = new RemoteHostRig();
        var clock = new ManualTimeProvider();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        await using RemoteConnection connection = Make(host, clock, (_, _) => throw new SecureChannelException(timedOut: true));
        Task<RemoteState> connecting = connection.ConnectAsync(cancel.Token);
        await Waiting.UntilAsync(() => clock.WaitingTimers >= 1, "the wait before another try");

        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connecting);
    }

    /// <summary>Makes a connection with a scripted network.</summary>
    /// <param name="host">The host.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="connect">Opens each connection.</param>
    /// <param name="password">The password, or null.</param>
    private static RemoteConnection Make(RemoteHostRig host, ManualTimeProvider clock, HostConnector connect, string? password = null) =>
        new(host.Address, new SignInAttempt("Ada", password, [], null), new RemoteConnectionOptions { Time = clock, Connect = connect });

    /// <summary>Moves the clock over each wait between tries until the connection is done.</summary>
    /// <remarks>
    /// <para>Purpose: Only the short wait before another try is moved. The ten seconds of a sign-in wait on the same clock and must not run out.</para>
    /// <para>When to use: For a connection that needs more than one try.</para>
    /// <para>Expected outcome: The state after the last try.</para>
    /// <para>Exceptions: An assertion failure after five minutes.</para>
    /// </remarks>
    /// <param name="clock">The clock.</param>
    /// <param name="connecting">The connection that is being made.</param>
    private static async Task<RemoteState> AdvanceUntilDoneAsync(ManualTimeProvider clock, Task<RemoteState> connecting)
    {
        await Waiting.UntilAsync(
            () =>
            {
                if (clock.TimersDueWithin(ConnectionRetry.RetryDelay) > 0)
                {
                    clock.Advance(ConnectionRetry.RetryDelay);
                }

                return connecting.IsCompleted;
            },
            "the end of the first connection");
        return await connecting;
    }
}
