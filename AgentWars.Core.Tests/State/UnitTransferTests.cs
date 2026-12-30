using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.State;

/// <summary>Tests the ownership changes and the knockout consequences.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's unit ownership transfer and knockout consequences tests that need no cargo or AI memory.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitTransferTests
{
    /// <summary>Seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The seat in the tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Gives a match with a missile and an infantry that seat 1 owns.</summary>
    /// <remarks>
    /// <para>Purpose: Both kinds of unit need an order when they turn Neutral.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state and the two units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (MatchState State, MatchUnit Missile, MatchUnit Infantry) Start()
    {
        (_, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Human);
        HexCell cell = opening.Seats[0].Home.Hexes[0];
        MatchUnit missile = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Missile, cell, 70);
        MatchUnit infantry = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Infantry, cell, 71, true);
        return (opening with { Units = [.. opening.Units, missile, infantry] }, missile, infantry);
    }

    /// <summary>A unit remembers the seats that held it and how it was hired, and keeps the rest of its record.</summary>
    [Fact]
    public void ARecordKeepsItsFormerSeatsAndHireOrigin()
    {
        (MatchState state, _, MatchUnit infantry) = Start();
        state = state with { ServiceRecords = state.ServiceRecords.SetItem(infantry.Id, new ServiceRecord { Kills = 2 }) };

        MatchState hired = UnitTransfer.ToSeat(UnitTransfer.ToNeutral(state, [infantry.Id]), infantry.Id, new SeatId(3));

        ServiceRecord record = ServiceLookup.Of(hired, infantry.Id);
        Assert.Equal(HireOrigin.HiredFromNeutral, record.Hire);
        Assert.Equal([One], record.FormerSeats);
        Assert.Equal(2, record.Kills);

        MatchState raised = UnitTransfer.ToSeat(
            UnitTransfer.ToNeutral(state with { ServiceRecords = state.ServiceRecords.SetItem(infantry.Id, new ServiceRecord { Hire = HireOrigin.Raised }) }, [infantry.Id]),
            infantry.Id,
            One);
        Assert.Equal(HireOrigin.Raised, ServiceLookup.Of(raised, infantry.Id).Hire);
    }

    /// <summary>A unit that turns Neutral gets a hold fire or defend order and stops being a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the transfer to Neutral cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A hold fire order for the missile, a defend order for the infantry, the old order gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANeutralUnitDefendsOrHoldsFire()
    {
        (MatchState state, MatchUnit missile, MatchUnit infantry) = Start();

        MatchState after = UnitTransfer.ToNeutral(state, [missile.Id, infantry.Id]);

        Assert.All(new[] { missile.Id, infantry.Id }, id => Assert.Equal(Owner.Neutral, after.Units.Single(unit => unit.Id == id).Owner));
        Assert.False(after.Units.Single(unit => unit.Id == infantry.Id).IsMercenary);
        Assert.Equal(StandingOrderType.HoldFire, after.StandingOrders[missile.Id].Type);
        Assert.Equal(StandingOrderType.Defend, after.StandingOrders[infantry.Id].Type);
        Assert.Equal(Owner.Neutral, after.StandingOrders[infantry.Id].Owner);
    }

    /// <summary>A Neutral unit that a seat takes becomes a mercenary with a new display number and no stale intel or order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the transfer to a seat cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seat owns it, it is a mercenary, and the seat's intel about it is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiredUnitBecomesAMercenaryOfTheSeat()
    {
        (MatchState state, _, MatchUnit infantry) = Start();
        MatchState neutral = UnitTransfer.ToNeutral(state, [infantry.Id]);
        MatchState withIntel = neutral.WithSeat(new SeatId(3), seat => seat with { Intel = seat.Intel with { Units = seat.Intel.Units.SetItem(infantry.Id, new AgentWars.Core.Fog.UnitIntel(infantry.Id, Owner.Neutral, infantry.Cell, true, 1, 3)) } });

        MatchState after = UnitTransfer.ToSeat(withIntel, infantry.Id, new SeatId(3));

        MatchUnit given = after.Units.Single(unit => unit.Id == infantry.Id);
        Assert.Equal(Owner.Of(new SeatId(3)), given.Owner);
        Assert.True(given.IsMercenary);
        Assert.Equal(after.Seats[2].Sequences[UnitType.Infantry].LastDisplayOrder, given.DisplayOrder);
        Assert.False(after.StandingOrders.ContainsKey(infantry.Id));
        Assert.Empty(after.Seats[2].Intel.Units);
        Assert.Throws<InvalidOperationException>(() => UnitTransfer.ToSeat(after, infantry.Id, One));
    }

    /// <summary>A knockout removes the seat's credits, hires, intel, orders and production and leaves other seats alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the knockout consequence cases and covers the privacy of other seats.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The knocked-out seat is empty and the others are the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutClearsTheSeatAndNobodyElse()
    {
        (MatchState state, MatchUnit missile, _) = Start();
        HexCell held = state.Control.First(pair => pair.Value == Owner.Of(One)).Key;
        HexCell other = state.Control.First(pair => pair.Value == Owner.Of(new SeatId(2))).Key;
        var hire = new HireOrder(1, HireKind.Raise, held, UnitType.Infantry, 2, 6, null);
        MatchState loaded = state
            .WithSeat(One, seat => seat with { Credits = 50, HireOrders = [hire], Intel = seat.Intel with { Hexes = seat.Intel.Hexes.SetItem(held, new AgentWars.Core.Fog.HexIntel(true, 1)) } })
            .WithSeat(new SeatId(2), seat => seat with { Credits = 75, HireOrders = [hire] })
            .WithProduction(held, new HexProduction([new QueueEntry(QueueItem.Infantry, 2)], 3, null))
            .WithProduction(other, new HexProduction([new QueueEntry(QueueItem.Infantry, 1)], 2, null));

        MatchState after = KnockoutConsequences.Apply(loaded, One);

        Assert.Equal(0, after.Seats[0].Credits);
        Assert.Empty(after.Seats[0].HireOrders);
        Assert.Empty(after.Seats[0].Intel.Hexes);
        Assert.DoesNotContain(held, after.Production.Keys);
        Assert.Equal(Owner.Neutral, after.Control[held]);
        Assert.All(after.StandingOrders.Values, order => Assert.NotEqual(Owner.Of(One), order.Owner));
        Assert.Equal(StandingOrderType.HoldFire, after.StandingOrders[missile.Id].Type);
        Assert.Equal(loaded.TurnNumber, after.StandingOrders[missile.Id].CreatedTurn);
        Assert.Equal(75, after.Seats[1].Credits);
        Assert.Single(after.Seats[1].HireOrders);
        Assert.Equal(loaded.Production[other], after.Production[other]);
    }
}
