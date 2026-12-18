namespace AgentWars.Presentation.Battles;

/// <summary>Sends requests one after the other, in the order they were given.</summary>
/// <remarks>
/// <para>Purpose: A plain send starts a task for each request and keeps no order. A cargo edit must reach the host before the Ready that follows it, so the battle's requests wait in a line, and each starts only when the one before it has finished.</para>
/// <para>When to use: One for each match, for the requests whose order matters. It does not run anything on a particular thread.</para>
/// <para>Expected outcome: Requests run one at a time in the order of <see cref="EnqueueAsync"/>. A send that fails is reported to the failure handler and never blocks the next one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="onFailure">Called with the exception of a send that failed, or null to ignore it.</param>
public sealed class RequestLine(Action<Exception>? onFailure = null)
{
    /// <summary>Guards the tail of the line.</summary>
    private readonly object _gate = new();

    /// <summary>The task of the request that was queued last.</summary>
    private Task _tail = Task.CompletedTask;

    /// <summary>Adds a request to the end of the line.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the send when every earlier one has finished.</para>
    /// <para>When to use: For each request whose order matters.</para>
    /// <para>Expected outcome: A task that completes when this request has been sent, or has failed. It never faults.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null send.</para>
    /// </remarks>
    /// <param name="send">Starts the send.</param>
    public Task EnqueueAsync(Func<Task> send)
    {
        ArgumentNullException.ThrowIfNull(send);
        lock (_gate)
        {
            _tail = RunAfterAsync(_tail, send);
            return _tail;
        }
    }

    /// <summary>Waits for the earlier request and then runs this one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order and swallows failures after reporting them.</para>
    /// <para>When to use: By <see cref="EnqueueAsync"/>.</para>
    /// <para>Expected outcome: Completes normally whether the send succeeded or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The task of the request before this one.</param>
    /// <param name="send">Starts the send.</param>
    private async Task RunAfterAsync(Task before, Func<Task> send)
    {
        await before.ConfigureAwait(false);
        try
        {
            await send().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            onFailure?.Invoke(exception);
        }
    }
}
