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
    /// <summary>The human seat, which loses units and hexes in the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1 of the fixture's match.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>The first AI seat, which takes seat 1's units and hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 2 of the fixture's match.</para>
    /// <para>When to use: By the loss and capture cases.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Two = new(2);

    /// <summary>An empty set of spent missiles.</summary>
    /// <remarks>
    /// <para>Purpose: Most steps launch no missile, so no destroyed missile is excused.</para>
    /// <para>When to use: As the default of <see cref="Resolve"/>, and in a step built by hand.</para>
    /// <para>Expected outcome: An empty set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlySet<UnitId> NoMissiles = new HashSet<UnitId>();

    /// <summary>Opens a match with one human and two AI sides, without fog.</summary>
    /// <remarks>
    /// <para>Purpose: The state of every case, on its first turn.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The map and its opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State) Start() => MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

    /// <summary>Records one resolved step for turn 2 into an empty history.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each case vary only the states, the spent missiles and the cost.</para>
    /// <para>When to use: By the cases that record a resolution.</para>
    /// <para>Expected outcome: The history with one row per seat for turn 2 and the hexes taken in the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="previous">The state before the step, or null for none recorded.</param>
    /// <param name="after">The state after the step.</param>
    /// <param name="spent">The missiles spent in the step, or null for none.</param>
    /// <param name="cost">The model cost of each seat, or null for zero.</param>
    private static StatisticsHistory Resolve(GameMap map, MatchState? previous, MatchState after, IReadOnlySet<UnitId>? spent = null, Func<SeatId, double>? cost = null) =>
        StatisticsRecorder.Resolved(StatisticsHistory.Empty, map, new StatisticsStep(previous, 2, after, spent ?? NoMissiles, cost ?? (_ => 0)));

    /// <summary>Reads the units one seat lost in a history.</summary>
    /// <remarks>
    /// <para>Purpose: The loss cases compare one number per seat.</para>
    /// <para>When to use: After <see cref="Resolve"/>, when the losses are known.</para>
    /// <para>Expected outcome: The seat's units lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="history">The recorded history.</param>
    /// <param name="seat">The seat.</param>
    private static int LostBy(StatisticsHistory history, SeatId seat) => history.Sides.Single(row => row.Seat == seat).UnitsLost!.Value;

    /// <summary>The opening record is keyed by the state's turn, with no losses and no cost.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing can be lost before the first turn resolves, so the chart shows a gap and not a zero.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three rows for turn 1, each with null losses and zero cost, and no hexes taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpeningTurnIsTheStatesTurnWithNullLossesAndNoCost()
    {
        (GameMap map, MatchState state) = Start();

        StatisticsHistory history = StatisticsRecorder.Opened(StatisticsHistory.Empty, map, state);

        Assert.Equal(3, history.Sides.Length);
        Assert.All(history.Sides, row => Assert.Equal((1, null, 0.0), (row.TurnNumber, row.UnitsLost, row.CostUsd)));
        Assert.Empty(history.Taken);
    }

    /// <summary>A resolution is keyed by the step's turn.</summary>
    /// <remarks>
    /// <para>Purpose: The host names the turn that resolved, which the state no longer holds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every row is for turn 2, with zero losses for an unchanged state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AResolutionRecordsTheTurnTheStepNames()
    {
        (GameMap map, MatchState state) = Start();

        StatisticsHistory history = Resolve(map, state, state);

        Assert.All(history.Sides, row => Assert.Equal(2, row.TurnNumber));
        Assert.All(history.Sides, row => Assert.Equal(0, row.UnitsLost));
    }

    /// <summary>A destroyed unit and a captured unit are each one loss to their old owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts a unit as lost whenever its owner no longer holds it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two losses for seat 1 and none for seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A mercenary handed to Neutral is one loss to its owner.</summary>
    /// <remarks>
    /// <para>Purpose: A dismissed mercenary leaves the side as a lost unit does.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One loss for seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>With no previous state there are no losses and no captures to record.</summary>
    /// <remarks>
    /// <para>Purpose: When the state of the last record is not known, nothing can be compared, so the chart shows gaps and not made-up numbers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null losses for every row and no hexes taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNoPreviousStateTheLossesAreNullAndNoCaptureIsRecorded()
    {
        (GameMap map, MatchState state) = Start();
        HexCell cell = state.Control.First(pair => pair.Value == Owner.Of(One)).Key;

        StatisticsHistory history = Resolve(map, null, state with { Control = state.Control.SetItem(cell, Owner.Of(Two)) });

        Assert.All(history.Sides, row => Assert.Null(row.UnitsLost));
        Assert.Empty(history.Taken);
    }

    /// <summary>A launched missile is not a loss, and a missile destroyed otherwise is.</summary>
    /// <remarks>
    /// <para>Purpose: A missile is used up when it fires, as the reference counts it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One loss for seat 1 from the two missiles that left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Hexes taken count only changes from one seat to another.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that falls to Neutral was not taken by any side.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One capture of two hexes by seat 2 from seat 1 at turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Recording one step twice gives the same history.</summary>
    /// <remarks>
    /// <para>Purpose: The host may record a step again, and a record replaces the one with its key.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same rows and captures after the second record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>The model cost is read for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: The model cost chart shows each side's spend so far.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each row's cost is the one its seat was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCostIsReadForEachSeat()
    {
        (GameMap map, MatchState state) = Start();

        StatisticsHistory history = Resolve(map, state, state, cost: seat => seat.Number * 0.25);

        Assert.Equal([0.25, 0.5, 0.75], history.Sides.Select(row => row.CostUsd));
    }
}
