using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Statistics;

/// <summary>Tests the recorder of the side statistics.</summary>
/// <remarks>
/// <para>Purpose: Checks the opening record, the turn keys, the losses and the captures, and that recording twice changes nothing.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StatisticsRecorderTests
{
    private static readonly SeatId One = new(1);

    private static readonly SeatId Two = new(2);

    private static readonly IReadOnlySet<UnitId> NoMissiles = new HashSet<UnitId>();

    private static (GameMap Map, MatchState State) Start() => MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

    private static StatisticsHistory Resolve(GameMap map, MatchState? previous, MatchState after, IReadOnlySet<UnitId>? spent = null, Func<SeatId, double>? cost = null) =>
        StatisticsRecorder.Resolved(StatisticsHistory.Empty, map, new StatisticsStep(previous, 2, after, spent ?? NoMissiles, cost ?? (_ => 0)));

    private static int LostBy(StatisticsHistory history, SeatId seat) => history.Sides.Single(row => row.Seat == seat).UnitsLost!.Value;

    [Fact]
    public void TheOpeningTurnIsTheStatesTurnWithNullLossesAndNoCost()
    {
        (GameMap map, MatchState state) = Start();

        StatisticsHistory history = StatisticsRecorder.Opened(StatisticsHistory.Empty, map, state);

        Assert.Equal(3, history.Sides.Length);
        Assert.All(history.Sides, row => Assert.Equal((1, null, 0.0), (row.TurnNumber, row.UnitsLost, row.CostUsd)));
        Assert.Empty(history.Taken);
    }

    [Fact]
    public void AResolutionRecordsTheTurnTheStepNames()
    {
        (GameMap map, MatchState state) = Start();

        StatisticsHistory history = Resolve(map, state, state);

        Assert.All(history.Sides, row => Assert.Equal(2, row.TurnNumber));
        Assert.All(history.Sides, row => Assert.Equal(0, row.UnitsLost));
    }

    [Fact]
    public void ADestroyedUnitAndAUnitThatChangedOwnerAreEachOneLossToTheOldOwner()
    {
        (GameMap map, MatchState before) = Start();
        MatchUnit[] mine = [.. before.Units.Where(unit => unit.Owner.Seat == One).Take(2)];
        MatchState after = before with
        {
            Units = [.. before.Units.Where(unit => unit.Id != mine[0].Id).Select(unit => unit.Id == mine[1].Id ? unit with { Owner = Owner.Of(Two) } : unit)],
        };

        StatisticsHistory history = Resolve(map, before, after);

        Assert.Equal(2, LostBy(history, One));
        Assert.Equal(0, LostBy(history, Two));
    }

    [Fact]
    public void AMercenaryDismissedAfterThePreviousRecordIsOneLoss()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell cell = MercenaryFixture.OpenHex(map, opening);
        MatchUnit hired = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Infantry, cell, 80, mercenary: true);
        MatchState previous = opening with { Units = [.. opening.Units, hired] };
        MatchState dismissed = UnitTransfer.ToNeutral(previous, [hired.Id]);

        StatisticsHistory history = Resolve(map, previous, dismissed);

        Assert.Equal(1, LostBy(history, One));
    }

    [Fact]
    public void WithNoPreviousStateTheLossesAreNullAndNoCaptureIsRecorded()
    {
        (GameMap map, MatchState state) = Start();
        HexCell cell = state.Control.First(pair => pair.Value == Owner.Of(One)).Key;

        StatisticsHistory history = Resolve(map, null, state with { Control = state.Control.SetItem(cell, Owner.Of(Two)) });

        Assert.All(history.Sides, row => Assert.Null(row.UnitsLost));
        Assert.Empty(history.Taken);
    }

    [Fact]
    public void ASpentMissileIsNoLossButAMissileDestroyedAnotherWayIs()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell cell = MercenaryFixture.OpenHex(map, opening);
        MatchUnit spent = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Missile, cell, 80);
        MatchUnit shot = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Missile, cell, 81);
        MatchState before = opening with { Units = [.. opening.Units, spent, shot] };
        MatchState after = before with { Units = [.. before.Units.Where(unit => unit.Id != spent.Id && unit.Id != shot.Id)] };

        StatisticsHistory history = Resolve(map, before, after, new HashSet<UnitId> { spent.Id });

        Assert.Equal(1, LostBy(history, One));
    }

    [Fact]
    public void HexesTakenCountSeatToSeatChangesOnly()
    {
        (GameMap map, MatchState before) = Start();
        HexCell[] mine = [.. before.Control.Where(pair => pair.Value == Owner.Of(One)).Select(pair => pair.Key).Take(3)];
        MatchState after = before with
        {
            Control = before.Control.SetItem(mine[0], Owner.Of(Two)).SetItem(mine[1], Owner.Of(Two)).SetItem(mine[2], Owner.Neutral),
        };

        StatisticsHistory history = Resolve(map, before, after);

        HexesTaken taken = Assert.Single(history.Taken);
        Assert.Equal(new HexesTaken(2, Two, One, 2), taken);
    }

    [Fact]
    public void RecordingTheSameStepTwiceChangesNothing()
    {
        (GameMap map, MatchState before) = Start();
        MatchState after = before with { Control = before.Control.SetItem(before.Control.First(pair => pair.Value == Owner.Of(One)).Key, Owner.Of(Two)) };
        var step = new StatisticsStep(before, 2, after, NoMissiles, _ => 0);

        StatisticsHistory once = StatisticsRecorder.Resolved(StatisticsHistory.Empty, map, step);
        StatisticsHistory twice = StatisticsRecorder.Resolved(once, map, step);

        Assert.Equal(once.Sides, twice.Sides);
        Assert.Equal(once.Taken, twice.Taken);
    }

    [Fact]
    public void TheCostIsReadForEachSeat()
    {
        (GameMap map, MatchState state) = Start();

        StatisticsHistory history = Resolve(map, state, state, cost: seat => seat.Number * 0.25);

        Assert.Equal([0.25, 0.5, 0.75], history.Sides.Select(row => row.CostUsd));
    }
}
