using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>The short wait for draft orders after a clock ran out.</summary>
/// <remarks>
/// <para>Purpose: Draft orders live on the players' computers, so when time is up the host asks each seat that is not Ready and waits five seconds for the answers.</para>
/// <para>When to use: One for the turn clock and one for the beat clock.</para>
/// <para>Expected outcome: Knows which seats were asked and have not answered, and runs the five seconds on the session's clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="clock">The five-second countdown of this window.</param>
internal sealed class DraftWindow(SessionClock clock)
{
    /// <summary>The seats that were asked and have not answered.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is still here when the time ends commits nothing.</para>
    /// <para>When to use: Read through <see cref="Pending"/>.</para>
    /// <para>Expected outcome: Empty when nobody waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<SeatId> _asked = [];

    /// <summary>Whether the window was opened and has not yet ended.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the time of asking from the time after it.</para>
    /// <para>When to use: By the clocks.</para>
    /// <para>Expected outcome: True from <see cref="Open"/> until every seat answered or the time ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen { get; private set; }

    /// <summary>The seats that still have to answer.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the caller commit nothing for them when the time ends.</para>
    /// <para>When to use: When the window's time elapsed.</para>
    /// <para>Expected outcome: A copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<SeatId> Pending => [.. _asked];

    /// <summary>Whether the seat was asked and has not answered.</summary>
    /// <remarks>
    /// <para>Purpose: Only an asked seat may send timed orders.</para>
    /// <para>When to use: When a timed request arrives.</para>
    /// <para>Expected outcome: True until <see cref="Answered"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Waits(SeatId seat) => _asked.Contains(seat);

    /// <summary>Opens the window for the seats that were asked.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the five seconds.</para>
    /// <para>When to use: Right after the asking messages went out.</para>
    /// <para>Expected outcome: With no seat, the window is over at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats that were asked.</param>
    public void Open(IEnumerable<SeatId> seats)
    {
        _asked.Clear();
        _asked.UnionWith(seats);
        IsOpen = _asked.Count > 0;
        if (IsOpen)
        {
            clock.Start(ClockLengths.DraftWait);
        }
    }

    /// <summary>Notes that a seat answered, or left, and ends the window when nobody is left.</summary>
    /// <remarks>
    /// <para>Purpose: A window that has no one to wait for ends early.</para>
    /// <para>When to use: After a seat's timed orders were taken, or when its player is gone.</para>
    /// <para>Expected outcome: True when this answer ended the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Answered(SeatId seat)
    {
        _asked.Remove(seat);
        if (IsOpen && _asked.Count == 0)
        {
            Close();
            return true;
        }

        return false;
    }

    /// <summary>Stops the five seconds while the match waits for something else.</summary>
    /// <remarks>
    /// <para>Purpose: A pause must not eat the time that a player has to answer.</para>
    /// <para>When to use: While planning or the beat is not open.</para>
    /// <para>Expected outcome: The time left is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop() => clock.Stop();

    /// <summary>Goes on with the five seconds that were left.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a stop.</para>
    /// <para>When to use: When planning or the beat is open again.</para>
    /// <para>Expected outcome: Nothing happens for a window that runs or is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Resume() => clock.Resume();

    /// <summary>Takes the end of the five seconds.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a current end from a stale one.</para>
    /// <para>When to use: For a <see cref="ClockElapsed"/> of this window's slot.</para>
    /// <para>Expected outcome: True for a current end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The event.</param>
    public bool Take(ClockElapsed elapsed) => clock.Take(elapsed);

    /// <summary>Ends the window.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the countdown and forgets the seats.</para>
    /// <para>When to use: When the time elapsed or the clock's turn or beat is over.</para>
    /// <para>Expected outcome: The window is closed and the five seconds are cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        _asked.Clear();
        IsOpen = false;
        clock.Clear();
    }
}
