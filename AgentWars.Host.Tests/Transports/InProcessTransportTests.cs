using System.Collections.Concurrent;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests the in-process transport pair.</summary>
/// <remarks>
/// <para>Purpose: Proves messages travel both ways, a close is seen after the queue drains, and a send after a close fails.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class InProcessTransportTests : IDisposable
{
    /// <summary>The error lines that the logger wrote during a test.</summary>
    private readonly ErrorSink _sink = new();

    /// <summary>Makes the test class and points the logger at its sink.</summary>
    public InProcessTransportTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Puts the logger back to its default.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>The pair carries a message each way.</summary>
    /// <remarks>
    /// <para>Purpose: Proves both directions work.</para>
    /// <para>When to use: Run it after a change to the in-process transport.</para>
    /// <para>Expected outcome: Each end receives what the other sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CarriesMessagesBothWays()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await using (connection.HostEnd)
        await using (connection.ClientEnd)
        {
            await connection.ClientEnd.SendAsync(new ClaimSeatRequest(new SeatId(1)), CancellationToken.None);
            await connection.HostEnd.SendAsync(new RequestRejected(RejectionReason.SeatTaken, "taken"), CancellationToken.None);

            Assert.Equal(new ClaimSeatRequest(new SeatId(1)), await connection.HostEnd.ReceiveAsync(CancellationToken.None));
            Assert.Equal(new RequestRejected(RejectionReason.SeatTaken, "taken"), await connection.ClientEnd.ReceiveAsync(CancellationToken.None));
        }
    }

    /// <summary>A close delivers what was sent first and then reports the end.</summary>
    /// <remarks>
    /// <para>Purpose: Proves no message is lost to a close.</para>
    /// <para>When to use: Run it after a change to the in-process transport.</para>
    /// <para>Expected outcome: The queued message, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DeliversQueuedMessagesBeforeTheEnd()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await connection.HostEnd.SendAsync(new RequestRejected(RejectionReason.NoSeat, "first"), CancellationToken.None);

        await connection.HostEnd.DisposeAsync();

        Assert.Equal(new RequestRejected(RejectionReason.NoSeat, "first"), await connection.ClientEnd.ReceiveAsync(CancellationToken.None));
        Assert.Null(await connection.ClientEnd.ReceiveAsync(CancellationToken.None));
    }

    /// <summary>Sending after the other end closed fails.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a client learns that the host is gone.</para>
    /// <para>When to use: Run it after a change to the in-process transport.</para>
    /// <para>Expected outcome: An IOException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SendAfterCloseThrows()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await connection.HostEnd.DisposeAsync();

        await Assert.ThrowsAsync<IOException>(() => connection.ClientEnd.SendAsync(new UnreadyRequest(1), CancellationToken.None));
    }

    /// <summary>A send to an end whose peer finished first writes no error line.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted match says goodbye to every client, and a scripted or finished client may already be gone. That is the caller's to log, not an error with a stack trace on the console.</para>
    /// <para>When to use: Run it after a change to the in-process transport or to how a session closes.</para>
    /// <para>Expected outcome: The send still throws an IOException and the logger saw no error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SendToAGonePeerIsNotLoggedAsAnError()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await connection.HostEnd.DisposeAsync();

        await Assert.ThrowsAsync<IOException>(() => connection.ClientEnd.SendAsync(new UnreadyRequest(1), CancellationToken.None));

        Assert.Empty(_sink.Errors);
    }

    /// <summary>Keeps the error lines.</summary>
    private sealed class ErrorSink : ILogSink
    {
        /// <summary>The error lines.</summary>
        private readonly ConcurrentQueue<string> _errors = new();

        /// <summary>The error lines in order.</summary>
        public IReadOnlyList<string> Errors => [.. _errors];

        /// <summary>Keeps a line when it is an error.</summary>
        /// <param name="level">The line's level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line)
        {
            if (level == LogLevel.Error)
            {
                _errors.Enqueue(line);
            }
        }
    }
}
