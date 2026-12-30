using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Mercenaries;

/// <summary>Tests the end of a turn for mercenaries: payroll, then the hire orders.</summary>
/// <remarks>
/// <para>Purpose: Ports the turn flow cases of the reference that the other mercenary tests do not cover, with a seat in place of the single human.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's balances, owners and orders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MercenaryTurnFlowTests
{
    /// <summary>The seat that raises.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1 in every test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Gives a match with an empty open hex that has room for raises.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs a hex where all seats may raise.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The map, state and hex, with 100 credits for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, HexCell Hex) Start()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Human);
        HexCell hex = MercenaryFixture.OpenHex(map, opening);
        MatchState state = opening with { Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(10, 0, 0)) };
        foreach (MatchSeat seat in state.Seats)
        {
            state = MercenaryFixture.WithCredits(state, seat.Id, 100);
        }

        return (map, state, hex);
    }

    /// <summary>The fee of one infantry raise or rehire.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the expected balances short.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int Fee(HireKind kind) => MercenaryPrices.Fee(kind, MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, false));

    /// <summary>A raise with nothing reserved is charged when it fills, and the order is deleted.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of a raise on an empty city.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One mercenary formed next turn, the fee charged and no orders left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnreservedRaiseIsChargedWhenItFills()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState ordered = state.WithSeat(One, seat => seat with { HireOrders = [new HireOrder(1, HireKind.Raise, hex, UnitType.Infantry, 1, 0, null)] });

        HireOutcome outcome = HireFilling.Fill(map, ordered, new SeededRandomSources());

        MatchUnit hired = Assert.Single(outcome.State.Units, unit => unit.Cell == hex && unit.IsMercenary);
        Assert.Equal(Owner.Of(One), hired.Owner);
        Assert.Equal(state.TurnNumber + 1, hired.FormedTurn);
        Assert.Equal(100 - Fee(HireKind.Raise), outcome.State.Seats[0].Credits);
        Assert.All(outcome.State.Seats, seat => Assert.Empty(seat.HireOrders));
    }

    /// <summary>Two seats that order one Neutral unit leave the loser's credits as they were.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the race case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One seat pays a rehire fee and the other keeps its 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSeatsOrderingOneNeutralUnitLeaveTheLosersCreditsUnchanged()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchUnit neutral = MercenaryFixture.Unit(state, Owner.Neutral, state.Seats[1].Code, UnitType.Infantry, hex, 70);
        MatchState ordered = state with { Units = state.Units.Add(neutral) };
        var request = new HireRequest(HireKind.Rehire, hex, UnitType.Infantry, 1, neutral.Id);
        foreach (MatchSeat seat in state.Seats)
        {
            ordered = HireOrders.Place(map, ordered, seat.Id, request).State;
        }

        MatchState done = HireFilling.Fill(map, ordered, new SeededRandomSources()).State;

        MatchUnit owned = done.Units.Single(unit => unit.Id == neutral.Id);
        Assert.True(owned.IsMercenary);
        Assert.NotNull(owned.Owner.Seat);
        int[] balances = [.. done.Seats.Select(seat => seat.Credits).Order()];
        Assert.Equal([100 - Fee(HireKind.Rehire), 100], balances);
    }

    /// <summary>Unpaid mercenaries desert until the rest fits, and the deserters defend where they stand.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the desertion case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One mercenary stays and two become Neutral with a defend order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnpaidMercenariesDesertUntilTheRestFits()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState poor = MercenaryFixture.WithCredits(state, One, 5);
        for (int number = 1; number <= 3; number++)
        {
            poor = poor with { Units = poor.Units.Add(MercenaryFixture.Unit(poor, Owner.Of(One), poor.Seats[0].Code, UnitType.Infantry, hex, 80 + number, true)) };
        }

        (MatchState paid, _) = Payroll.Run(map, poor, new SeededRandomSources());

        MatchUnit[] here = [.. paid.Units.Where(unit => unit.Cell == hex && unit.Id.Ordinal > 80)];
        Assert.Single(here, unit => unit.IsMercenary);
        MatchUnit[] deserted = [.. here.Where(unit => unit.Owner == Owner.Neutral)];
        Assert.Equal(2, deserted.Length);
        Assert.All(deserted, unit =>
        {
            Assert.False(unit.IsMercenary);
            Assert.Equal(StandingOrderType.Defend, paid.StandingOrders[unit.Id].Type);
            Assert.Equal(Owner.Neutral, paid.StandingOrders[unit.Id].Owner);
        });
    }

    /// <summary>With no mercenary and no order, the payroll and the hires change nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the quiet turn case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same credits and units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANoOpTurnLeavesCreditsAndUnitsAlone()
    {
        (GameMap map, MatchState state, _) = Start();
        MatchState quiet = MercenaryFixture.WithCredits(state, One, 11);

        (MatchState paid, var desertions) = Payroll.Run(map, quiet, new SeededRandomSources());
        MatchState done = HireFilling.Fill(map, paid, new SeededRandomSources()).State;

        Assert.Empty(desertions);
        Assert.Equal(11, done.Seats[0].Credits);
        Assert.Equal(quiet.Units.Select(unit => (unit.Id, unit.Owner)), done.Units.Select(unit => (unit.Id, unit.Owner)));
    }

    /// <summary>A placed raise is refused in an occupied hex and after planning ends.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the placement checks that name the occupied and not planning texts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The raise is accepted first, then refused with each reference text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlacementIsRefusedWhenOccupiedOrNotPlanning()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        var request = new HireRequest(HireKind.Raise, hex, UnitType.Infantry, 1, null);

        Assert.Null(HireOrders.Place(map, state, One, request).Refusal);
        MatchUnit enemy = MercenaryFixture.Unit(state, Owner.Of(new SeatId(2)), state.Seats[1].Code, UnitType.Infantry, hex, 90);
        MatchState occupied = state with { Units = state.Units.Add(enemy) };
        Assert.Equal(HireMessages.Occupied, HireOrders.Place(map, occupied, One, request).Refusal);
        Assert.Equal(HireMessages.NotPlanning, HireOrders.Place(map, state with { Phase = MatchPhase.Resolving }, One, request).Refusal);
    }

    /// <summary>A refused raise changes no credits and no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the short credits and short production cases, including that nothing is spent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference texts, the same credits, no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusedRaiseSpendsNothing()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState short1 = MercenaryFixture.WithCredits(state, One, Fee(HireKind.Raise) - 1);
        HireResult noMoney = HireOrders.Place(map, short1, One, new HireRequest(HireKind.Raise, hex, UnitType.Infantry, 1, null));
        MatchState tight = state with { Infrastructure = state.Infrastructure.SetItem(hex, new HexInfrastructure(1, 0, 0)) };
        HireResult noRoom = HireOrders.Place(map, tight, One, new HireRequest(HireKind.Raise, hex, UnitType.Infantry, 50, null));

        Assert.Equal(HireMessages.ShortCredits, noMoney.Refusal);
        Assert.Equal(Fee(HireKind.Raise) - 1, noMoney.State.Seats[0].Credits);
        Assert.Empty(noMoney.State.Seats[0].HireOrders);
        Assert.NotNull(noRoom.Refusal);
        Assert.Equal(100, noRoom.State.Seats[0].Credits);
        Assert.Empty(noRoom.State.Seats[0].HireOrders);
    }

    /// <summary>A reserved raise that fills is not charged again.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reserved fill case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The credits stay at the balance after placing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReservedRaiseThatFillsIsNotChargedAgain()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState exact = MercenaryFixture.WithCredits(state, One, Fee(HireKind.Raise));
        MatchState placed = HireOrders.Place(map, exact, One, new HireRequest(HireKind.Raise, hex, UnitType.Infantry, 1, null)).State;
        Assert.Equal(0, placed.Seats[0].Credits);

        MatchState done = HireFilling.Fill(map, placed, new SeededRandomSources()).State;

        Assert.Equal(0, done.Seats[0].Credits);
        Assert.Single(done.Units, unit => unit.IsMercenary && unit.Owner == Owner.Of(One) && unit.Cell == hex);
    }

    /// <summary>A reserved raise that the board no longer allows returns its fee.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the rejected reserved raise case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fee is back and no mercenary exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReservedRaiseTheBoardRejectsReturnsItsFee()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState exact = MercenaryFixture.WithCredits(state, One, Fee(HireKind.Raise));
        MatchState placed = HireOrders.Place(map, exact, One, new HireRequest(HireKind.Raise, hex, UnitType.Infantry, 1, null)).State;
        MatchUnit enemy = MercenaryFixture.Unit(placed, Owner.Of(new SeatId(2)), placed.Seats[1].Code, UnitType.Infantry, hex, 90);
        MatchState blocked = placed with { Units = placed.Units.Add(enemy) };

        MatchState done = HireFilling.Fill(map, blocked, new SeededRandomSources()).State;

        Assert.Equal(Fee(HireKind.Raise), done.Seats[0].Credits);
        Assert.DoesNotContain(done.Units, unit => unit.IsMercenary && unit.Owner == Owner.Of(One));
    }
}
