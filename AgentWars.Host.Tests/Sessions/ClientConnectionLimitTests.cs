using System.Collections.Concurrent;
using System.Threading.Channels;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the rate and the cap on unhandled requests in a client's read loop.</summary>
/// <remarks>
/// <para>Purpose: Proves that a client that floods the host is held back while the session is busy, is never cut off, and goes on when the session catches up, and that the host's own client is exempt.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClientConnectionLimitTests
{
    /// <summary>Lines of the longest size are read one at a time while the session holds them, and never more than 2 MiB are outstanding.</summary>
    [Fact]
    public async Task LargeLinesAreReadOnlyAsTheSessionHandlesThem()
    {
        var transport = new FeedTransport(lineBytes: SocketLimits.MaxLineBytes);
        var posted = new ConcurrentQueue<RequestReceived>();
        await using var connection = new ClientConnection(transport, Collect(posted));
        for (int index = 0; index < 12; index++)
        {
            transport.Feed();
        }

        connection.Start();
        int handled = 0;
        while (handled < 12)
        {
            RequestReceived next = await NextAsync(posted, handled);
            handled++;
            transport.ReleasedBytes += next.Bytes;
            connection.Handled(next);
        }

        Assert.True(transport.PeakOutstanding <= RequestBudget.MaxBytes, $"{transport.PeakOutstanding} bytes");
        Assert.Equal(12, transport.Reads);
    }

    /// <summary>Small lines are read up to 32 at a time, and the rest wait for the session.</summary>
    [Fact]
    public async Task SmallRequestsAreReadUpTo32AtATime()
    {
        var transport = new FeedTransport(lineBytes: 100);
        var posted = new ConcurrentQueue<RequestReceived>();
        await using var connection = new ClientConnection(transport, Collect(posted));
        for (int index = 0; index < 100; index++)
        {
            transport.Feed();
        }

        connection.Start();
        int handled = 0;
        while (handled < 100)
        {
            RequestReceived next = await NextAsync(posted, handled);
            handled++;
            transport.ReleasedBytes += next.Bytes;
            transport.ReleasedRequests++;
            connection.Handled(next);
        }

        Assert.True(transport.PeakRequests <= RequestBudget.MaxRequests, $"{transport.PeakRequests} requests");
    }

    /// <summary>A client of the host's own process is exempt: it is never held back for the cap.</summary>
    [Fact]
    public async Task TheHostsOwnClientIsExempt()
    {
        var transport = new FeedTransport(lineBytes: SocketLimits.MaxLineBytes);
        var posted = new ConcurrentQueue<RequestReceived>();
        await using var connection = new ClientConnection(transport, Collect(posted)) { IsLocal = true };
        for (int index = 0; index < 60; index++)
        {
            transport.Feed();
        }

        connection.Start();

        await WaitUntilAsync(() => posted.Count == 60);
        Assert.All(posted, received => Assert.Equal(0, received.Bytes));
    }

    /// <summary>A client over the rate is slowed on the fake clock and then recovers, and is still connected.</summary>
    [Fact]
    public async Task AFastClientIsSlowedAndRecovers()
    {
        var clock = new ManualTimeProvider();
        var transport = new FeedTransport(lineBytes: 50);
        var posted = new ConcurrentQueue<RequestReceived>();
        await using var connection = new ClientConnection(transport, Collect(posted), clock);
        for (int index = 0; index < 440; index++)
        {
            transport.Feed();
        }

        connection.Start();
        int handled = 0;
        int rounds = 0;
        while (handled < 440)
        {
            while (posted.TryDequeue(out RequestReceived? next))
            {
                handled++;
                connection.Handled(next);
            }

            // The reader is either waiting for the clock or for the handled requests, so move the clock by one token.
            if (clock.WaitingTimers > 0)
            {
                clock.Advance(TimeSpan.FromMilliseconds(25));
                rounds++;
            }
            else
            {
                await Task.Yield();
            }
        }

        Assert.True(rounds >= 1, "The client was never slowed.");
        Assert.Equal(440, transport.Reads);
    }

    /// <summary>Makes the function that collects a connection's events.</summary>
    /// <param name="posted">The queue of requests.</param>
    private static Func<SessionEvent, Task> Collect(ConcurrentQueue<RequestReceived> posted) => sessionEvent =>
    {
        if (sessionEvent is RequestReceived received)
        {
            posted.Enqueue(received);
        }

        return Task.CompletedTask;
    };

    /// <summary>Waits for the next request, with a limit that only catches a hang.</summary>
    /// <param name="posted">The queue.</param>
    /// <param name="alreadyTaken">How many requests were taken, so the wait is for one more.</param>
    private static async Task<RequestReceived> NextAsync(ConcurrentQueue<RequestReceived> posted, int alreadyTaken)
    {
        RequestReceived? next = null;
        await WaitUntilAsync(() => posted.TryDequeue(out next));
        return next ?? throw new InvalidOperationException($"No request after {alreadyTaken}.");
    }

    /// <summary>Waits until a condition holds.</summary>
    /// <param name="condition">The condition.</param>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The condition did not come true.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>A transport that gives lines that the test has fed, and measures how far ahead the reader is.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see what the read loop read, without a socket.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: A receive waits until a line is fed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lineBytes">The size that each line reports.</param>
    private sealed class FeedTransport(int lineBytes) : ITransport<HostMessage, ClientMessage>
    {
        /// <summary>The lines that wait to be read.</summary>
        private readonly Channel<ClientMessage> _lines = Channel.CreateUnbounded<ClientMessage>();

        /// <summary>The bytes read so far.</summary>
        private long _readBytes;

        /// <summary>The requests read so far.</summary>
        private int _readRequests;

        /// <summary>How many times the reader read a line.</summary>
        public int Reads => _readRequests;

        /// <summary>Bytes that the test says the session handled.</summary>
        public long ReleasedBytes { get; set; }

        /// <summary>Requests that the test says the session handled.</summary>
        public int ReleasedRequests { get; set; }

        /// <summary>The most bytes that were read and not released.</summary>
        public long PeakOutstanding { get; private set; }

        /// <summary>The most requests that were read and not released.</summary>
        public int PeakRequests { get; private set; }

        /// <summary>The size of the line that was read last.</summary>
        public int LastReceivedBytes => lineBytes;

        /// <summary>Makes one more line available.</summary>
        public void Feed() => _lines.Writer.TryWrite(new UnreadyRequest(1));

        /// <summary>Sends nothing.</summary>
        /// <param name="message">The message.</param>
        /// <param name="cancellationToken">The token.</param>
        public Task SendAsync(HostMessage message, CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Gives the next fed line, or waits.</summary>
        /// <param name="cancellationToken">Ends the wait.</param>
        public async Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken)
        {
            ClientMessage line = await _lines.Reader.ReadAsync(cancellationToken);
            _readBytes += lineBytes;
            _readRequests++;
            PeakOutstanding = Math.Max(PeakOutstanding, _readBytes - ReleasedBytes);
            PeakRequests = Math.Max(PeakRequests, _readRequests - ReleasedRequests);
            return line;
        }

        /// <summary>Closes nothing.</summary>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>A slow client is not cut off by the many lobby states that another client causes.</summary>
    /// <remarks>
    /// <para>Purpose: Each rename, pick or option sends the whole lobby to everyone, so one busy client could otherwise fill the queue of a slow one.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The writer sends the first state, the chat line between, and the newest state last.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task ManyLobbyStatesShareOnePlaceInTheQueue()
    {
        var slots = new SnapshotSlots();
        LobbyStateUpdate[] states = [.. Enumerable.Range(1, 400).Select(number => new LobbyStateUpdate($"map-{number}", [], null!, false, [], false, false, false, false, false, false, null))];

        HostMessage[] queued = [.. states.Take(300).Append<HostMessage>(new MatchStarting("map", null)).Concat(states.Skip(300)).Select(slots.Place).OfType<HostMessage>()];

        Assert.Equal(3, queued.Length);
        Assert.Same(states[299], Assert.IsType<SnapshotSlot>(queued[0]).Take());
        Assert.IsType<MatchStarting>(queued[1]);
        Assert.Same(states[399], Assert.IsType<SnapshotSlot>(queued[2]).Take());
        Assert.IsType<SnapshotSlot>(slots.Place(states[0]));
    }

    /// <summary>A list in an edit has a bound.</summary>
    /// <remarks>
    /// <para>Purpose: The match keeps and sends what an edit holds, so a client must not be able to make it as long as it likes.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The longest allowed lists pass and one more entry is refused.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheListsOfAnEditAreBounded()
    {
        AgentWars.Core.Edits.SetQueueEdit Queue(int count) => new(default, [.. Enumerable.Repeat(default(AgentWars.Core.Production.QueueEntry)!, count)]);
        AgentWars.Core.Edits.AssignOrderEdit Patrol(int count) => new(default, default, null, null, null, [.. Enumerable.Repeat(default(AgentWars.Core.Geometry.HexCell), count)], null);

        Assert.Null(EditLimits.Refusal(Queue(EditLimits.MaxQueueEntries)));
        Assert.NotNull(EditLimits.Refusal(Queue(EditLimits.MaxQueueEntries + 1)));
        Assert.Null(EditLimits.Refusal(Patrol(EditLimits.MaxWaypoints)));
        Assert.NotNull(EditLimits.Refusal(Patrol(EditLimits.MaxWaypoints + 1)));
        Assert.Null(EditLimits.Refusal(null));
    }
}
