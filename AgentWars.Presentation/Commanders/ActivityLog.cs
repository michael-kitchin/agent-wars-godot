using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>The AI activity log of one match.</summary>
/// <remarks>
/// <para>Purpose: Keeps the commanders' lines in the order they were written, and says which ones a filter shows. The reference never removes a line during a match. The port keeps the newest 10,000, so that a long match of six models cannot slow the client.</para>
/// <para>When to use: One for each match. A new match starts from <see cref="Empty"/>.</para>
/// <para>Expected outcome: An immutable value. <see cref="Dropped"/> counts the lines that fell off the front, so a view can tell which of its lines are gone.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ActivityLog
{
    /// <summary>How many lines the log keeps.</summary>
    public const int Limit = 10_000;

    /// <summary>A log with no line.</summary>
    public static ActivityLog Empty { get; } = new();

    /// <summary>The lines, oldest first.</summary>
    public ImmutableList<ActivityLine> Lines { get; init; } = [];

    /// <summary>How many lines were dropped from the front.</summary>
    public int Dropped { get; init; }

    /// <summary>Adds a line at the end.</summary>
    /// <remarks>
    /// <para>Purpose: A new line never replaces an older one, until the limit is passed.</para>
    /// <para>When to use: When the host reports a line, a stop, or the client copies a turn summary.</para>
    /// <para>Expected outcome: A log with the line last, and with the oldest one gone when it was full.</para>
    /// <para>Exceptions: An argument null exception when the line is null.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <returns>The new log.</returns>
    public ActivityLog Add(ActivityLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        ImmutableList<ActivityLine> next = Lines.Add(line);
        return next.Count > Limit ? new ActivityLog { Lines = next.RemoveAt(0), Dropped = Dropped + 1 } : new ActivityLog { Lines = next, Dropped = Dropped };
    }

    /// <summary>Gives the lines that a filter shows.</summary>
    /// <remarks>
    /// <para>Purpose: "All commanders" shows every line. A seat shows its own, and lines with no seat stay hidden.</para>
    /// <para>When to use: When the log is drawn again.</para>
    /// <para>Expected outcome: The lines in their order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat chosen, or null for all.</param>
    /// <returns>The lines.</returns>
    public IEnumerable<ActivityLine> Shown(SeatId? seat) => seat is null ? Lines : Lines.Where(line => line.Seat == seat);
}
