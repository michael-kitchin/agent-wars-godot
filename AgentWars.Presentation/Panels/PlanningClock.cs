using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>How many commanders are planning now, and how long the longest of them has been.</summary>
/// <remarks>
/// <para>Purpose: The clock of the Ready button, "AI: mm:ss (xn)", which counts the commanders' own planning time as the host reports it, and not the time since a view arrived.</para>
/// <para>When to use: Build with <see cref="ForSeats"/> each time the Ready button is redrawn, at least once a second while a commander plans.</para>
/// <para>Expected outcome: A count of zero means that no commander is planning, and then Ready shows no clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Count">How many commanders are planning.</param>
/// <param name="LongestSeconds">The whole seconds of the longest current planning time.</param>
public readonly record struct PlanningClock(int Count, int LongestSeconds)
{
    /// <summary>No commander is planning.</summary>
    /// <remarks>
    /// <para>Purpose: The default of <see cref="ReadyInput.Planning"/>.</para>
    /// <para>When to use: When there is no commander to count.</para>
    /// <para>Expected outcome: A count and a time of 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PlanningClock None => default;

    /// <summary>Counts the planning starts.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the count and the longest time.</para>
    /// <para>When to use: With one entry for each seat: the moment its commander started to plan, or null when it is not planning.</para>
    /// <para>Expected outcome: The number of non-null entries and the whole seconds of the longest elapsed time, never below 0.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null sequence.</para>
    /// </remarks>
    /// <param name="planningSince">When each commander started to plan, or null.</param>
    /// <param name="now">The time now.</param>
    public static PlanningClock Of(IEnumerable<DateTimeOffset?> planningSince, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(planningSince);
        int count = 0;
        int longest = 0;
        foreach (DateTimeOffset since in planningSince.OfType<DateTimeOffset>())
        {
            count++;
            longest = Math.Max(longest, SecondsSince(since, now));
        }

        return new PlanningClock(count, longest);
    }

    /// <summary>Counts the planning commanders of the seats that still have to commit.</summary>
    /// <remarks>
    /// <para>Purpose: Only a seat that plans itself, has not committed and is not knocked out counts, so a start left over from a seat that a player took back is dropped.</para>
    /// <para>When to use: By the client with the readiness of the view on screen.</para>
    /// <para>Expected outcome: The clock of those seats' starts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="seats">The readiness of every seat.</param>
    /// <param name="planningSince">When a seat's commander started to plan, or null.</param>
    /// <param name="now">The time now.</param>
    public static PlanningClock ForSeats(IEnumerable<SeatReadiness> seats, Func<SeatId, DateTimeOffset?> planningSince, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(planningSince);
        return Of(seats.Where(seat => seat.PlansItself && !seat.IsReady && !seat.IsKnockedOut).Select(seat => planningSince(seat.Seat)), now);
    }

    /// <summary>Gives the whole seconds since a moment.</summary>
    /// <remarks>
    /// <para>Purpose: The same truncation for the button and the seat chips.</para>
    /// <para>When to use: For a planning start.</para>
    /// <para>Expected outcome: Whole seconds, and 0 for a moment that is not yet past.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="since">The moment.</param>
    /// <param name="now">The time now.</param>
    public static int SecondsSince(DateTimeOffset since, DateTimeOffset now) => (int)Math.Max(0, (now - since).TotalSeconds);
}
