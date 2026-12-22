using System.Collections.Concurrent;
using AgentWars.Core.Logging;
using AgentWars.Host.Connections;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks that the accept loop outlives what goes wrong with one connection or with the listener.</summary>
/// <remarks>
/// <para>Purpose: A broken listener ends the accepting only, the match goes on, and the log names no one.</para>
/// <para>When to use: Runs with the host tests, and logs through the shared logger.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
[Collection("SharedLogger")]
public sealed class SocketAcceptingTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>The lines that were logged.</summary>
    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>Stops capturing the log.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A listener that breaks ends the loop and does not cancel the match.</summary>
    [Fact]
    public async Task ABrokenListenerEndsTheLoopAndNotTheMatch()
    {
        GameLog.Configure(LogLevel.Trace, new Capture(_lines));
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        using var listener = new SocketListener(0);
        using HostCertificate certificate = HostCertificate.Create(TimeProvider.System);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var gate = new ConnectionGate(new SignInSecrets(null), new PlayerRegister(), null, new RefusalLog(TimeProvider.System), TimeProvider.System);
        Task accepting = SocketAccepting.AcceptAllAsync(listener, certificate, gate, harness.Session, stop);

        listener.Dispose();

        await accepting.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
        Assert.False(stop.IsCancellationRequested);
        Assert.Contains(_lines, line => line.Contains("The listener failed", StringComparison.Ordinal));
        Assert.DoesNotContain(_lines, line => line.Contains("127.0.0.1", StringComparison.Ordinal));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(update => update.View.TurnNumber == 1);
    }

    /// <summary>A sink that keeps lines.</summary>
    /// <param name="lines">Where the lines go.</param>
    private sealed class Capture(ConcurrentQueue<string> lines) : ILogSink
    {
        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => lines.Enqueue(line);
    }
}
