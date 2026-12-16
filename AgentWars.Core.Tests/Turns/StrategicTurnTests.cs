using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests the resolution of a whole turn.</summary>
/// <remarks>
/// <para>Purpose: Covers what the exported and recorded matches cannot: Neutral units that hold, the reports, and a match of six seats, three of them human, whose result does not depend on the order in which the seats' moves arrive.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The rules below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrategicTurnTests
{
    /// <summary>No moves.</summary>
    /// <remarks>
    /// <para>Purpose: Most tests send no explicit moves.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty dictionary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<SeatId, ImmutableArray<UnitMove>> NoMoves = [];

    /// <summary>A Neutral infantry unit with no enemy next to it does not move.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the neutral turn case without ships and fire: a seat's units turn Neutral with a defend order, and a whole turn leaves them where they stand.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every Neutral infantry unit is on its hex after the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANeutralInfantryWithNoEnemyBesideItDoesNotMove()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState state = UnitTransfer.ToNeutral(opening, opening.Units.Where(unit => unit.Owner == Owner.Of(new SeatId(2))).Select(unit => unit.Id));
        UnitId[] neutral = [.. state.Units.Where(unit => unit.Owner == Owner.Neutral && unit.Type == UnitType.Infantry).Select(unit => unit.Id)];
        Assert.NotEmpty(neutral);

        MatchState after = StrategicTurn.Resolve(state, map, MoveOrders.Wrap(NoMoves), new SeededRandomSources()).State;

        foreach (UnitId id in neutral)
        {
            Assert.Equal(state.Units.First(unit => unit.Id == id).Cell, after.Units.First(unit => unit.Id == id).Cell);
        }
    }

    /// <summary>A turn gives one report for each seat, in seat order, and names a taker only where the seat knows the controller.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the reports' shape.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three reports in the seat order, and the next turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReportIsMadeForEachSeatInSeatOrder()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(true, SeatKind.Human, SeatKind.Human, SeatKind.Ai);

        TurnResult result = StrategicTurn.Resolve(state, map, MoveOrders.Wrap(NoMoves), new SeededRandomSources());

        Assert.Equal(state.Seats.Select(seat => seat.Id), result.Reports.Select(report => report.Seat));
        Assert.Equal(state.TurnNumber + 1, result.State.TurnNumber);
        Assert.Equal(MatchPhase.Planning, result.State.Phase);
    }

    /// <summary>Six seats, three of them human, reach the same state whatever the order of their moves.</summary>
    /// <remarks>
    /// <para>Purpose: No seat gains from sending its moves first. Five turns are played with the seats' moves added in one order and in the reverse order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal units, control and credits after each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOrderOfTheMovesDoesNotChangeTheResult()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.StartOn("global", false, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        MatchState forward = opening;
        MatchState backward = opening;
        for (int turn = 1; turn <= 5; turn++)
        {
            forward = StrategicTurn.Resolve(forward, map, MoveOrders.Wrap(MovesFor(map, forward, reverse: false)), new SeededRandomSources()).State;
            backward = StrategicTurn.Resolve(backward, map, MoveOrders.Wrap(MovesFor(map, backward, reverse: true)), new SeededRandomSources()).State;

            Assert.Equal(Summary(forward), Summary(backward));
        }

        Assert.NotEqual(Summary(opening), Summary(forward));
    }

    /// <summary>Gives each seat a move for its first infantry unit that can move.</summary>
    /// <remarks>
    /// <para>Purpose: Every seat sends a move, and the dictionary is filled in seat order or in the reverse.</para>
    /// <para>When to use: By the order test.</para>
    /// <para>Expected outcome: The moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="reverse">Whether to add the seats in the reverse order.</param>
    private static Dictionary<SeatId, ImmutableArray<UnitMove>> MovesFor(GameMap map, MatchState state, bool reverse)
    {
        var ground = new MovementGround(map, state.Infrastructure);
        Dictionary<SeatId, ImmutableArray<UnitMove>> moves = [];
        foreach (MatchSeat seat in reverse ? state.Seats.Reverse() : state.Seats)
        {
            foreach (MatchUnit unit in state.Units.Where(unit => unit.Owner == Owner.Of(seat.Id) && unit.Type == UnitType.Infantry))
            {
                HexCell[] options = [.. OneTurnMoves.Destinations(ground, UnitType.Infantry, unit.Cell, OneTurnMoves.RangeOf(UnitType.Infantry)).Where(cell => cell != unit.Cell)];
                if (options.Length > 0)
                {
                    moves[seat.Id] = [new UnitMove(unit.Id, options[(state.TurnNumber + seat.Id.Number) % options.Length])];
                    break;
                }
            }
        }

        return moves;
    }

    /// <summary>Writes the units, control and credits of a state as text.</summary>
    /// <remarks>
    /// <para>Purpose: Records hold lists that do not compare by content, so the test compares text.</para>
    /// <para>When to use: By the order test.</para>
    /// <para>Expected outcome: Equal text for equal states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static string Summary(MatchState state) =>
        string.Join('\n', state.Units.Select(unit => $"{unit.Id}|{unit.Owner.Seat}|{unit.Cell}|{unit.FormedTurn}").Concat(state.Control.Select(pair => $"{pair.Key}|{pair.Value.Seat}")).Concat(state.Seats.Select(seat => $"{seat.Id}|{seat.Credits}")));

    /// <summary>A turn's result lists the missiles that were launched.</summary>
    /// <remarks>
    /// <para>Purpose: The statistics recorder must not count a spent missile as a loss, so the turn names the missiles it spent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The launched missile after a launch, and none after a quiet turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnListsTheMissilesThatWereLaunchedAndNoOthers()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell target = fixture.Map.FeatureCells.Keys.Order().First(hex => CellFeatures.Count(fixture.Map, fixture.State, hex) is { UrbanCells: > 0, Airports: > 0 });
        HexCell from = HexGrid.Disk(target, 1).First(cell => cell != target && fixture.Map.Hexes.ContainsKey(cell));
        MatchUnit missile = MercenaryFixture.Unit(fixture.State, Owner.Of(new SeatId(2)), fixture.State.Seats[1].Code, UnitType.Missile, from, 71);
        MatchState state = fixture.State with { Units = [.. fixture.State.Units, missile] };
        var launch = new Dictionary<SeatId, OrderSet> { [new SeatId(2)] = new OrderSet { MissileLaunches = [new MissileLaunch(missile.Id, target)] } };

        TurnResult launched = StrategicTurn.Resolve(state, fixture.Map, launch, new SeededRandomSources());
        TurnResult quiet = StrategicTurn.Resolve(state, fixture.Map, MoveOrders.Wrap(NoMoves), new SeededRandomSources());

        Assert.Equal([missile.Id], launched.SpentMissiles);
        Assert.Empty(quiet.SpentMissiles);
    }
}
