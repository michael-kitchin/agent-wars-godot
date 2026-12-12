using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.State;

/// <summary>Builds the stub game's starting state. A stand-in for the real scenario.</summary>
/// <remarks>
/// <para>Purpose: Gives the host loop a small game to run, with no reference rules.</para>
/// <para>When to use: Once per match, when the session is created.</para>
/// <para>Expected outcome: A line of six cells per seat, with three units per seat. It scales to the seat ceiling: six seats make a 36-cell line with 18 units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StubScenario
{
    /// <summary>How many cells each seat adds to the line.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves three empty cells between neighboring seats, so nobody starts in sight of anybody else.</para>
    /// <para>When to use: When placing units and sizing the line.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int CellsPerSeat = 6;

    /// <summary>How many units each seat starts with.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each seat more than one unit to move and to see from.</para>
    /// <para>When to use: When placing units.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int UnitsPerSeat = 3;

    /// <summary>Makes turn 1 for the given seats.</summary>
    /// <remarks>
    /// <para>Purpose: Seat index <c>i</c> starts with units on cells <c>6i + 1</c> to <c>6i + 3</c>, named like <c>seat2-unit1</c>.</para>
    /// <para>When to use: When a match is set up.</para>
    /// <para>Expected outcome: A state with no roll yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match.</param>
    public static GameState CreateInitialState(SeatList seats)
    {
        GameLog.Debug("Creating the starting state for {0} seats", seats.Seats.Length);
        ImmutableArray<GameUnit> units = [.. seats.Seats.SelectMany((seat, index) =>
            Enumerable.Range(1, UnitsPerSeat).Select(unit => new GameUnit(
                string.Create(CultureInfo.InvariantCulture, $"{seat.Id}-unit{unit}"), seat.Id, (CellsPerSeat * index) + unit)))];
        return new GameState(1, CellsPerSeat * seats.Seats.Length, units, null);
    }
}
