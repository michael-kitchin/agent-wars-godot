using AgentWars.Core.Logging;

namespace AgentWars.Host.Transports;

/// <summary>The heartbeat of one connection over a network.</summary>
/// <remarks>
/// <para>Purpose: Notices a connection that is dead although no socket error showed it, and measures its round trip. A ping goes out every 5 seconds, and a side that has heard no whole message for 20 seconds treats the connection as lost. Time in which this side chose not to read does not count, because a peer's answer then waits unread.</para>
/// <para>When to use: One for each socket connection, on the host and on the client, run outside the session's event loop because resolving a global turn can take longer than a ping. Connections inside the process have none.</para>
/// <para>Expected outcome: <see cref="RunAsync"/> calls the lost action once and returns when the silence limit passes, or returns quietly when it is cancelled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="time">The clock of every interval, so a test moves time by hand.</param>
internal sealed class Heartbeat(TimeProvider time)
{
    /// <summary>The time between two pings.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps traffic low and still lets a side hear something well inside the silence limit.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Five seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    /// <summary>The time without a whole message after which the connection counts as lost.</summary>
    /// <remarks>
    /// <para>Purpose: Four missed pings, so one slow answer never cuts a connection off. Received bytes count too, see <see cref="Observe"/>.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Twenty seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan Silence = TimeSpan.FromSeconds(20);

    /// <summary>The longest time that one line may take from its first byte to its newline.</summary>
    /// <remarks>
    /// <para>Purpose: Any received byte counts as a sign of life, so a big view over a slow line does not cut off a healthy player. A peer that trickles bytes and never ends a line must still be bounded, and the limit on a line's size alone does not do that. Two minutes lets a line of 1 MiB arrive at about 9 KiB a second.</para>
    /// <para>When to use: By <see cref="IsLost"/>.</para>
    /// <para>Expected outcome: Two minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan LineTime = TimeSpan.FromMinutes(2);

    /// <summary>Guards the fields below, which the read loop, the heartbeat loop and the loop of the session touch.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the timestamps consistent. Nothing waits inside it.</para>
    /// <para>When to use: Around every read or write of the fields.</para>
    /// <para>Expected outcome: Held for a few instructions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _gate = new();

    /// <summary>When a whole message was last heard, or when reading went on after a pause.</summary>
    /// <remarks>
    /// <para>Purpose: The start of the silence that <see cref="Silence"/> limits.</para>
    /// <para>When to use: Set by <see cref="Heard"/> and <see cref="Resume"/>.</para>
    /// <para>Expected outcome: A timestamp of the clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _heardAt = time.GetTimestamp();

    /// <summary>Whether this side has stopped reading on purpose.</summary>
    /// <remarks>
    /// <para>Purpose: While true, the silence clock is stopped.</para>
    /// <para>When to use: Set by <see cref="Hold"/> and cleared by <see cref="Resume"/>.</para>
    /// <para>Expected outcome: False while the side reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _held;

    /// <summary>The total of received bytes at the last look.</summary>
    /// <remarks>
    /// <para>Purpose: A total that has grown since the last look is a sign of life.</para>
    /// <para>When to use: Set by <see cref="Observe"/>.</para>
    /// <para>Expected outcome: Zero before the first look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _seenTotal;

    /// <summary>When a line was first seen half read, or null when none is.</summary>
    /// <remarks>
    /// <para>Purpose: The start of the time that <see cref="LineTime"/> limits.</para>
    /// <para>When to use: Set by <see cref="Observe"/>, <see cref="Heard"/> and <see cref="Resume"/>.</para>
    /// <para>Expected outcome: Null between lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long? _lineSince;

    /// <summary>The number of the last ping that was sent.</summary>
    /// <remarks>
    /// <para>Purpose: A pong counts only for the ping that it names.</para>
    /// <para>When to use: Set by <see cref="NextPing"/>.</para>
    /// <para>Expected outcome: Zero before the first ping.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _sequence;

    /// <summary>When the last ping was sent.</summary>
    /// <remarks>
    /// <para>Purpose: The start of the round trip that a pong ends.</para>
    /// <para>When to use: Set by <see cref="NextPing"/>.</para>
    /// <para>Expected outcome: A timestamp of the clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _sentAt;

    /// <summary>Whether the last ping still waits for its pong.</summary>
    /// <remarks>
    /// <para>Purpose: A second pong for one ping must not measure a longer round trip.</para>
    /// <para>When to use: Set by <see cref="NextPing"/> and cleared by <see cref="Ponged"/>.</para>
    /// <para>Expected outcome: False before the first ping.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _awaiting;

    /// <summary>The latest measured round trip.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="RoundTrip"/>.</para>
    /// <para>When to use: Set by <see cref="Ponged"/>.</para>
    /// <para>Expected outcome: Null until the first matching pong.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TimeSpan? _roundTrip;

    /// <summary>The latest round trip, kept for the Players tab.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how good a player's connection is.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: Null until a ping has been answered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan? RoundTrip
    {
        get
        {
            lock (_gate)
            {
                return _roundTrip;
            }
        }
    }

    /// <summary>Notes that a whole message arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Only whole messages count as heard, so a line that trickles in does not keep a connection alive.</para>
    /// <para>When to use: By the read loop, after each message was decoded.</para>
    /// <para>Expected outcome: The silence starts again from zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Heard()
    {
        lock (_gate)
        {
            _heardAt = time.GetTimestamp();
            _lineSince = null;
        }
    }

    /// <summary>Notes what the connection has received, so that bytes of a message that is still arriving count as heard.</summary>
    /// <remarks>
    /// <para>Purpose: A healthy player's big view over a slow line takes longer than the silence limit, and the pings behind it wait in the same line. Received bytes prove that the peer is there. The time of one half-read line is limited separately.</para>
    /// <para>When to use: At each tick of <see cref="RunAsync"/>, before <see cref="IsLost"/>.</para>
    /// <para>Expected outcome: The silence starts again when the total has grown. The line clock starts when a line is first seen half read and stops when none is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="progress">What the transport has received.</param>
    public void Observe(ReceiveProgress progress)
    {
        lock (_gate)
        {
            if (progress.Total != _seenTotal)
            {
                _seenTotal = progress.Total;
                _heardAt = time.GetTimestamp();
            }

            _lineSince = progress.Partial ? _lineSince ?? time.GetTimestamp() : null;
        }
    }

    /// <summary>Stops the silence clock because this side does not read for now.</summary>
    /// <remarks>
    /// <para>Purpose: A side that holds back its reading, for the rate limit or the cap on unhandled requests, must not blame a peer whose answer waits unread.</para>
    /// <para>When to use: By the read loop, before it waits for room.</para>
    /// <para>Expected outcome: The connection is not lost while held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Hold()
    {
        lock (_gate)
        {
            _held = true;
        }
    }

    /// <summary>Starts the silence clock again from zero.</summary>
    /// <remarks>
    /// <para>Purpose: The peer gets the full limit from the moment this side reads on.</para>
    /// <para>When to use: By the read loop, when it reads again.</para>
    /// <para>Expected outcome: The silence counts from now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Resume()
    {
        lock (_gate)
        {
            _held = false;
            _heardAt = time.GetTimestamp();
            _lineSince = null;
        }
    }

    /// <summary>Makes the number of the next ping and notes when it is sent.</summary>
    /// <remarks>
    /// <para>Purpose: A pong names the ping it answers, so a late or made-up one measures nothing.</para>
    /// <para>When to use: Right before a ping is sent.</para>
    /// <para>Expected outcome: One more than the last number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long NextPing()
    {
        lock (_gate)
        {
            _sentAt = time.GetTimestamp();
            _awaiting = true;
            return ++_sequence;
        }
    }

    /// <summary>Notes that a pong arrived and measures the round trip.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the latest round trip.</para>
    /// <para>When to use: By the read loop, for each pong.</para>
    /// <para>Expected outcome: The round trip changes when the number is that of the last ping and no pong answered it before. Any other number changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sequence">The number that the peer sent back.</param>
    public void Ponged(long sequence)
    {
        lock (_gate)
        {
            if (_awaiting && sequence == _sequence)
            {
                _roundTrip = time.GetElapsedTime(_sentAt);
                _awaiting = false;
            }
        }
    }

    /// <summary>Whether the silence limit has passed.</summary>
    /// <remarks>
    /// <para>Purpose: The test that ends a connection.</para>
    /// <para>When to use: At each tick of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: False while this side holds back its reading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal bool IsLost()
    {
        lock (_gate)
        {
            return !_held && (time.GetElapsedTime(_heardAt) >= Silence || (_lineSince is { } since && time.GetElapsedTime(since) >= LineTime));
        }
    }

    /// <summary>Sends a ping every interval until the connection is lost or the token is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the peer's silence clock fresh and finds out when the peer's has run out.</para>
    /// <para>When to use: As a task of its own beside the connection.</para>
    /// <para>Expected outcome: Returns after calling <paramref name="lost"/> once, or when cancelled. A failure of <paramref name="ping"/> is the caller's to catch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ping">Queues one ping with the given sequence number.</param>
    /// <param name="lost">Called once when the silence limit passes.</param>
    /// <param name="progress">Reads what the connection has received, or null to count whole messages only.</param>
    /// <param name="cancellationToken">Ends the loop.</param>
    public async Task RunAsync(Action<long> ping, Action lost, Func<ReceiveProgress>? progress, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                await Task.Delay(Interval, time, cancellationToken).ConfigureAwait(false);
                if (progress is not null)
                {
                    Observe(progress());
                }

                if (IsLost())
                {
                    GameLog.Info("A connection heard nothing for {0} seconds, so it counts as lost", (int)Silence.TotalSeconds);
                    lost();
                    return;
                }

                ping(NextPing());
            }
        }
        catch (OperationCanceledException)
        {
            GameLog.Debug("The heartbeat of a connection stopped");
        }
    }
}
