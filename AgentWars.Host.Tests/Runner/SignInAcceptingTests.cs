using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using AgentWars.Core.Logging;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks that the accept loop lets nothing that has not signed in reach a session.</summary>
/// <remarks>
/// <para>Purpose: Proves that a game request before the sign-in does nothing, that a connection that stalls in its sign-in does not hold up another, that the ten seconds of an unsigned connection end it, that a reset or plain text does not end the loop, and that no failure writes an address or the stranger's text to the log.</para>
/// <para>When to use: Runs with the host tests, with the clock of the gate moved by hand.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
[Collection("SharedLogger")]
public sealed class SignInAcceptingTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>The lines that were logged.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the log.</para>
    /// <para>When to use: By the tests that read the log.</para>
    /// <para>Expected outcome: Every line since the sink was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>Stops capturing the log.</summary>
    /// <remarks>
    /// <para>Purpose: The log is shared between tests.</para>
    /// <para>When to use: By the test framework.</para>
    /// <para>Expected outcome: The sink is removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A game request sent first is refused, and the seat it names is still free for a player who signs in.</summary>
    [Fact]
    public async Task AGameRequestBeforeTheSignInDoesNothing()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        using var plain = new TcpClient();
        await plain.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        await using SecureConnection raw = await SecureChannel.ConnectAsync(plain, new ManualTimeProvider(), harness.Token);
        await raw.Stream.WriteAsync(Encoding.UTF8.GetBytes("{\"kind\":\"claimSeat\",\"seat\":\"seat1\"}\n"), harness.Token);

        byte[] answer = new byte[4096];
        int read = await raw.Stream.ReadAsync(answer, harness.Token);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        Assert.DoesNotContain("seatView", Encoding.UTF8.GetString(answer, 0, read), StringComparison.Ordinal);
        MatchEnded[] ended = await Task.WhenAll(first.PlayToEndAsync(), second.PlayToEndAsync());
        Assert.Equal([3, 3], ended.Select(result => result.FinalView.TurnNumber));
    }

    /// <summary>A connection that finishes the handshake and then says nothing does not hold up another player.</summary>
    [Fact]
    public async Task ASilentSignInDoesNotHoldUpAnotherPlayer()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        using var silent = new TcpClient();
        await silent.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        await using SecureConnection raw = await SecureChannel.ConnectAsync(silent, new ManualTimeProvider(), harness.Token);

        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        MatchEnded[] ended = await Task.WhenAll(first.PlayToEndAsync(), second.PlayToEndAsync());
        Assert.Equal([3, 3], ended.Select(result => result.FinalView.TurnNumber));
    }

    /// <summary>The ten seconds of an unsigned connection end it, on the clock of the gate.</summary>
    [Fact]
    public async Task TheTenSecondsOfAnUnsignedConnectionEndIt()
    {
        GameLog.Configure(LogLevel.Trace, new Capture(_lines));
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", topology: topology);
        using var silent = new TcpClient();
        await silent.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        await using SecureConnection raw = await SecureChannel.ConnectAsync(silent, new ManualTimeProvider(), harness.Token);
        await harness.WaitUntilAsync(() => topology.Clock.WaitingTimers > 0);

        topology.Clock.Advance(SecureChannelSettings.HandshakeTimeout);

        // The host closes the connection, so the client reads to the end of the stream, perhaps after the greeting.
        byte[] buffer = new byte[4096];
        int read;
        do
        {
            read = await raw.Stream.ReadAsync(buffer, harness.Token);
        }
        while (read > 0);
        Assert.Equal(0, read);

        // A sign-in that ran out of time is not a stranger's try, so the log names it as slow.
        await harness.WaitUntilAsync(() => _lines.Any(line => line.Contains("no sign-in in time", StringComparison.Ordinal)));
        Assert.DoesNotContain(_lines, line => line.Contains("not a sign-in", StringComparison.Ordinal));
    }

    /// <summary>A connection that is reset before its handshake does not end the loop.</summary>
    [Fact]
    public async Task AResetConnectionDoesNotEndTheLoop()
    {
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        using (var resetting = new TcpClient { LingerState = new LingerOption(true, 0) })
        {
            await resetting.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
        }

        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        MatchEnded[] ended = await Task.WhenAll(first.PlayToEndAsync(), second.PlayToEndAsync());
        Assert.Equal([3, 3], ended.Select(result => result.FinalView.TurnNumber));
    }

    /// <summary>No failure writes an address or the stranger's text to the log.</summary>
    [Fact]
    public async Task NoFailureWritesAnAddressOrTheStrangersTextToTheLog()
    {
        GameLog.Configure(LogLevel.Trace, new Capture(_lines));
        var topology = new GateTopology("an invented password");
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        using (var plain = new TcpClient())
        {
            await plain.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
            await plain.GetStream().WriteAsync(Encoding.UTF8.GetBytes("GET /secret-path HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n"), harness.Token);
        }

        topology.Attempt = topology.Attempt with { Password = "a wrong password" };
        await Assert.ThrowsAsync<AgentWars.Host.Clients.SignInRefusedException>(() => harness.ConnectAsync());
        topology.Attempt = topology.Attempt with { Password = "an invented password" };
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await first.DisposeAsync();

        string everything = string.Join('\n', _lines);
        Assert.DoesNotContain("127.0.0.1", everything, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-path", everything, StringComparison.Ordinal);
        Assert.DoesNotContain("a wrong password", everything, StringComparison.Ordinal);
        Assert.DoesNotContain("an invented password", everything, StringComparison.Ordinal);
    }

    /// <summary>Connections that never sign in use up the places of their address and no more, and the others are still served.</summary>
    [Fact]
    public async Task TooManyUnsignedConnectionsFromOneAddressAreClosedUnread()
    {
        GameLog.Configure(LogLevel.Trace, new Capture(_lines));
        var topology = new GateTopology();
        await using var harness = new SessionTestHarness(maps.Map, "HH", turnLimit: 2, topology: topology);
        var holding = new List<TcpClient>();
        try
        {
            for (int index = 0; index < SecureChannelSettings.MaxHandshakesPerAddress; index++)
            {
                var silent = new TcpClient();
                holding.Add(silent);
                await silent.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
            }

            using var extra = new TcpClient();
            await extra.ConnectAsync(IPAddress.Loopback, topology.Port, harness.Token);
            byte[] one = new byte[1];

            // The extra connection is closed without being read, so a read ends at once with no byte.
            Assert.Equal(0, await extra.GetStream().ReadAsync(one, harness.Token));
            await harness.WaitUntilAsync(() => _lines.Any(line => line.Contains("too many connections", StringComparison.Ordinal)));
        }
        finally
        {
            holding.ForEach(client => client.Dispose());
        }
    }

    /// <summary>The handshake negotiates TLS 1.2 or 1.3 and nothing older.</summary>
    [Fact]
    public async Task TheHandshakeNegotiatesTls12Or13()
    {
        await using TlsPair pair = await TlsPair.CreateAsync(TestContext.Current.CancellationToken);

        Assert.Contains(pair.Raw.Stream.SslProtocol, new[] { System.Security.Authentication.SslProtocols.Tls12, System.Security.Authentication.SslProtocols.Tls13 });
    }

    /// <summary>A sink that keeps lines.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the log.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: Keeps every line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">Where the lines go.</param>
    private sealed class Capture(ConcurrentQueue<string> lines) : ILogSink
    {
        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => lines.Enqueue(line);
    }
}
