namespace AgentWars.Host.Clients;

/// <summary>Counts the updates that a client has read but its screen has not taken.</summary>
/// <remarks>
/// <para>Purpose: A screen that is busy, such as one that loads a map, takes no updates for a while, and a host that sends fast could fill the client's memory. The client stops reading when 1,024 updates or 64 MiB wait, and goes on when the screen has taken some. A client that does not read also does not answer pings, so a host that is faster than the screen drops it and it reconnects.</para>
/// <para>When to use: One for each <see cref="SeatClient"/>. The reading task calls <see cref="Added"/> and <see cref="WaitForRoomAsync"/>, and the screen's reader calls <see cref="Removed"/>.</para>
/// <para>Expected outcome: Counts never go below zero. The limits are fixed; a map load takes a few updates and a few megabytes, far below them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UpdateBacklog
{
    /// <summary>The most updates that may wait.</summary>
    public const int MaxUpdates = 1024;

    /// <summary>The most bytes of messages that may wait.</summary>
    public const long MaxBytes = 64L * 1024 * 1024;

    /// <summary>Guards the counts, which two threads change.</summary>
    private readonly object _gate = new();

    /// <summary>The updates that wait.</summary>
    private int _count;

    /// <summary>The bytes of the messages that wait.</summary>
    private long _bytes;

    /// <summary>What the reading task waits on, or null when nothing waits.</summary>
    private TaskCompletionSource? _room;

    /// <summary>Says whether the client should stop reading.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the reading task look before it reads.</para>
    /// <para>When to use: Before each read.</para>
    /// <para>Expected outcome: True at the limit of either count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsFull
    {
        get
        {
            lock (_gate)
            {
                return _count >= MaxUpdates || _bytes >= MaxBytes;
            }
        }
    }

    /// <summary>Counts an update that was queued.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the update's message size into the total.</para>
    /// <para>When to use: When the update is queued.</para>
    /// <para>Expected outcome: The counts grow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bytes">The size of the message that made the update.</param>
    public void Added(int bytes)
    {
        lock (_gate)
        {
            _count++;
            _bytes += Math.Max(0, bytes);
        }
    }

    /// <summary>Counts an update that the screen took.</summary>
    /// <remarks>
    /// <para>Purpose: Makes room and wakes the reading task when there is some.</para>
    /// <para>When to use: When the update is dequeued.</para>
    /// <para>Expected outcome: The counts shrink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bytes">The size that <see cref="Added"/> was given.</param>
    public void Removed(int bytes)
    {
        TaskCompletionSource? wake = null;
        lock (_gate)
        {
            _count = Math.Max(0, _count - 1);
            _bytes = Math.Max(0, _bytes - Math.Max(0, bytes));
            if (_room is not null && _count < MaxUpdates && _bytes < MaxBytes)
            {
                wake = _room;
                _room = null;
            }
        }

        wake?.TrySetResult();
    }

    /// <summary>Waits until there is room to read.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the reading task while the screen is behind.</para>
    /// <para>When to use: By the reading task when <see cref="IsFull"/> is true.</para>
    /// <para>Expected outcome: Returns at once with room, otherwise when the screen has taken enough.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the client is closed.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task WaitForRoomAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task waiting;
            lock (_gate)
            {
                if (_count < MaxUpdates && _bytes < MaxBytes)
                {
                    return;
                }

                _room ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                waiting = _room.Task;
            }

            await waiting.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
