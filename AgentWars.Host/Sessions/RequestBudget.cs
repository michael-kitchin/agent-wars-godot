using AgentWars.Host.Transports;

namespace AgentWars.Host.Sessions;

/// <summary>Counts what one client has sent and its session has not handled yet.</summary>
/// <remarks>
/// <para>Purpose: A rate limit alone lets a burst of 400 large lines fill the memory while a long turn resolves. The read loop waits here for room before it reads the next line, and the session gives room back when it has handled a request.</para>
/// <para>When to use: One for each client that came over a socket. The read loop calls <see cref="WaitForRoomAsync"/> and <see cref="Add"/>, and the loop of the session calls <see cref="Release"/>.</para>
/// <para>Expected outcome: At most 32 requests and 2 MiB are read and not handled. With at most 12 signed-in clients that is under the 1,024 events of the session's queue, so one client never keeps the events of the others out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RequestBudget
{
    /// <summary>The most requests that may be read and not handled.</summary>
    internal const int MaxRequests = 32;

    /// <summary>The most bytes that may be read and not handled.</summary>
    internal const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Guards the two counters.</summary>
    private readonly object _gate = new();

    /// <summary>Completed when room is given back, and then replaced, so a read loop that waits wakes up.</summary>
    private TaskCompletionSource _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Requests that were read and not handled.</summary>
    private int _requests;

    /// <summary>Bytes of the requests that were read and not handled.</summary>
    private long _bytes;

    /// <summary>The requests that wait now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see the cap.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: A count from zero to the maximum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal int Requests
    {
        get
        {
            lock (_gate)
            {
                return _requests;
            }
        }
    }

    /// <summary>The bytes that wait now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see the cap.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: A count from zero to the maximum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal long Bytes
    {
        get
        {
            lock (_gate)
            {
                return _bytes;
            }
        }
    }

    /// <summary>Waits until one more line, even of the longest size, would still fit.</summary>
    /// <remarks>
    /// <para>Purpose: Holds back the read, so the bytes that the host has read stay under <see cref="MaxBytes"/> whatever the next line turns out to be.</para>
    /// <para>When to use: By the read loop of a client, before each receive.</para>
    /// <para>Expected outcome: Returns when fewer than <see cref="MaxRequests"/> requests wait and at most <see cref="MaxBytes"/> minus one longest line of bytes wait.</para>
    /// <para>Exceptions: An operation cancelled exception when the token was cancelled.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task WaitForRoomAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task changed;
            lock (_gate)
            {
                if (_requests < MaxRequests && _bytes <= MaxBytes - SocketLimits.MaxLineBytes - 1)
                {
                    return;
                }

                changed = _changed.Task;
            }

            await changed.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Counts a request that was read.</summary>
    /// <remarks>
    /// <para>Purpose: The request now waits for the session.</para>
    /// <para>When to use: By the read loop, right after a receive.</para>
    /// <para>Expected outcome: One more request and its bytes wait.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bytes">The size of its line.</param>
    public void Add(int bytes)
    {
        lock (_gate)
        {
            _requests++;
            _bytes += bytes;
        }
    }

    /// <summary>Gives back the room of a request that was handled.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a held read loop go on.</para>
    /// <para>When to use: By the session's loop, after it handled the request. Safe from any thread.</para>
    /// <para>Expected outcome: The request and its bytes no longer count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bytes">The size that was added.</param>
    public void Release(int bytes)
    {
        TaskCompletionSource woken;
        lock (_gate)
        {
            _requests = Math.Max(0, _requests - 1);
            _bytes = Math.Max(0, _bytes - bytes);
            woken = _changed;
            _changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        woken.TrySetResult();
    }
}
