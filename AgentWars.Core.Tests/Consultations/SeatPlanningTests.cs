using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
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
    /// <summary>Starts the Europe match and picks its first two seats.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a state with the seat that is planned and another seat to protect.</para>
    /// <para>When to use: At the start of most tests.</para>
    /// <para>Expected outcome: The map, the state of the opening, the first seat and the second seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, SeatId Seat, SeatId Other) Europe()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return (map, start, start.Seats[0].Id, start.Seats[1].Id);
    }

    /// <summary>Asserts that a seat's own part is equal in two states.</summary>
    /// <remarks>
    /// <para>Purpose: The own part is what a consultation may change: the memory, the credits, the hire numbers and orders, the paused queues, the units, the standing orders and the production.</para>
    /// <para>When to use: By the test that takes the part out and puts it back.</para>
    /// <para>Expected outcome: Passes when every one of those is equal. Otherwise an assertion fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The state to compare with.</param>
    /// <param name="got">The state under test.</param>
    /// <param name="seat">The seat whose part is compared.</param>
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

    /// <summary>Taking a seat's part out of a state and putting it back into the same state changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the round trip loses no part of the seat.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The seat's own part is equal after the round trip, and the other seats are the same objects as before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>The planned seat's changes are put into a live state in which another seat changed meanwhile.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a consultation applies as a set of changes and does not replace the whole state.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The planned seat has its credits, hire number, memory, paused queue and production. The other seat keeps its credits, memory and production from the live state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A standing order for a unit that the live state no longer holds is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards against a plan that brings a destroyed unit's order back.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The live state still has no standing order for that unit after the part is put in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A dismissal of a mercenary is repeated on the live state by the dismissal rule.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the plan keeps the dismissal as an act and not as a copy of the unit.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan lists the hired unit as dismissed, and in the result the unit belongs to no seat, with the same owner as in the dismissed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A dismissal that the dismissal rule refuses on the live state is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the rule is checked again against the live state.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: With the match resolving, the unit still belongs to the planned seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>The carrier of a seat's unit is put into the live state.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that loading a unit during a consultation is kept.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The unit's carrier in the result is the carrier that the plan gave it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Checks a mercenary that a reply unloads and then dismisses.</summary>
    /// <remarks>
    /// <para>Purpose: A reply can do both at once. The live state still has the unit aboard, and the dismissal rule refuses a unit aboard a ship.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The unit is off the ship and Neutral in the live state too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMercenaryThatWasUnloadedAndThenDismissedIsDismissedInTheLiveState()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        SeatId seat = state.Seats[1].Id;
        HexCell cell = MercenaryFixture.OpenHex(map, state);
        MatchUnit ship = MercenaryFixture.Unit(state, Owner.Of(seat), state.Seats[1].Code, UnitType.Naval, cell, 90);
        MatchUnit hired = MercenaryFixture.Unit(state, Owner.Of(seat), state.Seats[1].Code, UnitType.Infantry, cell, 91, mercenary: true) with { Carrier = ship.Id };
        MatchState start = state with { Units = state.Units.Add(ship).Add(hired) };
        MatchState unloaded = start with { Units = [.. start.Units.Select(unit => unit.Id == hired.Id ? unit with { Carrier = null } : unit)] };
        DismissResult dismissed = Dismissal.Dismiss(map, unloaded, seat, hired.Id);
        Assert.Null(dismissed.Refusal);

        MatchState result = SeatPlanning.Of(start, dismissed.State, seat).PutInto(map, start);

        MatchUnit left = result.Units.First(unit => unit.Id == hired.Id);
        Assert.Equal(Owner.Neutral, left.Owner);
        Assert.Null(left.Carrier);
    }

    /// <summary>A consultation that gave no answer leaves the live callbacks alone, and an applied answer replaces them.</summary>
    /// <remarks>
    /// <para>Purpose: A battle can end while a seat is still asked, and it brings back the callbacks that it put away. The plan of a failed consultation holds the list from before, and must not overwrite them. An applied answer replaces the list, as in the reference.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The live list stays with the mark, and the list of the plan replaces it without the mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFailedConsultationKeepsTheCallbacksOfAnEndedBattle()
    {
        (GameMap map, MatchState state, SeatId seat, SeatId _) = Europe();
        var live = new CallbackSubscription("unit_destroyed", "{}", 3);
        MatchState brought = state.WithSeat(seat, own => own with { Memory = own.Memory with { Callbacks = [live] } });
        SeatPlanning before = SeatPlanning.Of(state, state, seat);

        MatchState kept = (before with { KeepsLiveCallbacks = true }).PutInto(map, brought);
        MatchState replaced = before.PutInto(map, brought);

        Assert.Equal([live], kept.Seats.First(candidate => candidate.Id == seat).Memory.Callbacks);
        Assert.Empty(replaced.Seats.First(candidate => candidate.Id == seat).Memory.Callbacks);
    }

    /// <summary>A pool that gets no plan from a commander marks the plan so that the live callbacks stay.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the producer of the mark for a failed and a timed out consultation.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan holds the mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ThePlanOfAFailedConsultationCarriesTheMark()
    {
        (GameMap map, MatchState state, SeatId seat, SeatId _) = Europe();
        ConsultOpened opened = ConsultOpening.Open(map, state, seat, null, ConsultMode.EveryTurn, new ConsultSettings());
        Assert.NotNull(opened.Workspace);
        var request = new ConsultRequest(opened.Workspace, opened.Decision);

        ModelPlan plan = await CommanderPool.ConsultModelAsync(new FailingCommander(), request, TimeSpan.FromMinutes(5), TestContext.Current.CancellationToken);

        Assert.True(plan.Planning.KeepsLiveCallbacks);
    }

    /// <summary>A commander that always fails.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a consultation that gives no plan.</para>
    /// <para>When to use: By the test of the mark.</para>
    /// <para>Expected outcome: Throws on every call.</para>
    /// <para>Exceptions: Always an invalid operation exception.</para>
    /// </remarks>
    private sealed class FailingCommander : IModelCommander
    {
        /// <summary>Fails.</summary>
        /// <remarks>
        /// <para>Purpose: Stands in for a model call that broke.</para>
        /// <para>When to use: Called by the pool.</para>
        /// <para>Expected outcome: Never returns.</para>
        /// <para>Exceptions: An invalid operation exception.</para>
        /// </remarks>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">The token.</param>
        public Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException("Broke.");
    }
}
