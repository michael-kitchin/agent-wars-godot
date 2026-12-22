using AgentWars.Core.Logging;

namespace AgentWars.Host.Sessions;

/// <summary>Where a connection posts the events of its reader.</summary>
/// <remarks>
/// <para>Purpose: A hosted game hands each connection from the lobby to the match and back. A queue that was closed refuses the events that arrive meanwhile, and the route sends them on to the queue that took over, so a drop that arrives during the change is never lost.</para>
/// <para>When to use: One for each <see cref="ClientConnection"/>.</para>
/// <para>Expected outcome: Events reach the current queue. A drop that every queue refused is told to the next queue that the connection moves to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="fallback">The delegate of a connection that was made without a queue, which cannot move.</param>
internal sealed class ConnectionRoute(Func<SessionEvent, Task> fallback)
{
    /// <summary>The queue that events go to, or null for the delegate.</summary>
    private volatile SessionQueue? _queue;

    /// <summary>Whether a drop was refused by a queue that was closed.</summary>
    private int _refusedDrop;

    /// <summary>Names the queue of the session that the connection starts in.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the constructor that takes a queue set it.</para>
    /// <para>When to use: Once, when the connection is made.</para>
    /// <para>Expected outcome: Events go to the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queue">The queue.</param>
    public void Use(SessionQueue queue) => _queue = queue;

    /// <summary>Moves the route to the queue of the next session.</summary>
    /// <remarks>
    /// <para>Purpose: After this, new events go to the new queue, and a drop that the old queue refused goes there too.</para>
    /// <para>When to use: After the new queue holds the connection's attach event.</para>
    /// <para>Expected outcome: Nothing is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The connection.</param>
    /// <param name="queue">The new queue.</param>
    public void Retarget(ClientConnection owner, SessionQueue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        _queue = queue;
        Interlocked.MemoryBarrier();
        if (Interlocked.Exchange(ref _refusedDrop, 0) == 1)
        {
            // Waits for room if the queue is full, and never throws, so nothing is observed.
            _ = queue.PostAsync(new ClientDropped(owner));
        }
    }

    /// <summary>Posts an event of the reader.</summary>
    /// <remarks>
    /// <para>Purpose: A closed queue refuses the event. When the route moved meanwhile, the event goes on to the new queue, and when it did not, a drop is kept for the next one.</para>
    /// <para>When to use: By the read loop of the connection.</para>
    /// <para>Expected outcome: True when the event reached a queue. False when no session takes the connection and the event was dropped with a trace line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The connection.</param>
    /// <param name="sessionEvent">The event.</param>
    public async Task<bool> PostAsync(ClientConnection owner, SessionEvent sessionEvent)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(sessionEvent);
        while (_queue is { } queue)
        {
            if (await queue.TryPostAsync(sessionEvent, CancellationToken.None).ConfigureAwait(false))
            {
                return true;
            }

            if (sessionEvent is ClientDropped)
            {
                Interlocked.Exchange(ref _refusedDrop, 1);
                Interlocked.MemoryBarrier();
            }

            if (ReferenceEquals(_queue, queue))
            {
                GameLog.Trace("Dropped a late {0}", sessionEvent.GetType().Name);
                return false;
            }

            if (sessionEvent is ClientDropped && Interlocked.Exchange(ref _refusedDrop, 0) == 0)
            {
                // The move found the refused drop and told the new queue already.
                return true;
            }
        }

        await fallback(sessionEvent).ConfigureAwait(false);
        return true;
    }
}
