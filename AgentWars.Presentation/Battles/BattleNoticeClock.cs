namespace AgentWars.Presentation.Battles;

/// <summary>Times the notice that closes by itself.</summary>
/// <remarks>
/// <para>Purpose: A timed notice closes after <see cref="BattleEndRules.TimedNoticeMs"/> only while the checkbox stays on. Once it was cleared, the notice stays until Ok.</para>
/// <para>When to use: Started when a timed notice shows and updated each frame.</para>
/// <para>Expected outcome: <see cref="Update"/> is true once, when the notice should close by itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleNoticeClock
{
    private long? _startMs;

    private bool _cleared;

    /// <summary>Starts the clock.</summary>
    /// <param name="nowMs">The time now, in milliseconds.</param>
    public void Start(long nowMs)
    {
        _startMs = nowMs;
        _cleared = false;
    }

    /// <summary>Tells whether the notice should close now.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the notice when the time has passed and the checkbox was never cleared during the wait.</para>
    /// <para>When to use: Each frame while the notice shows.</para>
    /// <para>Expected outcome: True at most once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="nowMs">The time now, in milliseconds.</param>
    /// <param name="autoStart">Whether the checkbox is on.</param>
    public bool Update(long nowMs, bool autoStart)
    {
        if (_startMs is not { } start)
        {
            return false;
        }

        _cleared |= !autoStart;
        if (_cleared || nowMs - start < BattleEndRules.TimedNoticeMs)
        {
            return false;
        }

        _startMs = null;
        return true;
    }

    /// <summary>Stops the clock.</summary>
    public void Stop() => _startMs = null;
}
