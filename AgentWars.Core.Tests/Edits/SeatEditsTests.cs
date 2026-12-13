using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Edits;

/// <summary>Applies each kind of edit by the seat that owns what it changes and by another seat.</summary>
/// <remarks>
/// <para>Purpose: Checks that every edit works for its owner, that another seat is refused, and that the refusal does not depend on whether the other seat's unit exists.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each edit changes the state for its owner and leaves it alone for another seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatEditsTests
{
    /// <summary>The map of the fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the tests.</para>
    /// <para>When to use: In every test.</para>
    /// <para>Expected outcome: The northern America map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static GameMap Map => FogFixture.Map;

    /// <summary>Starts a match of two seats with plenty of credits.</summary>
    /// <remarks>
    /// <para>Purpose: A planning state in which seat 1 and seat 2 hold their homes.</para>
    /// <para>When to use: In every test.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Start() => FogFixture.Start([SeatKind.Human, SeatKind.Ai]).WithSeat(new SeatId(1), seat => seat with { Credits = 10_000 });

    /// <summary>Finds a unit of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The opening units are the ones to command.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The first infantry unit of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static MatchUnit InfantryOf(MatchState state, SeatId seat) => state.Units.First(unit => unit.Owner == Owner.Of(seat) && unit.Type == UnitType.Infantry);

    /// <summary>Gives an order, then cancels it.</summary>
    /// <remarks>
    /// <para>Purpose: The order edits.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The owner's order is stored and cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOwnerGivesAndCancelsAnOrder()
    {
        MatchState state = Start();
        MatchUnit unit = InfantryOf(state, new SeatId(1));
        EditResult given = SeatEdits.Apply(Map, state, new SeatId(1), new AssignOrderEdit(unit.Id, StandingOrderType.HoldFire, null, null, null, [], null));
        Assert.Null(given.Refusal);
        Assert.True(given.State.StandingOrders.ContainsKey(unit.Id));
        EditResult cancelled = SeatEdits.Apply(Map, given.State, new SeatId(1), new CancelOrderEdit(unit.Id));
        Assert.Null(cancelled.Refusal);
        Assert.False(cancelled.State.StandingOrders.ContainsKey(unit.Id));
    }

    /// <summary>Gives another seat's unit an order and cancels one.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot command or cancel another seat's units, and the refusal reads as it does for a unit that is not there.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state is unchanged, and the text is the same whether or not the unit exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherSeatCannotCommandAUnitAndTheRefusalHidesIt()
    {
        MatchState state = Start();
        MatchUnit theirs = InfantryOf(state, new SeatId(2));
        MatchState without = state with { Units = [.. state.Units.Where(unit => unit.Id != theirs.Id)] };
        var assign = new AssignOrderEdit(theirs.Id, StandingOrderType.HoldFire, null, null, null, [], null);
        EditResult refused = SeatEdits.Apply(Map, state, new SeatId(1), assign);
        EditResult missing = SeatEdits.Apply(Map, without, new SeatId(1), assign);
        Assert.NotNull(refused.Refusal);
        Assert.Equal(missing.Refusal, refused.Refusal);
        Assert.Same(state, refused.State);
        EditResult own = SeatEdits.Apply(Map, state, new SeatId(2), assign);
        MatchState ordered = own.State;
        EditResult cancel = SeatEdits.Apply(Map, ordered, new SeatId(1), new CancelOrderEdit(theirs.Id));
        EditResult cancelMissing = SeatEdits.Apply(Map, without, new SeatId(1), new CancelOrderEdit(theirs.Id));
        Assert.Equal(cancelMissing.Refusal, cancel.Refusal);
        Assert.True(ordered.StandingOrders.ContainsKey(theirs.Id));
    }

    /// <summary>Orders outside planning, and from a seat that is out, are refused.</summary>
    /// <remarks>
    /// <para>Purpose: The order rules do not check the phase or the seat, so the edits do.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The two refusal texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OrdersNeedPlanningAndAnActiveSeat()
    {
        MatchState state = Start();
        MatchUnit unit = InfantryOf(state, new SeatId(1));
        var edit = new AssignOrderEdit(unit.Id, StandingOrderType.HoldFire, null, null, null, [], null);
        Assert.Equal(SeatEdits.OrdersNotPlanning, SeatEdits.Apply(Map, state with { Phase = MatchPhase.Resolving }, new SeatId(1), edit).Refusal);
        MatchState out1 = state.WithSeat(new SeatId(1), seat => seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) });
        Assert.Equal(SeatEdits.OrdersNotActive, SeatEdits.Apply(Map, out1, new SeatId(1), edit).Refusal);
        Assert.Equal(SeatEdits.NoSuchSeat, SeatEdits.Apply(Map, state, new SeatId(5), edit).Refusal);
    }

    /// <summary>Sets a queue and the keep-building choice.</summary>
    /// <remarks>
    /// <para>Purpose: The queue edits, for the owner of the hex and for another seat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The owner's queue is stored, and another seat is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheControllerEditsAQueue()
    {
        MatchState state = Start();
        SeatId owner = new(1);
        (HexCell hex, EditResult result) = state.Control.Where(pair => pair.Value == Owner.Of(owner)).Select(pair => pair.Key)
            .Select(cell => (cell, SeatEdits.Apply(Map, state, owner, new SetQueueEdit(cell, [new QueueEntry(QueueItem.Infantry, 1)])))).First(pair => pair.Item2.Refusal is null);
        Assert.Single(result.State.Production[hex].Queue);
        EditResult other = SeatEdits.Apply(Map, state, new SeatId(2), new SetQueueEdit(hex, [new QueueEntry(QueueItem.Infantry, 1)]));
        Assert.NotNull(other.Refusal);
        Assert.Same(state, other.State);
        EditResult keep = SeatEdits.Apply(Map, result.State, owner, new KeepBuildingEdit(hex, true));
        Assert.Null(keep.Refusal);
        Assert.Equal(QueueItem.Infantry, keep.State.Production[hex].KeepBuilding);
        Assert.NotNull(SeatEdits.Apply(Map, result.State, new SeatId(2), new KeepBuildingEdit(hex, true)).Refusal);
    }

    /// <summary>Places and removes a hire order.</summary>
    /// <remarks>
    /// <para>Purpose: The hire edits, for the owner and for another seat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The owner's order is placed and removed. Another seat cannot remove it, and its own order numbers are separate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHireOrderBelongsToItsSeat()
    {
        MatchState state = Start();
        SeatId owner = new(1);
        (HexCell hex, EditResult placed) = state.Control.Where(pair => pair.Value == Owner.Of(owner)).Select(pair => pair.Key)
            .Select(cell => (cell, SeatEdits.Apply(Map, state, owner, new PlaceHireEdit(HireKind.Raise, cell, UnitType.Infantry, 1, null)))).First(pair => pair.Item2.Refusal is null);
        Assert.Single(placed.State.Seats[0].HireOrders);
        int number = placed.State.Seats[0].HireOrders[0].Number;
        EditResult other = SeatEdits.Apply(Map, placed.State, new SeatId(2), new RemoveHireEdit(number));
        Assert.Equal(HireMessages.OrderMissing, other.Refusal);
        Assert.Single(placed.State.Seats[0].HireOrders);
        EditResult elsewhere = SeatEdits.Apply(Map, state, new SeatId(2), new PlaceHireEdit(HireKind.Raise, hex, UnitType.Infantry, 1, null));
        Assert.NotNull(elsewhere.Refusal);
        EditResult removed = SeatEdits.Apply(Map, placed.State, owner, new RemoveHireEdit(number));
        Assert.Null(removed.Refusal);
        Assert.Empty(removed.State.Seats[0].HireOrders);
        Assert.Equal(state.Seats[0].Credits, removed.State.Seats[0].Credits);
    }

    /// <summary>Dismisses a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: The dismissal edit for the owner, and the same refusal for another seat as for a unit that is not there.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The owner's mercenary becomes Neutral, and another seat is told the unit is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheOwnerDismissesAMercenary()
    {
        MatchState state = Start();
        MatchUnit mercenary = InfantryOf(state, new SeatId(1)) with { IsMercenary = true };
        MatchState withMercenary = state with { Units = [.. state.Units.Select(unit => unit.Id == mercenary.Id ? mercenary : unit)] };
        MatchState without = withMercenary with { Units = [.. withMercenary.Units.Where(unit => unit.Id != mercenary.Id)] };
        EditResult other = SeatEdits.Apply(Map, withMercenary, new SeatId(2), new DismissMercenaryEdit(mercenary.Id));
        EditResult missing = SeatEdits.Apply(Map, without, new SeatId(2), new DismissMercenaryEdit(mercenary.Id));
        Assert.NotNull(other.Refusal);
        Assert.Equal(missing.Refusal, other.Refusal);
        EditResult owner = SeatEdits.Apply(Map, withMercenary, new SeatId(1), new DismissMercenaryEdit(mercenary.Id));
        Assert.Null(owner.Refusal);
        Assert.Equal(Owner.Neutral, owner.State.Units.First(unit => unit.Id == mercenary.Id).Owner);
    }

    /// <summary>Checks a move for a unit of another seat.</summary>
    /// <remarks>
    /// <para>Purpose: The move rules give another owner's unit its own text, and a seat must not get it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text for another seat's unit equals the text for a unit that is not there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMoveOfAnotherSeatsUnitReadsAsMissing()
    {
        MatchState state = Start();
        MatchUnit theirs = InfantryOf(state, new SeatId(2));
        MatchState without = state with { Units = [.. state.Units.Where(unit => unit.Id != theirs.Id)] };
        var move = new AgentWars.Core.Movement.UnitMove(theirs.Id, theirs.Cell);
        string? shown = SeatEdits.CheckMove(Map, state, new SeatId(1), move);
        Assert.NotNull(shown);
        Assert.Equal(SeatEdits.CheckMove(Map, without, new SeatId(1), move), shown);
        Assert.Null(SeatEdits.CheckMove(Map, state, new SeatId(2), move));
    }

    /// <summary>A cargo slot edit works for a human seat and an AI seat alike, and follows the order rules of phase and seat.</summary>
    /// <remarks>
    /// <para>Purpose: Every seat may load a unit, only while it plans, and only while it is still in the match.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seats 1 and 2 load a unit, a resolving match and a seat that is out are refused with the order texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACargoSlotEditWorksForEverySeatAndNeedsPlanning()
    {
        MatchState state = AgentWars.Core.Tests.Orders.CargoBoard.State(
            (1, UnitType.Naval, 1, AgentWars.Core.Tests.Orders.CargoBoard.Coast), (1, UnitType.Infantry, 1, AgentWars.Core.Tests.Orders.CargoBoard.Coast),
            (2, UnitType.Naval, 1, AgentWars.Core.Tests.Orders.CargoBoard.Coast), (2, UnitType.Infantry, 1, AgentWars.Core.Tests.Orders.CargoBoard.Coast));
        GameMap map = AgentWars.Core.Tests.Orders.CargoBoard.Map();
        foreach (int number in new[] { 1, 2 })
        {
            var seat = new SeatId(number);
            UnitId ship = AgentWars.Core.Tests.Orders.CargoBoard.Id(state, number, UnitType.Naval, 1);
            UnitId infantry = AgentWars.Core.Tests.Orders.CargoBoard.Id(state, number, UnitType.Infantry, 1);
            var edit = new SetCargoSlotEdit(ship, 1, infantry);
            EditResult done = SeatEdits.Apply(map, state, seat, edit);

            Assert.Null(done.Refusal);
            Assert.Equal(ship, done.State.Units.First(unit => unit.Id == infantry).Carrier);
            Assert.Equal(SeatEdits.OrdersNotPlanning, SeatEdits.Apply(map, state with { Phase = MatchPhase.Resolving }, seat, edit).Refusal);
            MatchState out1 = state.WithSeat(seat, row => row with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) });
            Assert.Equal(SeatEdits.OrdersNotActive, SeatEdits.Apply(map, out1, seat, edit).Refusal);
        }
    }
}
