using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Mercenaries;

/// <summary>Tests placing, removing and filling hire orders.</summary>
/// <remarks>
/// <para>Purpose: Ports the hire rule and turn flow cases of the reference, with several human seats.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers, and an order that no seat gains from.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HireOrdersTests
{
    /// <summary>The seat that raises.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1 in every test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Gives a match with an open hex that has cities.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs a hex where all seats may raise, with room for the given number of infantry.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The map, state and hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, HexCell Hex) Start(bool fog, int rooms, params SeatKind[] kinds)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(fog, kinds);
        int urban = ((rooms * BuildRules.UnitCost(map.Profile.Rules, PlainSettings.Off, UnitType.Infantry)) + 1) / 2;
        HexCell hex = MercenaryFixture.OpenHex(map, opening);
        MatchState state = opening with { Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(urban, 0, 0)) };
        foreach (MatchSeat seat in state.Seats)
        {
            state = MercenaryFixture.WithCredits(state, seat.Id, 1000);
        }

        return (map, state, hex);
    }

    /// <summary>Makes a raise request for infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static HireRequest Raise(HexCell hex, int count) => new(HireKind.Raise, hex, UnitType.Infantry, count, null);

    /// <summary>Placing a raise reserves the fee and removing it gives the fee back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the order and refund cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Credits fall by the fee and then return.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlacingReservesTheFeeAndRemovingReturnsIt()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(false, 5, SeatKind.Human, SeatKind.Ai);
        int fee = MercenaryPrices.Fee(HireKind.Raise, MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, false)) * 3;

        HireResult placed = HireOrders.Place(map, state, One, Raise(hex, 3));

        Assert.Null(placed.Refusal);
        Assert.Equal(1, placed.Number);
        Assert.Equal(1000 - fee, placed.State.Seats[0].Credits);
        Assert.Equal(fee, placed.State.Seats[0].HireOrders.Single().ReservedCredits);
        HireResult removed = HireOrders.Remove(placed.State, One, 1);
        Assert.Equal(1000, removed.State.Seats[0].Credits);
        Assert.Empty(removed.State.Seats[0].HireOrders);
        Assert.Equal(HireMessages.OrderMissing, HireOrders.Remove(removed.State, One, 1).Refusal);
    }

    /// <summary>Bad counts, shortages, a closed hex and a second rehire are refused with the reference's texts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the refusal cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RefusalsUseTheReferencesTexts()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(false, 2, SeatKind.Human, SeatKind.Ai);
        MatchSeat other = state.Seats[1];

        Assert.Equal(HireMessages.Count, HireOrders.Place(map, state, One, Raise(hex, 0)).Refusal);
        Assert.Equal(HireMessages.Count, HireOrders.Place(map, state, One, Raise(hex, 100)).Refusal);
        Assert.Equal(HireMessages.ShortProduction, HireOrders.Place(map, state, One, Raise(hex, 3)).Refusal);
        Assert.Equal(HireMessages.ShortCredits, HireOrders.Place(map, MercenaryFixture.WithCredits(state, One, 0), One, Raise(hex, 1)).Refusal);
        Assert.Equal(HireMessages.OtherHome, HireOrders.Place(map, state, One, Raise(other.Home.Hexes[0], 1)).Refusal);
        Assert.Equal(HireMessages.WrongType, HireOrders.Place(map, state, One, new HireRequest(HireKind.Raise, hex, UnitType.Air, 1, null)).Refusal);
        Assert.Equal(HireMessages.NothingHere, HireOrders.Place(map, state, One, Raise(HexCell.Parse("83391afffffffff"), 1)).Refusal);
        Assert.Equal(HireMessages.NotPlanning, HireOrders.Place(map, state with { Phase = MatchPhase.Resolving }, One, Raise(hex, 1)).Refusal);
        Assert.Equal(HireMessages.NotEligible, HireOrders.Place(map, state, One, new HireRequest(HireKind.Rehire, hex, UnitType.Infantry, 1, new UnitId(other.Code, UnitType.Infantry, 1))).Refusal);
    }

    /// <summary>A knocked-out seat cannot hire, and its home is open to others.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the active seat case and the home rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The not active text, and no home refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutSeatCannotHireAndItsHomeIsOpen()
    {
        (GameMap map, MatchState state, _) = Start(false, 2, SeatKind.Human, SeatKind.Ai);
        MatchState out2 = state.WithSeat(new SeatId(2), seat => seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) });
        HexCell home = state.Seats[1].Home.Hexes.First(cell => map.Hexes[cell].Infrastructure.UrbanCells > 0);
        MatchState withCity = out2 with { Infrastructure = out2.Infrastructure.SetItem(home, new HexInfrastructure(4, 0, 0)), Units = [.. out2.Units.Where(unit => unit.Cell != home)] };

        Assert.Equal(HireMessages.NotActive, HireOrders.Place(map, out2, new SeatId(2), Raise(home, 1)).Refusal);
        Assert.NotEqual(HireMessages.OtherHome, HireOrders.Place(map, withCity, One, Raise(home, 1)).Refusal);
    }

    /// <summary>A refusal for a hex with a hidden enemy equals the refusal without it.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the rule that a refusal never reveals a unit the seat cannot see.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same result with and without the enemy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiddenEnemyChangesNoAnswer()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(true, 2, SeatKind.Human, SeatKind.Ai);
        MatchState explored = state.WithSeat(One, seat => seat with { Intel = seat.Intel with { Hexes = seat.Intel.Hexes.SetItem(hex, new HexIntel(false, 1)) } });
        MatchUnit enemy = MercenaryFixture.Unit(explored, Owner.Of(new SeatId(2)), explored.Seats[1].Code, UnitType.Infantry, hex, 90);
        MatchState withEnemy = explored with { Units = explored.Units.Add(enemy) };
        Assert.DoesNotContain(hex, (IEnumerable<HexCell>)SeatPerspective.For(map, withEnemy, One).Visible);

        HireResult without = HireOrders.Place(map, explored, One, Raise(hex, 1));
        HireResult with = HireOrders.Place(map, withEnemy, One, Raise(hex, 1));

        Assert.Equal(without.Refusal, with.Refusal);
        Assert.Null(with.Refusal);
        Assert.Equal(HireMessages.NotExplored, HireOrders.Place(map, state, One, Raise(hex, 1)).Refusal);
    }

    /// <summary>A raise at the end of the turn fills as many units as the hex has room for and refunds the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the turn flow case of a raise that does not fit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Units for the room, a refund for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFillRaisesWhatFitsAndRefundsTheRest()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(false, 4, SeatKind.Human, SeatKind.Ai);
        int cost = BuildRules.UnitCost(map.Profile.Rules, PlainSettings.Off, UnitType.Infantry);
        int room = 4;
        MatchState ordered = HireOrders.Place(map, state, One, Raise(hex, room)).State;
        MatchState shrunk = ordered with { Infrastructure = ordered.Infrastructure.SetItem(hex, new HexInfrastructure((cost + 1) / 2, 0, 0)) };
        int fee = ordered.Seats[0].HireOrders.Single().ReservedCredits;

        HireOutcome outcome = HireFilling.Fill(map, shrunk, new SeededRandomSources());

        const int expected = 1;
        Assert.Equal(expected, outcome.State.Units.Count(unit => unit.IsMercenary && unit.Cell == hex));
        Assert.Equal(1000 - fee + ((room - expected) * (fee / room)), outcome.State.Seats[0].Credits);
        Assert.Empty(outcome.State.Seats[0].HireOrders);
        Assert.All(outcome.State.Units.Where(unit => unit.IsMercenary), unit => Assert.Equal(state.TurnNumber + 1, unit.FormedTurn));
        Assert.All(outcome.State.Units.Where(unit => unit.IsMercenary), unit => Assert.Equal(AgentWars.Core.Service.HireOrigin.Raised, AgentWars.Core.Service.ServiceLookup.Of(outcome.State, unit.Id).Hire));
    }

    /// <summary>Three human seats hire at once and the order does not favor the first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the shared capacity of a hex and the seeded order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every seat wins the one place for some seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThreeHumansHireAtOnceAndNoSeatIsFavored()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(false, 1, SeatKind.Human, SeatKind.Human, SeatKind.Human);
        MatchState ordered = state;
        foreach (MatchSeat seat in state.Seats)
        {
            ordered = HireOrders.Place(map, ordered, seat.Id, Raise(hex, 1)).State;
        }

        HashSet<SeatId> winners = [];
        for (uint seed = 1; seed <= 60; seed++)
        {
            HireOutcome outcome = HireFilling.Fill(map, ordered with { Seed = seed }, new SeededRandomSources());
            MatchUnit raised = Assert.Single(outcome.State.Units, unit => unit.IsMercenary);
            winners.Add(raised.Owner.Seat ?? throw new InvalidOperationException("Neutral raised a unit."));
            Assert.Equal(2, outcome.Seats.Count(row => row.Unfilled == 1));
            Assert.All(outcome.State.Seats.Where(seat => seat.Id != raised.Owner.Seat), seat => Assert.Equal(1000, seat.Credits));
        }

        Assert.Equal(3, winners.Count);
    }

    /// <summary>Fees use the global costs while capacity and options use the map being played.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the regional map rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fee follows the global upkeep, and the unit cost follows the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FeesUseGlobalCostsAndCapacityUsesTheMap()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(false, 4, SeatKind.Human, SeatKind.Ai);
        int capacity = 2 * state.Infrastructure[hex].UrbanCells;
        GameMap dearer = map with { Profile = map.Profile with { Rules = map.Profile.Rules with { InfantryCost = 3, ArmorCost = 5000 } } };

        HexHire hire = HireRules.Evaluate(dearer, state, One, hex, null)!;

        RaiseOption infantry = Assert.Single(hire.RaiseOptions, option => option.Type == UnitType.Infantry);
        Assert.Equal(3, infantry.UnitCost);
        Assert.Equal(MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, false), infantry.Fee);
        Assert.DoesNotContain(hire.RaiseOptions, option => option.Type == UnitType.Armor);
        Assert.Equal(capacity, hire.Capacity);
    }

    /// <summary>A Neutral unit in sight can be rehired once, and an order that cannot be filled is refunded.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the rehire cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A second order is refused, and a unit that moved away is refunded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARehireIsOrderedOnceAndRefundedWhenTheUnitIsGone()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(false, 1, SeatKind.Human, SeatKind.Ai);
        MatchUnit neutral = MercenaryFixture.Unit(state, Owner.Neutral, state.Seats[0].Code, UnitType.Infantry, hex, 70);
        MatchState withUnit = state with { Units = state.Units.Add(neutral) };
        var request = new HireRequest(HireKind.Rehire, hex, UnitType.Infantry, 1, neutral.Id);
        int fee = MercenaryPrices.Fee(HireKind.Rehire, MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, false));

        HireResult placed = HireOrders.Place(map, withUnit, One, request);

        Assert.Null(placed.Refusal);
        Assert.Equal(1000 - fee, placed.State.Seats[0].Credits);
        Assert.Equal(HireMessages.AlreadyOrdered, HireOrders.Place(map, placed.State, One, request).Refusal);
        MatchUnit given = HireFilling.Fill(map, placed.State, new SeededRandomSources()).State.Units.Single(unit => unit.Id == neutral.Id);
        Assert.Equal(Owner.Of(One), given.Owner);
        Assert.True(given.IsMercenary);
        MatchState gone = placed.State with { Units = [.. placed.State.Units.Where(unit => unit.Id != neutral.Id)] };
        HireOutcome refunded = HireFilling.Fill(map, gone, new SeededRandomSources());
        Assert.Equal(1000, refunded.State.Seats[0].Credits);
        Assert.Equal(1, refunded.Seats.Single().Unfilled);
    }
}
