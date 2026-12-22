using AgentWars.Core.Logging;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>One countdown on the session's clock.</summary>
/// <remarks>
/// <para>Purpose: Runs a countdown on the session's <see cref="TimeProvider"/> and posts <see cref="ClockElapsed"/> when it reaches zero. It can stop and go on with the time that was left, so a battle or a pause does not eat a player's planning time.</para>
/// <para>When to use: One for each countdown, used only from the session's event loop. The waiting task posts and touches nothing else.</para>
/// <para>Expected outcome: At most one event for each start. A start, a stop or a clear makes the earlier event stale through its generation.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="slot">The countdown that this is.</param>
/// <param name="time">The clock that the countdown runs on.</param>
/// <param name="post">Posts an event to the session.</param>
internal sealed class SessionClock(ClockSlot slot, TimeProvider time, Func<SessionEvent, Task> post)
{
    /// <summary>Ends the waiting task of the current start.</summary>
    /// <remarks>
    /// <para>Purpose: A stopped or restarted countdown must not leave a timer behind.</para>
    /// <para>When to use: Replaced at each start and cancelled at each stop.</para>
    /// <para>Expected outcome: Null while nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CancellationTokenSource? _waiting;

    /// <summary>The number of the current start.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the loop tell the event of this start from an older one.</para>
    /// <para>When to use: Raised at each start and each stop.</para>
    /// <para>Expected outcome: Only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _generation;

    /// <summary>The time that was left when the countdown stopped or started.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="_startedAt"/> it gives the time left while running.</para>
    /// <para>When to use: Set by every start, stop and resume.</para>
    /// <para>Expected outcome: Zero once the countdown elapsed or was cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TimeSpan _left;

    /// <summary>When the countdown last started or went on.</summary>
    /// <remarks>
    /// <para>Purpose: Measures the time that has passed while running.</para>
    /// <para>When to use: Read only while running.</para>
    /// <para>Expected outcome: A timestamp of the session's clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _startedAt;

    /// <summary>Whether the time runs down now.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a running countdown from a stopped or an ended one.</para>
    /// <para>When to use: Read by <see cref="Running"/>.</para>
    /// <para>Expected outcome: False after a stop, an end or a clear.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _running;

    /// <summary>Whether the loop has taken the end of this countdown.</summary>
    /// <remarks>
    /// <para>Purpose: A clock can be stopped when its time is up but its event still waits in the queue. That end must come after the stop, so no time left is not the same as having ended.</para>
    /// <para>When to use: Read by <see cref="Resume"/>.</para>
    /// <para>Expected outcome: True only after <see cref="Take"/> accepted the event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _ended;

    /// <summary>The whole time of the countdown that was started last.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Total"/>, so a client can show how much of the time has gone.</para>
    /// <para>When to use: Set by <see cref="Start"/> and <see cref="Clear"/>.</para>
    /// <para>Expected outcome: Zero when nothing was started or after a clear.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TimeSpan _total;

    /// <summary>Whether a countdown is active: started and not cleared, whether it runs, is stopped or has elapsed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a clock that has something to show from one that has not.</para>
    /// <para>When to use: By the code that reconciles the clocks with the state.</para>
    /// <para>Expected outcome: False before the first start and after a clear.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Active => _total > TimeSpan.Zero;

    /// <summary>Whether the time runs down now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the caller tell a running clock from a stopped one.</para>
    /// <para>When to use: After a start, stop or resume.</para>
    /// <para>Expected outcome: False once the countdown elapsed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Running => _running;

    /// <summary>The whole time of the countdown, or zero when none is active.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the clock message.</para>
    /// <para>When to use: When a message is made.</para>
    /// <para>Expected outcome: The time given to <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan Total => _total;

    /// <summary>The time that is left now.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the clock message.</para>
    /// <para>When to use: When a message is made.</para>
    /// <para>Expected outcome: Never below zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan Remaining
    {
        get
        {
            TimeSpan left = _running ? _left - time.GetElapsedTime(_startedAt) : _left;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }
    }

    /// <summary>Starts a new countdown that runs.</summary>
    /// <remarks>
    /// <para>Purpose: Begins a clock, ending any earlier one of this slot.</para>
    /// <para>When to use: When the condition that a clock waits for comes true.</para>
    /// <para>Expected outcome: An event follows after <paramref name="total"/> unless the clock is stopped, cleared or started again first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="total">The whole time.</param>
    public void Start(TimeSpan total)
    {
        _total = total;
        Arm(total);
    }

    /// <summary>Stops the countdown and keeps the time that was left.</summary>
    /// <remarks>
    /// <para>Purpose: A battle or a pause holds the turn, and planning time must not run out meanwhile.</para>
    /// <para>When to use: While the match waits for something other than the players' planning.</para>
    /// <para>Expected outcome: No event follows until <see cref="Resume"/>. Nothing happens for a clock that does not run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        if (!_running)
        {
            return;
        }

        _left = Remaining;
        Halt();
        GameLog.Debug("The {0} clock stopped", slot);
    }

    /// <summary>Goes on with the time that was left.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a stop.</para>
    /// <para>When to use: When the match goes back to waiting for planning.</para>
    /// <para>Expected outcome: Nothing happens for a clock that runs, that elapsed or that was never started. A clock that was stopped with no time left ends at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Resume()
    {
        if (_running || !Active || _ended)
        {
            return;
        }

        Arm(_left);
        GameLog.Debug("The {0} clock went on", slot);
    }

    /// <summary>Notes that an event of this clock was handled and the time is up.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the clock that it elapsed, so it no longer runs and shows zero.</para>
    /// <para>When to use: When the loop takes a current <see cref="ClockElapsed"/>.</para>
    /// <para>Expected outcome: True for the current generation of a running clock, and false for a stale event, which the caller must ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public bool Take(ClockElapsed elapsed)
    {
        ArgumentNullException.ThrowIfNull(elapsed);
        if (elapsed.Slot != slot || elapsed.Generation != _generation || !_running)
        {
            return false;
        }

        _running = false;
        _ended = true;
        _left = TimeSpan.Zero;
        _waiting = null;
        return true;
    }

    /// <summary>Ends the countdown and forgets it.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a clock away for good, as when its turn or its beat is over.</para>
    /// <para>When to use: When the thing that the clock counted for has ended.</para>
    /// <para>Expected outcome: No event follows, and the clock is no longer active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        Halt();
        _left = TimeSpan.Zero;
        _total = TimeSpan.Zero;
    }

    /// <summary>Starts the waiting task for the time that is left.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="Start"/> and <see cref="Resume"/>.</para>
    /// <para>When to use: From those two only.</para>
    /// <para>Expected outcome: One event after <paramref name="left"/> unless the task is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The time to wait.</param>
    private void Arm(TimeSpan left)
    {
        Halt();
        _left = left;
        _running = true;
        _ended = false;
        _startedAt = time.GetTimestamp();
        long generation = ++_generation;
        var waiting = new CancellationTokenSource();
        _waiting = waiting;
        CancellationToken token = waiting.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(left, time, token).ConfigureAwait(false);
                await post(new ClockElapsed(slot, generation)).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                GameLog.Trace("A clock wait was cancelled");
            }
        });
    }

    /// <summary>Cancels the waiting task and makes its event stale.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by every way that a countdown stops.</para>
    /// <para>When to use: From <see cref="Stop"/>, <see cref="Clear"/> and <see cref="Arm"/>.</para>
    /// <para>Expected outcome: The clock does not run, and an event that was already posted no longer matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Halt()
    {
        _running = false;
        _generation++;
        _waiting?.Cancel();
        _waiting?.Dispose();
        _waiting = null;
    }
}
