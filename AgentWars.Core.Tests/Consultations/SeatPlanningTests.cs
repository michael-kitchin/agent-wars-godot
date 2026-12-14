using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Covers taking a seat's part out of a state and putting it back.</summary>
/// <remarks>
/// <para>Purpose: Proves that a consultation's result can be applied to a live state that other seats edited meanwhile, and that it changes nothing another seat owns.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatPlanningTests
{
    private static (GameMap Map, MatchState State, SeatId Seat, SeatId Other) Europe()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return (map, start, start.Seats[0].Id, start.Seats[1].Id);
    }

    private static void SameOwnPart(MatchState expected, MatchState got, SeatId seat)
    {
        MatchSeat left = expected.Seats.First(candidate => candidate.Id == seat);
        MatchSeat right = got.Seats.First(candidate => candidate.Id == seat);
        Assert.Equal(left.Memory, right.Memory);
        Assert.Equal(left.Credits, right.Credits);
        Assert.Equal(left.NextHireNumber, right.NextHireNumber);
        Assert.Equal(left.HireOrders, right.HireOrders);
        Assert.Equal(left.PausedQueues, right.PausedQueues);
        Assert.Equal(expected.Units, got.Units);
        Assert.Equal(expected.StandingOrders.OrderBy(pair => pair.Key), got.StandingOrders.OrderBy(pair => pair.Key));
        Assert.Equal(expected.Production.OrderBy(pair => pair.Key), got.Production.OrderBy(pair => pair.Key));
    }

    [Fact]
    public void TakingThePartOutAndPuttingItBackChangesNothing()
    {
        (GameMap map, MatchState state, SeatId seat, SeatId _) = Europe();

        MatchState back = SeatPlanning.Of(state, state, seat).PutInto(map, state);

        SameOwnPart(state, back, seat);
        foreach (MatchSeat other in state.Seats.Where(candidate => candidate.Id != seat))
        {
            Assert.Same(other, back.Seats.First(candidate => candidate.Id == other.Id));
        }
    }

    [Fact]
    public void TheCommandersChangesLandInTheLiveStateAndTheOtherSeatsEditsSurvive()
    {
        (GameMap map, MatchState start, SeatId seat, SeatId other) = Europe();
        HexCell home = start.Control.First(pair => pair.Value == Owner.Of(seat)).Key;
        MatchState worked = start.WithSeat(seat, own => own with { Credits = own.Credits + 7, NextHireNumber = 5, PausedQueues = [home], Memory = own.Memory with { LastConsultationTurn = 4 } });
        worked = worked.WithProduction(home, new HexProduction([], 3, null));
        MatchState live = start.WithSeat(other, own => own with { Credits = own.Credits + 100, Memory = own.Memory with { LastConsultationTurn = 9 } });
        HexCell foreign = start.Control.First(pair => pair.Value == Owner.Of(other)).Key;
        live = live.WithProduction(foreign, new HexProduction([], 11, null));

        MatchState result = SeatPlanning.Of(start, worked, seat).PutInto(map, live);

        MatchSeat own = result.Seats.First(candidate => candidate.Id == seat);
        Assert.Equal(start.Seats.First(candidate => candidate.Id == seat).Credits + 7, own.Credits);
        Assert.Equal(5, own.NextHireNumber);
        Assert.Equal(4, own.Memory.LastConsultationTurn);
        Assert.Contains(home, own.PausedQueues);
        Assert.Equal(3, result.Production[home].StoredPoints);
        MatchSeat theirs = result.Seats.First(candidate => candidate.Id == other);
        Assert.Equal(live.Seats.First(candidate => candidate.Id == other).Credits, theirs.Credits);
        Assert.Equal(9, theirs.Memory.LastConsultationTurn);
        Assert.Equal(11, result.Production[foreign].StoredPoints);
    }

    [Fact]
    public void AnOrderForAUnitThatIsNoLongerOwnedIsNotPutBack()
    {
        (GameMap map, MatchState start, SeatId seat, SeatId _) = Europe();
        MatchUnit unit = start.Units.First(candidate => candidate.Owner == Owner.Of(seat));
        StandingOrder order = start.StandingOrders.Values.FirstOrDefault(candidate => candidate.Unit == unit.Id) ?? new StandingOrder
        {
            Unit = unit.Id,
            Owner = unit.Owner,
            Type = StandingOrderType.Defend,
            Status = StandingOrderStatus.Holding,
            Origin = unit.Cell,
            CreatedTurn = 1,
            Target = unit.Cell,
            TargetUnit = null,
            MaxDistance = null,
            AvoidsEnemies = false,
            Waypoints = [],
            WaypointIndex = 0,
            TurnEnds = [],
            TurnsRemaining = 0,
            NextMove = null,
        };
        MatchState worked = start with { StandingOrders = start.StandingOrders.SetItem(unit.Id, order) };
        MatchState live = start with { Units = [.. start.Units.Where(candidate => candidate.Id != unit.Id)], StandingOrders = start.StandingOrders.Remove(unit.Id) };

        MatchState result = SeatPlanning.Of(start, worked, seat).PutInto(map, live);

        Assert.False(result.StandingOrders.ContainsKey(unit.Id));
    }

    [Fact]
    public void ADismissalIsRepeatedOnTheLiveStateThroughTheRule()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        SeatId seat = state.Seats[1].Id;
        MatchSeat own = state.Seats[1];
        MatchUnit hired = MercenaryFixture.Unit(state, Owner.Of(seat), own.Code, UnitType.Infantry, MercenaryFixture.OpenHex(map, state), 90, mercenary: true);
        MatchState start = state with { Units = state.Units.Add(hired) };
        DismissResult dismissed = Dismissal.Dismiss(map, start, seat, hired.Id);
        Assert.Null(dismissed.Refusal);
        SeatPlanning planning = SeatPlanning.Of(start, dismissed.State, seat);

        MatchState result = planning.PutInto(map, start);

        Assert.Equal(hired.Id, Assert.Single(planning.Dismissed));
        Assert.Null(result.Units.First(unit => unit.Id == hired.Id).Owner.Seat);
        Assert.Equal(dismissed.State.Units.First(unit => unit.Id == hired.Id).Owner, result.Units.First(unit => unit.Id == hired.Id).Owner);
    }

    [Fact]
    public void ADismissalThatTheLiveStateNowRefusesIsDropped()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        SeatId seat = state.Seats[1].Id;
        MatchUnit hired = MercenaryFixture.Unit(state, Owner.Of(seat), state.Seats[1].Code, UnitType.Infantry, MercenaryFixture.OpenHex(map, state), 90, mercenary: true);
        MatchState start = state with { Units = state.Units.Add(hired) };
        SeatPlanning planning = SeatPlanning.Of(start, Dismissal.Dismiss(map, start, seat, hired.Id).State, seat);
        MatchState live = start with { Phase = MatchPhase.Resolving };

        MatchState result = planning.PutInto(map, live);

        Assert.Equal(Owner.Of(seat), result.Units.First(unit => unit.Id == hired.Id).Owner);
    }

    [Fact]
    public void TheCargoOfTheSeatsUnitsIsPutBack()
    {
        (GameMap map, MatchState start, SeatId seat, SeatId _) = Europe();
        MatchUnit unit = start.Units.First(candidate => candidate.Owner == Owner.Of(seat) && candidate.Type == UnitType.Infantry);
        MatchUnit carrier = start.Units.First(candidate => candidate.Owner == Owner.Of(seat) && candidate.Id != unit.Id);
        MatchState worked = start with { Units = [.. start.Units.Select(candidate => candidate.Id == unit.Id ? candidate with { Carrier = carrier.Id } : candidate)] };

        MatchState result = SeatPlanning.Of(start, worked, seat).PutInto(map, start);

        Assert.Equal(carrier.Id, result.Units.First(candidate => candidate.Id == unit.Id).Carrier);
    }
}
