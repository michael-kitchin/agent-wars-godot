namespace AgentWars.Presentation.Replay;

/// <summary>Numbers the replay requests of one client and tells which answer is the one that was asked for.</summary>
/// <remarks>
/// <para>Purpose: The host answers every replay request with the request's own number. A client that has asked again since, or that has given the replay up, must drop an older answer instead of showing it.</para>
/// <para>When to use: One for each client. Call <see cref="Next"/> for each request that is sent and <see cref="IsAwaited"/> for each answer that arrives.</para>
/// <para>Expected outcome: Only the answer to the newest request is awaited, and only once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayRequestCounter
{
    /// <summary>The number of the newest request, or 0 before the first.</summary>
    private int _newest;

    /// <summary>Whether the newest request is still waiting for its answer.</summary>
    private bool _waiting;

    /// <summary>Gets whether a request waits for its answer.</summary>
    /// <remarks>
    /// <para>Purpose: The client sends one request at a time, because the host refuses a second while the first is read.</para>
    /// <para>When to use: Before sending a request.</para>
    /// <para>Expected outcome: True from <see cref="Next"/> until the answer is taken or <see cref="Drop"/> is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Waiting => _waiting;

    /// <summary>Starts a request.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the number to send, and makes any earlier answer stale.</para>
    /// <para>When to use: When a replay request is sent.</para>
    /// <para>Expected outcome: A number that is larger than every earlier one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Next()
    {
        _newest++;
        _waiting = true;
        return _newest;
    }

    /// <summary>Takes an answer if it is the one that is awaited.</summary>
    /// <remarks>
    /// <para>Purpose: Drops stale answers and a second answer to the same request.</para>
    /// <para>When to use: When an answer arrives.</para>
    /// <para>Expected outcome: True once for the newest request's number, false for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request number that the answer carries.</param>
    public bool IsAwaited(int request)
    {
        if (!_waiting || request != _newest)
        {
            return false;
        }

        _waiting = false;
        return true;
    }

    /// <summary>Gives up the request that waits.</summary>
    /// <remarks>
    /// <para>Purpose: A replay that is left while a read runs must not take that read's answer later.</para>
    /// <para>When to use: When the replay closes.</para>
    /// <para>Expected outcome: No answer is awaited until the next <see cref="Next"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Drop() => _waiting = false;
}
