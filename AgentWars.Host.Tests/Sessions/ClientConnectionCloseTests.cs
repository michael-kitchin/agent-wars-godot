using System.Collections.Concurrent;
using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks what a connection logs when it is closed on purpose.</summary>
/// <remarks>
/// <para>Purpose: Disposal cancels the reader and the writer, and that cancellation is a normal close, so it must not be logged as an error.</para>
/// <para>When to use: Runs with the host tests. The logger is process-wide, so the class runs in the logger collection.</para>
/// <para>Expected outcome: A disposed connection posts its drop and logs no error. A transport that really fails still logs one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ClientConnectionCloseTests : IDisposable
{
    /// <summary>The captured log.</summary>
    /// <remarks>
    /// <para>Purpose: The tests read it for error lines.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: Holds the lines at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ErrorSink _sink = new();

    /// <summary>Starts the capture.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the logger to the finest level.</para>
    /// <para>When to use: xUnit makes one for each test.</para>
    /// <para>Expected outcome: The logger writes to the sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClientConnectionCloseTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Puts the logger back.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the sink from leaking into other tests.</para>
    /// <para>When to use: xUnit calls it after each test.</para>
    /// <para>Expected outcome: The log is back at its default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Disposing a connection that waits on its client is not an error.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the normal close, which cancels the read and the write that wait.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The drop is posted and no line says the reader or the writer stopped on a failure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DisposingAnIdleConnectionLogsNoError()
    {
        var dropped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var connection = new ClientConnection(new WaitingTransport(), SessionEvents(dropped));
        connection.Start();
        await connection.DisposeAsync();

        await dropped.Task.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        Assert.Empty(_sink.Errors);
    }

    /// <summary>A transport that fails on its own is still logged.</summary>
    /// <remarks>
    /// <para>Purpose: The cancellation exception is only skipped when the connection itself was cut off.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The reader's failure is logged as an error and the drop is posted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailingTransportStillLogsAnError()
    {
        var dropped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var connection = new ClientConnection(new WaitingTransport { ReceiveFails = true }, SessionEvents(dropped));
        connection.Start();

        await dropped.Task.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        Assert.Contains(_sink.Errors, line => line.Contains("Stopped reading from a client", StringComparison.Ordinal));
    }

    /// <summary>A peer that went away while the host reads is not an error.</summary>
    /// <remarks>
    /// <para>Purpose: A player who closes the window cuts the connection, and the host's log must stay clean.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An input or output failure on read posts the drop and logs no error line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APeerThatWentAwayWhileReadingLogsNoError()
    {
        var dropped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var connection = new ClientConnection(new WaitingTransport { ReceiveError = new IOException("The peer is gone.") }, SessionEvents(dropped));
        connection.Start();

        await dropped.Task.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        Assert.Empty(_sink.Errors);
    }

    /// <summary>A peer that went away while the host writes is not an error.</summary>
    /// <remarks>
    /// <para>Purpose: The host starts a match for a guest that closed its window a moment before, and the write fails.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An input or output failure on write ends the connection with no error line, and an unexpected failure on write is still an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AFailedWriteIsAnErrorOnlyWhenThePeerDidNotGoAway(bool peerGone)
    {
        var dropped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception failure = peerGone ? new IOException("The peer is gone.") : new InvalidOperationException("The host broke.");
        await using var connection = new ClientConnection(new WaitingTransport { SendError = failure }, SessionEvents(dropped));
        connection.Start();
        connection.Send(new RequestRejected(RejectionReason.NoSeat, "Claim a seat first."));

        await dropped.Task.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        Assert.Equal(peerGone, _sink.Errors.Count == 0);
    }

    /// <summary>Makes the function that receives the connection's events.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for the drop, which is posted last.</para>
    /// <para>When to use: When a connection is made.</para>
    /// <para>Expected outcome: Completes the source on the drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dropped">Completed when the drop arrives.</param>
    private static Func<SessionEvent, Task> SessionEvents(TaskCompletionSource dropped) =>
        sessionEvent =>
        {
            if (sessionEvent is ClientDropped)
            {
                dropped.TrySetResult();
            }

            return Task.CompletedTask;
        };

    /// <summary>A sink that keeps the lines written at error level.</summary>
    /// <remarks>
    /// <para>Purpose: The shared test sink drops the level, and these tests need it.</para>
    /// <para>When to use: Pass it to <see cref="GameLog.Configure"/>.</para>
    /// <para>Expected outcome: The error lines in <see cref="Errors"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class ErrorSink : ILogSink
    {
        /// <summary>The error lines, which the logger may write from several threads.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the lines for the assertions.</para>
        /// <para>When to use: By <see cref="Write"/> and <see cref="Errors"/>.</para>
        /// <para>Expected outcome: Only grows.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ConcurrentQueue<string> _errors = new();

        /// <summary>The error lines in order.</summary>
        /// <remarks>
        /// <para>Purpose: Gives a test a stable copy.</para>
        /// <para>When to use: After the calls.</para>
        /// <para>Expected outcome: Oldest first.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public IReadOnlyList<string> Errors => [.. _errors];

        /// <summary>Keeps a line when it is an error.</summary>
        /// <remarks>
        /// <para>Purpose: Lets a test tell errors from debug lines.</para>
        /// <para>When to use: By the logger.</para>
        /// <para>Expected outcome: Error lines are kept.</para>
        /// </remarks>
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

    /// <summary>A transport whose reads and writes wait until cancelled, or whose read fails.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for a client that is connected and quiet.</para>
    /// <para>When to use: As the connection's transport.</para>
    /// <para>Expected outcome: Receive and send never return normally.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class WaitingTransport : ITransport<HostMessage, ClientMessage>
    {
        /// <summary>Whether a read throws a failure at once.</summary>
        /// <remarks>
        /// <para>Purpose: Proves a real failure is still logged.</para>
        /// <para>When to use: Set before the connection starts.</para>
        /// <para>Expected outcome: False by default.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool ReceiveFails { get; init; }

        /// <summary>The failure that a read throws at once, or null.</summary>
        /// <remarks>
        /// <para>Purpose: Stands for a peer that went away.</para>
        /// <para>When to use: Set before the connection starts.</para>
        /// <para>Expected outcome: Null by default.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Exception? ReceiveError { get; init; }

        /// <summary>The failure that a write throws at once, or null.</summary>
        /// <remarks>
        /// <para>Purpose: Stands for a peer that went away, or a host that broke.</para>
        /// <para>When to use: Set before the connection starts.</para>
        /// <para>Expected outcome: Null by default.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Exception? SendError { get; init; }

        /// <summary>Waits until cancelled.</summary>
        /// <remarks>
        /// <para>Purpose: A quiet client.</para>
        /// <para>When to use: By the writer.</para>
        /// <para>Expected outcome: Never returns normally.</para>
        /// </remarks>
        /// <param name="message">The message, ignored.</param>
        /// <param name="cancellationToken">Ends the wait.</param>
        public Task SendAsync(HostMessage message, CancellationToken cancellationToken) =>
            SendError is { } error ? Task.FromException(error) : Task.Delay(Timeout.Infinite, cancellationToken);

        /// <summary>Waits until cancelled, or fails.</summary>
        /// <remarks>
        /// <para>Purpose: A quiet or a broken client.</para>
        /// <para>When to use: By the reader.</para>
        /// <para>Expected outcome: Never returns normally.</para>
        /// </remarks>
        /// <param name="cancellationToken">Ends the wait.</param>
        public async Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken)
        {
            if (ReceiveError is { } error)
            {
                throw error;
            }

            if (ReceiveFails)
            {
                throw new InvalidOperationException("The client broke.");
            }

            await Task.Delay(Timeout.Infinite, cancellationToken);
            return null;
        }

        /// <summary>Does nothing.</summary>
        /// <remarks>
        /// <para>Purpose: Satisfies the interface.</para>
        /// <para>When to use: By the connection's disposal.</para>
        /// <para>Expected outcome: Completes.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
