using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;

namespace AgentWars.Core.Tests.Statistics;

/// <summary>Tests the history of side statistics.</summary>
/// <remarks>
/// <para>Purpose: Checks that a record replaces the one with its key, that the lists are sorted and that the count adds up.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StatisticsHistoryTests
{
    private static SideStatistics Row(int turn, int seat, int hexes) => new()
    {
        Seat = new SeatId(seat),
        TurnNumber = turn,
        BuiltUnits = new UnitTally(1, 0, 0, 0, 0),
        MercenaryUnits = new UnitTally(0, 0, 0, 0, 0),
        Hexes = hexes,
        ProductionPerTurn = 0,
        StoredPoints = 0,
        Treasury = 0,
        UpkeepPerTurn = 0,
        CostUsd = 0,
        IsOut = false,
    };

    [Fact]
    public void MergeReplacesByKeyAndSortsByTurnThenSeat()
    {
        StatisticsHistory first = StatisticsHistory.Empty.Put(Row(2, 2, 5)).Put(Row(1, 2, 5));
        StatisticsHistory part = StatisticsHistory.Empty.Put(Row(2, 2, 9)).Put(Row(1, 1, 3));

        StatisticsHistory merged = first.Merge(part);

        Assert.Equal([(1, 1), (1, 2), (2, 2)], merged.Sides.Select(row => (row.TurnNumber, row.Seat.Number)));
        Assert.Equal(9, merged.Sides.Single(row => row.TurnNumber == 2).Hexes);
    }

    [Fact]
    public void SortedOrdersTheCapturesByTurnThenTakerThenLoser()
    {
        StatisticsHistory history = new()
        {
            Taken = [new HexesTaken(2, new SeatId(2), new SeatId(1), 1), new HexesTaken(1, new SeatId(3), new SeatId(1), 1), new HexesTaken(1, new SeatId(2), new SeatId(3), 1), new HexesTaken(1, new SeatId(2), new SeatId(1), 1)],
        };

        StatisticsHistory sorted = history.Sorted();

        Assert.Equal([(1, 2, 1), (1, 2, 3), (1, 3, 1), (2, 2, 1)], sorted.Taken.Select(row => (row.TurnNumber, row.By.Number, row.From.Number)));
    }

    [Fact]
    public void CountAddsBothLists()
    {
        Assert.Equal(0, StatisticsHistory.Empty.Count);
        Assert.Equal(3, StatisticsHistory.Empty.Put(Row(1, 1, 1)).Put(Row(1, 2, 1)).Put(new HexesTaken(1, new SeatId(1), new SeatId(2), 1)).Count);
    }
}
