using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Builds small statistics and seats for the charts tests.</summary>
/// <remarks>
/// <para>Purpose: One place for the records that the charts tests need.</para>
/// <para>When to use: By the tests of the charts.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ChartsTestData
{
    /// <summary>Makes one side's record.</summary>
    /// <remarks>
    /// <para>Purpose: A record with a value that depends on the seat and turn, so a chart's series differ.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Hexes equal turn × 10 + seat, and every other number is set from them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="seat">The seat number.</param>
    /// <param name="lost">The units lost, or null.</param>
    public static SideStatistics Row(int turn, int seat, int? lost = 0) => new()
    {
        Seat = new SeatId(seat),
        TurnNumber = turn,
        BuiltUnits = new UnitTally(seat, 1, 2, 3, 4),
        MercenaryUnits = new UnitTally(1, 2, 3, 4, 0),
        Hexes = turn * 10 + seat,
        ProductionPerTurn = seat,
        StoredPoints = turn,
        Treasury = 100 * seat,
        UpkeepPerTurn = 1,
        UnitsLost = lost,
        CostUsd = seat * 0.5,
        IsOut = false,
    };

    /// <summary>Makes the seats of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The seats in side order.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: One seat for each character of the code: H for a human and A for an AI.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The code, such as HAA.</param>
    public static ImmutableArray<ChartSeat> Seats(string kinds) =>
        [.. kinds.Select((kind, index) => new ChartSeat(new SeatId(index + 1), kind == 'A', "Side " + (index + 1), new SideCode(kind == 'A' ? SeatKind.Ai : SeatKind.Human, index + 1), null))];
}
