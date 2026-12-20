using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that a hosted match records the side statistics.</summary>
/// <remarks>
/// <para>Purpose: Checks the opening record, the record after a resolution, the model cost, the match made from a state that has statistics, and the two cases that the comparison with the last record decides.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class StatisticsRecordingTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1, whose unit the loss case takes away.</para>
    /// <para>When to use: By the loss case.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Opens a hosted match with one human and two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: The match of every case, with a fixed seed.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: A new match on its first turn with its opening records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HostedMatch Open() => new(maps.Map, SessionTestHarness.SeatsFor("HAA"), 7, new SeededRandomSources());

    /// <summary>Gives every seat an empty set of orders.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a turn resolve with nothing changed by the players.</para>
    /// <para>When to use: When a case resolves a turn.</para>
    /// <para>Expected outcome: One empty order set per seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    private static Dictionary<SeatId, OrderSet> Idle(HostedMatch match) => match.State.Seats.ToDictionary(seat => seat.Id, _ => OrderSet.Empty);

    /// <summary>A new match has its opening records.</summary>
    /// <remarks>
    /// <para>Purpose: The charts' first column needs turn 1 for every seat and the opening postures.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Turn-1 statistics for each seat, null losses, and turn-0 postures for the AI seats only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewMatchHasTurnOneStatisticsAndTurnZeroPostures()
    {
        HostedMatch match = Open();

        Assert.Equal([(1, 1), (1, 2), (1, 3)], match.State.Statistics.Sides.Select(row => (row.TurnNumber, row.Seat.Number)));
        Assert.All(match.State.Statistics.Sides, row => Assert.Null(row.UnitsLost));
        Assert.Equal([(0, 2), (0, 3)], match.State.Relations.Postures.Select(entry => (entry.TurnNumber, entry.Seat.Number)));
    }

    /// <summary>A resolved turn records the next frame.</summary>
    /// <remarks>
    /// <para>Purpose: Statistics are keyed by the frame they describe, so turn 1's resolution records turn 2.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A turn-2 record for each seat, with a loss count of 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AResolvedTurnRecordsTurnTwoForEverySeat()
    {
        HostedMatch match = Open();

        match.Resolve(Idle(match));

        SideStatistics[] second = [.. match.State.Statistics.Sides.Where(row => row.TurnNumber == 2)];
        Assert.Equal([1, 2, 3], second.Select(row => row.Seat.Number));
        Assert.All(second, row => Assert.Equal(0, row.UnitsLost));
    }

    /// <summary>The cost is the board's at the time of the resolution.</summary>
    /// <remarks>
    /// <para>Purpose: The cost chart follows what the models have spent.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn-2 cost of a seat is what the hook gave then, and the opening cost is 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatsCostIsReadWhenTheTurnResolves()
    {
        HostedMatch match = Open();
        match.CostOf = seat => seat.Number * 0.5;

        match.Resolve(Idle(match));

        Assert.Equal([0.5, 1.0, 1.5], match.State.Statistics.Sides.Where(row => row.TurnNumber == 2).Select(row => row.CostUsd));
        Assert.All(match.State.Statistics.Sides.Where(row => row.TurnNumber == 1), row => Assert.Equal(0, row.CostUsd));
    }

    /// <summary>A match made from a state that has statistics records no second opening.</summary>
    /// <remarks>
    /// <para>Purpose: A state that was read back has no remembered earlier state, so the first records have unknown losses, as the reference has after a load.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The statistics are unchanged by the constructor, and the first resolution records null losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMatchMadeFromAStateWithStatisticsRecordsNoSecondOpening()
    {
        MatchState started = Open().State;
        var match = new HostedMatch(maps.Map, started, new SeededRandomSources());

        Assert.Equal(started.Statistics, match.State.Statistics);
        match.Resolve(Idle(match));

        Assert.All(match.State.Statistics.Sides.Where(row => row.TurnNumber == 2), row => Assert.Null(row.UnitsLost));
    }

    /// <summary>A mercenary dismissed during planning is a loss.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison is with the last record and not with the start of the resolution, as in the reference.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One loss for the seat that held it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMercenaryDismissedDuringPlanningIsOneLoss()
    {
        MatchState opening = Open().State with { Statistics = StatisticsHistory.Empty };
        MatchUnit home = opening.Units.First(unit => unit.Owner == Owner.Of(One));
        // The mercenary stands alone on the land hex that is farthest from every other unit, so that only the dismissal can take it from its seat.
        HexCell remote = maps.Map.Hexes.Values
            .Where(hex => hex.Terrain != AgentWars.Core.Terrain.TerrainKind.Water)
            .Select(hex => hex.Cell)
            .MaxBy(cell => opening.Units.Min(unit => HexRange.Distance(cell, unit.Cell) ?? 0));
        Assert.True(opening.Units.All(unit => (HexRange.Distance(remote, unit.Cell) ?? 0) > maps.Map.Profile.Rules.MissileRangeHexes), "No other unit may be able to reach or shoot at the hired unit.");
        var hired = new MatchUnit(new UnitId(opening.Seats[0].Code, UnitType.Infantry, 91), home.Owner, remote, home.Origin, 91) { IsMercenary = true };
        var match = new HostedMatch(maps.Map, opening with { Units = [.. opening.Units, hired] }, new SeededRandomSources());

        match.ChangeOptions(state => UnitTransfer.ToNeutral(state, [hired.Id]));
        match.Resolve(Idle(match));

        Assert.Equal(1, match.State.Statistics.Sides.Single(row => row.TurnNumber == 2 && row.Seat == One).UnitsLost);
    }

    /// <summary>A launched missile is no loss.</summary>
    /// <remarks>
    /// <para>Purpose: A launch deletes the missile, and the loss count must not include it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A loss count of 0 for the seat that launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchedMissileIsNotALoss()
    {
        MatchState opening = Open().State with { Statistics = StatisticsHistory.Empty };
        MatchSeat mine = opening.Seats[0];
        MatchUnit home = opening.Units.First(unit => unit.Owner == Owner.Of(mine.Id));
        var missile = new MatchUnit(new UnitId(mine.Code, UnitType.Missile, 90), home.Owner, home.Cell, home.Origin, 90);
        var match = new HostedMatch(maps.Map, opening with { Units = [.. opening.Units, missile] }, new SeededRandomSources());
        HexCell target = HexGrid.Disk(home.Cell, maps.Map.Profile.Rules.MissileRangeHexes)
            .First(cell => maps.Map.Hexes.ContainsKey(cell) && match.FindOrderProblem(mine.Id, OrderSet.Empty with { MissileLaunches = [new MissileLaunch(missile.Id, cell)] }) is null);
        Dictionary<SeatId, OrderSet> orders = Idle(match);
        orders[mine.Id] = OrderSet.Empty with { MissileLaunches = [new MissileLaunch(missile.Id, target)] };

        match.Resolve(orders);

        Assert.DoesNotContain(match.State.Units, unit => unit.Id == missile.Id);
        Assert.Equal(0, match.State.Statistics.Sides.Single(row => row.TurnNumber == 2 && row.Seat == mine.Id).UnitsLost);
    }
}
