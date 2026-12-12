using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Seats;

/// <summary>The seats of one match, in seat order.</summary>
/// <remarks>
/// <para>Purpose: The one place that says who sits in the match. Adding a seat means adding an entry here and nothing else.</para>
/// <para>When to use: Build it once with <see cref="Create"/> and pass it to the scenario and the host.</para>
/// <para>Expected outcome: An immutable list of two to six seats numbered from 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatList
{
    /// <summary>The fewest seats a match may have.</summary>
    /// <remarks>
    /// <para>Purpose: A match needs an opponent.</para>
    /// <para>When to use: Wherever a seat count is checked, such as the command line.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinSeats = 2;

    /// <summary>The most seats a match may have.</summary>
    /// <remarks>
    /// <para>Purpose: The ceiling for every map. Each map sets its own maximum number of sides, which is map data, and may be lower.</para>
    /// <para>When to use: Wherever a seat count or a seat number is checked.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxSeats = 6;

    /// <summary>Stores the seats made by <see cref="Create"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Is private so that no list skips the count check in <see cref="Create"/>.</para>
    /// <para>When to use: From <see cref="Create"/>, after the count is checked.</para>
    /// <para>Expected outcome: A list holding the given seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats, in order.</param>
    private SeatList(ImmutableArray<Seat> seats) => Seats = seats;

    /// <summary>All seats, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets code loop over every seat.</para>
    /// <para>When to use: Whenever a rule applies to all seats.</para>
    /// <para>Expected outcome: Two to six seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<Seat> Seats { get; }

    /// <summary>Makes a seat list from the kinds in order.</summary>
    /// <remarks>
    /// <para>Purpose: Numbers seats from 1 and gives them nicknames such as <c>Player 1</c>.</para>
    /// <para>When to use: At match setup.</para>
    /// <para>Expected outcome: One seat for each kind given.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each seat, in seat order.</param>
    /// <exception cref="ArgumentException">There are fewer than two or more than six seats.</exception>
    public static SeatList Create(params IEnumerable<SeatKind> kinds)
    {
        ImmutableArray<SeatKind> list = [.. kinds];
        GameLog.Debug("Creating a seat list of {0} seats", list.Length);
        if (list.Length is < MinSeats or > MaxSeats)
        {
            throw new ArgumentException($"A match needs {MinSeats} to {MaxSeats} seats, not {list.Length}.", nameof(kinds));
        }

        return new SeatList([.. list.Select((kind, index) =>
            new Seat(new SeatId(index + 1), kind, string.Create(CultureInfo.InvariantCulture, $"Player {index + 1}")))]);
    }

    /// <summary>Finds a seat by ID.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether an ID names a seat in this match.</para>
    /// <para>When to use: When checking a seat claimed by a client.</para>
    /// <para>Expected outcome: The seat, or null when the match has no such seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The seat ID to look for.</param>
    public Seat? Find(SeatId id)
    {
        GameLog.Trace("Finding {0}", id);
        return Seats.FirstOrDefault(seat => seat.Id == id);
    }
}
