using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Seats;

/// <summary>A neutral seat identifier, <c>seat1</c> to <c>seat6</c>.</summary>
/// <remarks>
/// <para>Purpose: Names a seat without saying whether it is human or AI, so no seat is special.</para>
/// <para>When to use: Wherever code refers to a seat. Parse text from a client with <see cref="TryParse"/>.</para>
/// <para>Expected outcome: A value that compares by its number and prints as <c>seat1</c> and so on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct SeatId : IComparable<SeatId>
{
    /// <summary>The largest seat number, which is also the largest seat count.</summary>
    /// <remarks>
    /// <para>Purpose: Follows <see cref="SeatList.MaxSeats"/>, so the two limits cannot drift apart.</para>
    /// <para>When to use: Checked by the constructor and by <see cref="TryParse"/>.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxNumber = SeatList.MaxSeats;

    /// <summary>Makes the ID for a seat number.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every ID inside the range the port supports.</para>
    /// <para>When to use: When building a seat list or a test fixture.</para>
    /// <para>Expected outcome: An ID whose <see cref="Number"/> is the argument.</para>
    /// </remarks>
    /// <param name="number">The seat number, from 1 to 6.</param>
    /// <exception cref="ArgumentOutOfRangeException">The number is below 1 or above 6.</exception>
    public SeatId(int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, MaxNumber);
        Number = number;
    }

    /// <summary>The seat's number, from 1 to 6.</summary>
    /// <remarks>
    /// <para>Purpose: Orders seats and numbers their units.</para>
    /// <para>When to use: When sorting by seat or building names.</para>
    /// <para>Expected outcome: The number given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Number { get; }

    /// <summary>Parses exactly <c>seat1</c> to <c>seat6</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Turns untrusted text into an ID without throwing.</para>
    /// <para>When to use: When decoding a message or a command line.</para>
    /// <para>Expected outcome: The ID, or null for null, other case, spaces or any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to parse.</param>
    public static SeatId? TryParse(string? text)
    {
        GameLog.Trace("Parsing a seat ID of {0} characters", text?.Length);
        for (int number = 1; number <= MaxNumber; number++)
        {
            var candidate = new SeatId(number);
            if (string.Equals(text, candidate.ToString(), StringComparison.Ordinal))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Prints the ID as <c>seat1</c> and so on.</summary>
    /// <returns>The text form that <see cref="TryParse"/> accepts.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"seat{Number}");

    /// <summary>Compares two seats by their numbers.</summary>
    /// <remarks>
    /// <para>Purpose: Lets seats be kept in sorted sets, such as the humans who have fought a battle this turn.</para>
    /// <para>When to use: Through <see cref="IComparable{T}"/>, such as in a sorted set.</para>
    /// <para>Expected outcome: A negative number when this seat comes first, zero when equal, and a positive number otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other seat.</param>
    public int CompareTo(SeatId other) => Number.CompareTo(other.Number);

    /// <summary>Tells whether a seat comes before another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that goes with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When two seats are ordered by their numbers.</para>
    /// <para>Expected outcome: The result of comparing the numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first seat.</param>
    /// <param name="right">The second seat.</param>
    public static bool operator <(SeatId left, SeatId right) => left.CompareTo(right) < 0;

    /// <summary>Tells whether a seat comes before or is another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that goes with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When two seats are ordered by their numbers.</para>
    /// <para>Expected outcome: The result of comparing the numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first seat.</param>
    /// <param name="right">The second seat.</param>
    public static bool operator <=(SeatId left, SeatId right) => left.CompareTo(right) <= 0;

    /// <summary>Tells whether a seat comes after another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that goes with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When two seats are ordered by their numbers.</para>
    /// <para>Expected outcome: The result of comparing the numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first seat.</param>
    /// <param name="right">The second seat.</param>
    public static bool operator >(SeatId left, SeatId right) => left.CompareTo(right) > 0;

    /// <summary>Tells whether a seat comes after or is another.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison operator that goes with <see cref="IComparable{T}"/>.</para>
    /// <para>When to use: When two seats are ordered by their numbers.</para>
    /// <para>Expected outcome: The result of comparing the numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first seat.</param>
    /// <param name="right">The second seat.</param>
    public static bool operator >=(SeatId left, SeatId right) => left.CompareTo(right) >= 0;
}
