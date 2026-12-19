namespace AgentWars.Host.Sessions.Clocks;

/// <summary>The lengths of the session's clocks.</summary>
/// <remarks>
/// <para>Purpose: Keeps the fixed values of the turn timer in one place, with the reason for each.</para>
/// <para>When to use: By the clocks of the session.</para>
/// <para>Expected outcome: The turn is the whole time, and a beat and an offer get a quarter of it, between 30 seconds and 2 minutes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ClockLengths
{
    /// <summary>The longest time that the host waits for every player's playback before it starts the turn clock anyway.</summary>
    /// <remarks>
    /// <para>Purpose: A player whose playback is slow, or whose client never says it ended, must not hold the clock for everybody.</para>
    /// <para>When to use: When a turn opens for planning with a timer.</para>
    /// <para>Expected outcome: Sixty seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan PlaybackWait = TimeSpan.FromSeconds(60);

    /// <summary>The time that a seat has to send its draft orders after its clock ran out.</summary>
    /// <remarks>
    /// <para>Purpose: Draft orders live on the player's computer, so the host asks for them and waits a short while. A seat that does not answer commits nothing.</para>
    /// <para>When to use: At zero of a turn clock or a beat clock.</para>
    /// <para>Expected outcome: Five seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan DraftWait = TimeSpan.FromSeconds(5);

    /// <summary>The shortest beat or offer clock.</summary>
    /// <remarks>
    /// <para>Purpose: A quarter of a two-minute turn is too short to read a battle.</para>
    /// <para>When to use: By <see cref="Quarter"/>.</para>
    /// <para>Expected outcome: Thirty seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan LeastQuarter = TimeSpan.FromSeconds(30);

    /// <summary>The longest beat or offer clock.</summary>
    /// <remarks>
    /// <para>Purpose: A quarter of a fifteen-minute turn would let one beat last almost four minutes.</para>
    /// <para>When to use: By <see cref="Quarter"/>.</para>
    /// <para>Expected outcome: Two minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan MostQuarter = TimeSpan.FromMinutes(2);

    /// <summary>Makes the turn clock's length.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the option, in minutes, into a time.</para>
    /// <para>When to use: When a turn clock starts.</para>
    /// <para>Expected outcome: The minutes as a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="minutes">The option.</param>
    public static TimeSpan Turn(int minutes) => TimeSpan.FromMinutes(minutes);

    /// <summary>Makes the length of a beat clock and of an offer clock.</summary>
    /// <remarks>
    /// <para>Purpose: A quarter of the turn time, kept between the least and the most.</para>
    /// <para>When to use: When a beat clock or an offer clock starts.</para>
    /// <para>Expected outcome: 30 seconds for 2 minutes, 45 for 3, 75 for 5, and 2 minutes for 10 and 15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="minutes">The turn timer option.</param>
    public static TimeSpan Quarter(int minutes)
    {
        TimeSpan quarter = Turn(minutes) / 4;
        return quarter < LeastQuarter ? LeastQuarter : quarter > MostQuarter ? MostQuarter : quarter;
    }
}
