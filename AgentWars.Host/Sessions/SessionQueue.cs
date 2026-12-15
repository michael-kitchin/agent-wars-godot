using System.Threading.Channels;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Sessions;

/// <summary>The one queue of session events.</summary>
/// <remarks>
/// <para>Purpose: Makes the session loop the only code that touches the state, so nothing needs a lock. Clients, consultations and the controls of the commanders write to it, and only the loop and the closing code read it.</para>
/// <para>When to use: Made once by <see cref="HostSession"/>.</para>
/// <para>Expected outcome: Bounded at 1024 events, and closed when the match ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SessionQueue
{
    /// <summary>The most events that may wait, after which a writer waits for room.</summary>
    private const int MaxQueuedEvents = 1024;

    /// <summary>The bounded channel that holds the waiting events, completed when the match ends.</summary>
    private readonly Channel<SessionEvent> _events = Channel.CreateBounded<SessionEvent>(MaxQueuedEvents);

    /// <summary>Posts an event and logs it if the session has already ended.</summary>
    /// <remarks>
    /// <para>Purpose: Lets clients and consultations report without caring about the end.</para>
    /// <para>When to use: By client connections and consultations, which may finish after the match has ended.</para>
    /// <para>Expected outcome: The event is queued, or dropped with a trace line when the queue is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event to post.</param>
    public async Task PostAsync(SessionEvent sessionEvent)
    {
        if (!await TryPostAsync(sessionEvent, CancellationToken.None).ConfigureAwait(false))
        {
            GameLog.Trace("Dropped a late {0}", sessionEvent.GetType().Name);
        }
    }

    /// <summary>Writes an event to the queue, waiting for room.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for room instead of failing, and reports a closed queue instead of throwing.</para>
    /// <para>When to use: Through <see cref="PostAsync"/>, or directly when the caller must know whether the event was queued.</para>
    /// <para>Expected outcome: True when queued, false when the queue is closed.</para>
    /// <para>Exceptions: An operation cancelled exception when the token was cancelled.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event to post.</param>
    /// <param name="cancellationToken">Cancels the wait for room.</param>
    public async Task<bool> TryPostAsync(SessionEvent sessionEvent, CancellationToken cancellationToken)
    {
        while (await _events.Writer.WaitToWriteAsync(cancellationToken).ConfigureAwait(false))
        {
            if (_events.Writer.TryWrite(sessionEvent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes an event without waiting.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client's own thread give a command without ever blocking.</para>
    /// <para>When to use: By the controls of the commanders.</para>
    /// <para>Expected outcome: True when queued. False, with a trace line, when the queue is closed or full.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sessionEvent">The event to post.</param>
    public bool TryPostNow(SessionEvent sessionEvent)
    {
        if (_events.Writer.TryWrite(sessionEvent))
        {
            return true;
        }

        GameLog.Trace("Dropped a {0} that found the queue closed or full", sessionEvent.GetType().Name);
        return false;
    }

    /// <summary>Waits for the next event.</summary>
    /// <remarks>
    /// <para>Purpose: The loop's read.</para>
    /// <para>When to use: By the session loop only.</para>
    /// <para>Expected outcome: The oldest event.</para>
    /// <para>Exceptions: An operation cancelled exception when the token was cancelled, and a channel closed exception when the queue was closed and is empty.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public ValueTask<SessionEvent> ReadAsync(CancellationToken cancellationToken) => _events.Reader.ReadAsync(cancellationToken);

    /// <summary>Closes the queue and gives back what was left in it.</summary>
    /// <remarks>
    /// <para>Purpose: At the end, a client that attached late must still be closed.</para>
    /// <para>When to use: By the closing code of the session.</para>
    /// <para>Expected outcome: No more events are accepted, and the events that waited are returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<SessionEvent> CompleteAndDrain()
    {
        _events.Writer.TryComplete();
        while (_events.Reader.TryRead(out SessionEvent? pending))
        {
            yield return pending;
        }
    }
}
