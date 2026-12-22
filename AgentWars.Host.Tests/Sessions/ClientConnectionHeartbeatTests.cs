using System.Collections.Concurrent;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the heartbeat that the host runs beside each connection over a network.</summary>
/// <remarks>
/// <para>Purpose: A dead connection must be noticed without waiting for the operating system, a connection that is only quiet must not be cut off, and the host must never blame a client for time in which the host itself did not read.</para>
/// <para>When to use: Runs with the host tests. Every wait is for a condition, and the clock moves by hand.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClientConnectionHeartbeatTests
{
    /// <summary>A ping goes out every 5 seconds and a pong measures the round trip.</summary>
    [Fact]
    public async Task APingGoesOutEveryFiveSecondsAndAPongMeasuresTheRoundTrip()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        await using var connection = new ClientConnection(transport, IgnoreAsync, clock);
        connection.Start();

        await StepAsync(clock, transport, 1);
        clock.Advance(TimeSpan.FromMilliseconds(40));
        transport.Feed(new ClientPong(1));
        await WaitUntilAsync(() => connection.RoundTrip is not null);
        await StepAsync(clock, transport, 2);

        Assert.Equal(TimeSpan.FromMilliseconds(40), connection.RoundTrip);
        Assert.Equal([1L, 2L], transport.Sent.OfType<HostPing>().Select(ping => ping.Sequence));
    }

    /// <summary>A connection that never delivers a whole message is cut off after 20 seconds, as one whose line trickles in is.</summary>
    [Fact]
    public async Task ASilentConnectionIsCutOffAfterTwentySeconds()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        var events = new ConcurrentQueue<SessionEvent>();
        await using var connection = new ClientConnection(transport, Collect(events), clock);
        connection.Start();

        for (int step = 1; step <= 3; step++)
        {
            await StepAsync(clock, transport, step);
        }

        Assert.DoesNotContain(events, sessionEvent => sessionEvent is ClientDropped);
        await WaitUntilAsync(() => clock.WaitingTimers >= 1);
        clock.Advance(Heartbeat.Interval);

        await WaitUntilAsync(() => events.Any(sessionEvent => sessionEvent is ClientDropped));
        Assert.Equal(3, transport.Sent.OfType<HostPing>().Count());
    }

    /// <summary>A client whose big message arrives slowly is not cut off while bytes keep coming, and is when a line takes over two minutes.</summary>
    [Fact]
    public async Task AMessageThatArrivesSlowlyKeepsTheConnectionAliveForALimitedTime()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        var events = new ConcurrentQueue<SessionEvent>();
        await using var connection = new ClientConnection(transport, Collect(events), clock);
        connection.Start();

        for (int step = 1; step <= 24; step++)
        {
            transport.Progress = new ReceiveProgress(step * 1000L, Partial: true);
            await StepAsync(clock, transport, step);
        }

        Assert.DoesNotContain(events, sessionEvent => sessionEvent is ClientDropped);
        transport.Progress = new ReceiveProgress(25_000, Partial: true);
        await WaitUntilAsync(() => clock.WaitingTimers >= 1);
        clock.Advance(Heartbeat.Interval);

        await WaitUntilAsync(() => events.Any(sessionEvent => sessionEvent is ClientDropped));
    }

    /// <summary>Any whole message keeps the connection alive, a pong included.</summary>
    [Fact]
    public async Task AnswersKeepTheConnectionAlive()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        var events = new ConcurrentQueue<SessionEvent>();
        await using var connection = new ClientConnection(transport, Collect(events), clock);
        connection.Start();

        for (int step = 1; step <= 12; step++)
        {
            await StepAsync(clock, transport, step);
            transport.Feed(new ClientPong(step));
        }

        Assert.DoesNotContain(events, sessionEvent => sessionEvent is ClientDropped);
    }

    /// <summary>A ping from the client is answered at once and never reaches the session.</summary>
    [Fact]
    public async Task AClientPingIsAnsweredWithoutTheSession()
    {
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        var events = new ConcurrentQueue<SessionEvent>();
        await using var connection = new ClientConnection(transport, Collect(events), new ManualTimeProvider());
        connection.Start();

        transport.Feed(new ClientPing(7));

        await WaitUntilAsync(() => transport.Sent.OfType<HostPong>().Any(pong => pong.Sequence == 7));
        Assert.Empty(events.OfType<RequestReceived>());
    }

    /// <summary>A flood of pings takes no room in the cap on unhandled requests.</summary>
    [Fact]
    public async Task PingsTakeNoRoomInTheCapOnUnhandledRequests()
    {
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        await using var connection = new ClientConnection(transport, _ => Task.CompletedTask, new ManualTimeProvider());
        connection.Start();

        for (int index = 1; index <= 100; index++)
        {
            transport.Feed(new ClientPing(index));
        }

        await WaitUntilAsync(() => transport.Sent.OfType<HostPong>().Count() == 100);
    }

    /// <summary>A client that the host holds back for a minute is not blamed, and the silence counts from zero when the host reads on.</summary>
    [Fact]
    public async Task AClientHeldBackByTheCapIsNotBlamedAndGetsTheFullLimitAfterwards()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        var events = new ConcurrentQueue<SessionEvent>();
        await using var connection = new ClientConnection(transport, Collect(events), clock);
        for (int index = 0; index < RequestBudget.MaxRequests + 8; index++)
        {
            transport.Feed(new UnreadyRequest(1));
        }

        connection.Start();
        await WaitUntilAsync(() => events.OfType<RequestReceived>().Count() == RequestBudget.MaxRequests);
        // The reader now waits for room, so a pong of the client would wait unread.
        for (int step = 1; step <= 12; step++)
        {
            await StepAsync(clock, transport, step);
        }

        Assert.DoesNotContain(events, sessionEvent => sessionEvent is ClientDropped);
        foreach (RequestReceived received in events.OfType<RequestReceived>().ToList())
        {
            connection.Handled(received);
        }

        await WaitUntilAsync(() => events.OfType<RequestReceived>().Count() == RequestBudget.MaxRequests + 8);
        foreach (RequestReceived received in events.OfType<RequestReceived>().Skip(RequestBudget.MaxRequests).ToList())
        {
            connection.Handled(received);
        }

        // From here the reader waits for a message, so the full limit counts from the moment it read on.
        for (int step = 13; step <= 15; step++)
        {
            await StepAsync(clock, transport, step);
        }

        Assert.DoesNotContain(events, sessionEvent => sessionEvent is ClientDropped);
        await WaitUntilAsync(() => clock.WaitingTimers >= 1);
        clock.Advance(Heartbeat.Interval);
        await WaitUntilAsync(() => events.Any(sessionEvent => sessionEvent is ClientDropped));
    }

    /// <summary>A connection inside the process has no heartbeat.</summary>
    [Fact]
    public async Task AConnectionInsideTheProcessHasNoHeartbeat()
    {
        var clock = new ManualTimeProvider();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>(isRemote: false);
        await using var connection = new ClientConnection(transport, IgnoreAsync, clock);

        connection.Start();
        clock.Advance(TimeSpan.FromMinutes(5));
        await Task.Yield();

        Assert.Equal(0, clock.WaitingTimers);
        Assert.Empty(transport.Sent);
        Assert.Null(connection.RoundTrip);
    }

    /// <summary>Waits for the heartbeat to arm its timer, moves the clock by one interval and waits for the ping that follows.</summary>
    /// <remarks>
    /// <para>Purpose: Moves a fake clock in the step that the heartbeat takes, so no timer is skipped.</para>
    /// <para>When to use: Once for each ping that a test expects.</para>
    /// <para>Expected outcome: The ping with this number was sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clock">The clock to move.</param>
    /// <param name="transport">The transport that the ping goes out on.</param>
    /// <param name="sequence">The number of the ping to wait for.</param>
    private static async Task StepAsync(ManualTimeProvider clock, ScriptedTransport<HostMessage, ClientMessage> transport, int sequence)
    {
        await WaitUntilAsync(() => clock.WaitingTimers >= 1);
        clock.Advance(Heartbeat.Interval);
        await WaitUntilAsync(() => transport.Sent.OfType<HostPing>().Any(ping => ping.Sequence == sequence));
    }

    /// <summary>Takes events and forgets them.</summary>
    /// <remarks>
    /// <para>Purpose: A connection needs somewhere to post to.</para>
    /// <para>When to use: When a test looks at no event.</para>
    /// <para>Expected outcome: Completes at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event.</param>
    private static Task IgnoreAsync(SessionEvent sessionEvent) => Task.CompletedTask;

    /// <summary>Makes the function that keeps a connection's events.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look at what the connection posted.</para>
    /// <para>When to use: When a connection is made.</para>
    /// <para>Expected outcome: Every event is queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="events">Receives the events.</param>
    private static Func<SessionEvent, Task> Collect(ConcurrentQueue<SessionEvent> events) => sessionEvent =>
    {
        events.Enqueue(sessionEvent);
        return Task.CompletedTask;
    };

    /// <summary>Waits for a condition, up to a limit that only catches a hang.</summary>
    /// <remarks>
    /// <para>Purpose: Tests wait for what they need and never for a time.</para>
    /// <para>When to use: Wherever a test needs another task to get somewhere.</para>
    /// <para>Expected outcome: Returns when the condition is true.</para>
    /// <para>Exceptions: An assertion failure after two minutes.</para>
    /// </remarks>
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
}
