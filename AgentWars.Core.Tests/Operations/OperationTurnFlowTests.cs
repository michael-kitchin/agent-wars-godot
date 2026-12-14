using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the operations flow after a turn, ported from the reference's turn flow tests.</summary>
/// <remarks>
/// <para>Purpose: Proves that a muster is stored after the offer has waited a turn, that a second tick stores no second one, that the offer is cleared and dropped, that a seat that is out loses its operations, that fog does not hide a defender from the engine, and that blitz accepts one defender.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes. The cases that need an agreement or a reply are ported with those parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationTurnFlowTests
{
    /// <summary>Runs the operation flow for the seat on a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the match to the turn and lets the flow act, as the host does each turn.</para>
    /// <para>When to use: Called once for each simulated turn.</para>
    /// <para>Expected outcome: The state after the flow ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement.</param>
    /// <param name="state">The state to advance.</param>
    /// <param name="turn">The turn number to set first.</param>
    private static MatchState Tick(LiftArrangement arranged, MatchState state, int turn) =>
        OperationTurnFlow.AdvanceForSeat(arranged.Map, state with { TurnNumber = turn }, arranged.Seat);

    /// <summary>Reads the seat's commander memory.</summary>
    /// <remarks>
    /// <para>Purpose: Cases check the stored operations, the offer and the event turn.</para>
    /// <para>When to use: Called in assertions.</para>
    /// <para>Expected outcome: The memory of the arranged seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement.</param>
    /// <param name="state">The state to read.</param>
    private static AgentWars.Core.Memories.CommanderMemory Memory(LiftArrangement arranged, MatchState state) => state.Seats.First(seat => seat.Id == arranged.Seat).Memory;

    /// <summary>Arranges four infantry and one ship with a given posture.</summary>
    /// <remarks>
    /// <para>Purpose: The flow cases need a small force that one ship can carry.</para>
    /// <para>When to use: Called at the start of each case.</para>
    /// <para>Expected outcome: An arrangement with the posture stored, or none when null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="posture">The posture to store, or null.</param>
    private static LiftArrangement Arranged(Posture? posture = null) => LiftArrangement.Build(4, 1, posture);

    /// <summary>One call stores a muster and the next call does not store another.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The offer is made on the first turn, the muster is stored on the next, and a third call keeps the same operation.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OneCallStoresAMusterAndTheNextCallDoesNotStoreAnother()
    {
        LiftArrangement arranged = Arranged();

        MatchState first = Tick(arranged, arranged.State, 5);

        Assert.Empty(Memory(arranged, first).Operations);
        Assert.Equal(new OperationOffer(5, 5), Memory(arranged, first).OperationOffer);
        Assert.Equal(5, Memory(arranged, first).OperationEventTurn);

        MatchState second = Tick(arranged, first, 6);

        Operation launched = Assert.Single(Memory(arranged, second).Operations);
        Assert.Equal(OperationPhase.Muster, launched.Phase);
        Assert.Equal(2, launched.Units.Length);
        Assert.Single(launched.Carriers);
        Assert.Null(Memory(arranged, second).OperationOffer.ClearOfferTurn);
        Assert.Equal(6, Memory(arranged, second).OperationEventTurn);
        foreach (UnitId unit in launched.Units.Concat(launched.Carriers))
        {
            StandingOrder order = second.StandingOrders[unit];
            Assert.Equal(second.Units.First(candidate => candidate.Id == unit).Cell == launched.Muster ? StandingOrderType.Defend : StandingOrderType.March, order.Type);
            Assert.Equal(launched.Muster, order.Target);
        }

        MatchState third = Tick(arranged, second, 6);

        Operation kept = Assert.Single(Memory(arranged, third).Operations);
        Assert.Equal(launched.Id, kept.Id);
    }

    /// <summary>No candidate clears a stored offer.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An offer made on turn 5 is gone after the ship is lost.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoCandidateClearsAStoredOffer()
    {
        LiftArrangement arranged = Arranged();
        MatchState first = Tick(arranged, arranged.State, 5);
        Assert.Equal(5, Memory(arranged, first).OperationOffer.AnnouncedTurn);

        MatchState withoutShip = first with { Units = [.. first.Units.Where(unit => unit.Type != UnitType.Naval)] };
        MatchState second = Tick(arranged, withoutShip, 6);

        Assert.Equal(OperationOffer.Empty, Memory(arranged, second).OperationOffer);
    }

    /// <summary>A seat that has left the match loses its stored operations.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The operations, the offer, the event turn and the note of the seat are empty.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatHasLeftTheMatchLosesItsStoredOperations()
    {
        LiftArrangement arranged = Arranged();
        MatchState stored = Tick(arranged, Tick(arranged, arranged.State, 5), 6);
        Assert.Single(Memory(arranged, stored).Operations);
        MatchState withNote = stored.WithSeat(arranged.Seat, seat => seat with { Memory = seat.Memory with { OperationNote = new OperationNote(4, "operations dropped: expected an array.") } });
        MatchState knockedOut = withNote.WithSeat(arranged.Seat, seat => seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, [AgentWars.Core.Outcomes.SeatOutReason.HomeControl]) });

        MatchState after = OperationTurnFlow.AdvanceAfterTurn(arranged.Map, knockedOut, ImmutableHashSet.Create(arranged.Seat));

        Assert.Empty(Memory(arranged, after).Operations);
        Assert.Equal(OperationOffer.Empty, Memory(arranged, after).OperationOffer);
        Assert.Null(Memory(arranged, after).OperationEventTurn);
        Assert.Null(Memory(arranged, after).OperationNote);
    }

    /// <summary>A defender hidden by fog still blocks the launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No operation until the defender is gone, and a clear offer one turn after, and a launch the turn after that.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADefenderHiddenByFogStillBlocksTheLaunch()
    {
        LiftArrangement arranged = Arranged().WithDefenders(Arranged().City, 1);
        MatchState fogged = arranged.State with { Settings = arranged.State.Settings with { FogOfWar = true } };
        ImmutableSortedDictionary<AgentWars.Core.Geometry.HexCell, AgentWars.Core.Fog.HexIntel> explored = arranged.Map.Hexes.Keys.ToImmutableSortedDictionary(cell => cell, _ => new AgentWars.Core.Fog.HexIntel(false, 1));
        arranged = arranged with { State = fogged.WithSeat(arranged.Seat, seat => seat with { Intel = seat.Intel with { Hexes = explored } }) };
        Assert.DoesNotContain(arranged.View.Units, unit => unit.Cell == arranged.City);
        Assert.Contains(arranged.State.Units, unit => unit.Cell == arranged.City);

        MatchState state = arranged.State;
        foreach (int turn in new[] { 5, 6 })
        {
            state = Tick(arranged, state, turn);
            Assert.Empty(Memory(arranged, state).Operations);
            Assert.Null(Memory(arranged, state).OperationOffer.ClearOfferTurn);
        }

        state = state with { Units = [.. state.Units.Where(unit => unit.Cell != arranged.City)] };
        state = Tick(arranged, state, 7);
        Assert.Empty(Memory(arranged, state).Operations);
        Assert.Equal(7, Memory(arranged, state).OperationOffer.ClearOfferTurn);

        state = Tick(arranged, state, 8);
        Assert.Single(Memory(arranged, state).Operations);
    }

    /// <summary>Blitz records one defender and launches that sea city on the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The offer is clear on turn 5 and a sea operation to the city is stored on turn 6.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void BlitzRecordsOneDefenderAndLaunchesThatSeaCityOnTheNextTurn()
    {
        LiftArrangement arranged = Arranged(Posture.Blitz);
        arranged = arranged.WithDefenders(arranged.City, 1);

        MatchState first = Tick(arranged, arranged.State, 5);

        Assert.Empty(Memory(arranged, first).Operations);
        Assert.Equal(5, Memory(arranged, first).OperationOffer.ClearOfferTurn);

        MatchState second = Tick(arranged, first, 6);

        Operation launched = Assert.Single(Memory(arranged, second).Operations);
        Assert.Equal(OperationMethod.Sea, launched.Method);
        Assert.Equal(arranged.City, launched.Objective);
    }

    /// <summary>The engine does not raid a city that it knows only as the home of a pact partner, until messages are off.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name. With messages off no agreement counts.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No offer and no operation on turns 5 and 6, and an operation against the city by turn 8 once AI messages are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEngineDoesNotRaidThePactPartnersHomeUntilMessagesAreOff()
    {
        LiftArrangement arranged = Arranged().WithPactOverUnseenCity();
        Assert.DoesNotContain(arranged.View.Perspective.Explored, cell => cell == arranged.City);

        MatchState state = Tick(arranged, Tick(arranged, arranged.State, 5), 6);
        Assert.Empty(Memory(arranged, state).Operations);
        Assert.Null(Memory(arranged, state).OperationOffer.ClearOfferTurn);

        MatchState off = state with { Settings = state.Settings with { Diplomacy = state.Settings.Diplomacy with { AiMessages = false } } };
        MatchState later = Tick(arranged, Tick(arranged, off, 7), 8);
        Assert.Equal(arranged.City, Assert.Single(Memory(arranged, later).Operations).Objective);
    }
}
