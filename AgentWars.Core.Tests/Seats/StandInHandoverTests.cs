using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Seats;

/// <summary>Tests that a seat goes to the stand-in commander and comes back, and what the rest of the match sees of it.</summary>
/// <remarks>
/// <para>Purpose: Proves what a stand-in handover keeps and changes, which seats may be named, that an open battle keeps its shape, that a load turns the seat back into a human one, and that another seat's view differs only in the mark.</para>
/// <para>When to use: Run it after a change to the stand-in handover or to a rule that asks whose seat it is.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandInHandoverTests
{
    /// <summary>The first seat.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The second seat.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>The doctrine that the stand-in plays with.</summary>
    private static readonly SeatDoctrine Doctrine = new(DoctrineChoice.Cautious, AgentWars.Core.Seats.Doctrine.Cautious);

    /// <summary>Makes a match whose first seat has a name, credits, a callback, a standing order and a draft.</summary>
    private static (GameMap Map, MatchState State) Prepared(params SeatKind[] kinds)
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(kinds);
        MatchUnit unit = match.Units.First(candidate => candidate.Owner == Owner.Of(One));
        var order = new StandingOrder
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
        MatchState named = match.WithSeat(One, seat => seat with { Nickname = "Ada", Credits = 77 }) with
        {
            StandingOrders = match.StandingOrders.SetItem(unit.Id, order),
            Diplomacy = match.Diplomacy with { Drafts = [new MessageDraft(One, Two, "unsent")] },
        };
        return (map, named);
    }

    /// <summary>The stand-in plays the seat as an AI seat that belongs to a person.</summary>
    [Fact]
    public void HandingASeatToTheStandInMakesItAnAiSeatThatCountsAsHuman()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);

        MatchSeat seat = SeatHandover.ToStandIn(match, One, Doctrine).Seats[0];

        Assert.Equal((SeatKind.Ai, true, true, Doctrine, null), (seat.Kind, seat.IsStandIn, seat.CountsAsHuman, seat.Doctrine, seat.Commander));
    }

    /// <summary>The seat keeps the player's name, credits, standing orders, units and unsent messages.</summary>
    [Fact]
    public void HandingASeatToTheStandInKeepsTheNameOrdersAndDrafts()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);

        MatchState after = SeatHandover.ToStandIn(match, One, Doctrine);

        Assert.Equal(("Ada", 77, null), (after.Seats[0].Nickname, after.Seats[0].Credits, after.Seats[0].FormerPlayer));
        Assert.Equal(match.StandingOrders, after.StandingOrders);
        Assert.Equal(match.Units, after.Units);
        Assert.Equal("unsent", Assert.Single(after.Diplomacy.Drafts).Text);
    }

    /// <summary>The seat comes back as it left, with no promise of the stand-in held.</summary>
    [Fact]
    public void GivingTheSeatBackRestoresTheHumanSeatAndKeepsTheOrdersAndDrafts()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);
        MatchState away = SeatHandover.ToStandIn(match, One, Doctrine).WithSeat(One, seat => seat with { Memory = seat.Memory with { Callbacks = [new CallbackSubscription("unit_destroyed", "{}", 1)] } });

        MatchState back = SeatHandover.FromStandIn(away, One);

        MatchSeat seat = back.Seats[0];
        Assert.Equal((SeatKind.Human, false, "Ada", null, 0), (seat.Kind, seat.IsStandIn, seat.Nickname, seat.Doctrine, seat.Memory.Callbacks.Length));
        Assert.Equal(match.StandingOrders, back.StandingOrders);
        Assert.Equal("unsent", Assert.Single(back.Diplomacy.Drafts).Text);
    }

    /// <summary>The stand-in starts with the new contacts that the player's last turn wrote, and the player gets back those of the stand-in's turns.</summary>
    /// <remarks>
    /// <para>Purpose: A turn writes the new contacts of a human seat that nobody leads, so the first evaluation of the stand-in reads what its player's turn saw. The contacts are not a promise, so the return keeps them too.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same contacts after the hand-over in each direction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNewContactsGoToTheStandInAndBack()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);
        UnitId seen = match.Units.First(unit => unit.Owner == Owner.Of(Two)).Id;
        MatchState noted = match.WithSeat(One, seat => seat with { Memory = seat.Memory with { NewContacts = [seen] } });

        MatchState away = SeatHandover.ToStandIn(noted, One, Doctrine);
        MatchState back = SeatHandover.FromStandIn(away, One);

        Assert.Equal([seen], away.Seats[0].Memory.NewContacts);
        Assert.Equal([seen], back.Seats[0].Memory.NewContacts);
    }

    /// <summary>Only an active human seat goes to the stand-in.</summary>
    [Fact]
    public void AnAiSeatAStandInSeatAndAKnockedOutSeatCannotGoToTheStandIn()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai, SeatKind.Human);
        MatchState knocked = match.WithSeat(new SeatId(3), seat => seat with { Knockout = new SeatKnockout(1, null, []) });
        MatchState away = SeatHandover.ToStandIn(match, One, Doctrine);

        Assert.Throws<ArgumentException>(() => SeatHandover.ToStandIn(match, Two, Doctrine));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToStandIn(away, One, Doctrine));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToStandIn(knocked, new SeatId(3), Doctrine));
    }

    /// <summary>Only a seat that the stand-in plays comes back through the stand-in's door.</summary>
    [Fact]
    public void AHumanSeatAndAnOrdinaryAiSeatCannotComeBackFromTheStandIn()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);

        Assert.Throws<ArgumentException>(() => SeatHandover.FromStandIn(match, One));
        Assert.Throws<ArgumentException>(() => SeatHandover.FromStandIn(match, Two));
    }

    /// <summary>A person who left for good is not given back through the stand-in, and the stand-in's seat is not given back as that.</summary>
    [Fact]
    public void ASeatThatTheStandInPlaysCannotBeGivenBackAsAFormerPlayerSeat()
    {
        (_, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);
        MatchState away = SeatHandover.ToStandIn(match, One, Doctrine).WithSeat(One, seat => seat with { FormerPlayer = new FormerPlayer("Ada") });

        Assert.Throws<ArgumentException>(() => SeatHandover.ToHuman(away, One));
    }

    /// <summary>A battle against an AI side keeps its shape while the stand-in plays the seat, and when the player returns.</summary>
    [Fact]
    public void ABattleKeepsItsShapeAcrossAHandoverToTheStandInAndBack()
    {
        (GameMap map, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = HandoverWorld.Fight(map, match);

        MatchState away = SeatHandover.ToStandIn(fighting, One, Doctrine);
        MatchState back = SeatHandover.FromStandIn(away, One);

        Assert.Equal((BattleShape.WithHuman, fighting.Battle!.Parties, fighting.Battle.Parties), (away.Battle!.Parties.Shape, away.Battle.Parties, back.Battle!.Parties));
    }

    /// <summary>A battle between two humans is still one between two humans while one of them is played by the stand-in.</summary>
    [Fact]
    public void ABattleBetweenTwoHumansStaysSoWhileTheStandInPlaysOne()
    {
        (GameMap map, MatchState match) = Prepared(SeatKind.Human, SeatKind.Human);
        MatchState fighting = HandoverWorld.Fight(map, match);

        MatchState away = SeatHandover.ToStandIn(fighting, Two, Doctrine);

        Assert.Equal(fighting.Battle!.Parties, away.Battle!.Parties);
    }

    /// <summary>A load turns a seat that the stand-in played into a human seat that anyone may claim, and keeps its unsent messages.</summary>
    [Fact]
    public void ALoadTurnsAStandInSeatBackIntoAHumanSeat()
    {
        (GameMap map, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);
        MatchState away = SeatHandover.ToStandIn(match, One, Doctrine);

        MatchState loaded = LoadedStates.Prepare(map, away, [], []);

        MatchSeat seat = loaded.Seats[0];
        Assert.Equal((SeatKind.Human, false, "Ada"), (seat.Kind, seat.IsStandIn, seat.Nickname));
        Assert.Equal("unsent", Assert.Single(loaded.Diplomacy.Drafts).Text);
    }

    /// <summary>Another seat's view shows a stand-in seat as human, and differs from the view before the handover only in the mark.</summary>
    [Fact]
    public void AnotherSeatsViewDiffersOnlyInTheMarkAfterAHandover()
    {
        (GameMap map, MatchState match) = Prepared(SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        MatchState away = SeatHandover.ToStandIn(match, One, Doctrine);

        MatchView before = MatchViewProjection.For(map, match, Two);
        MatchView after = MatchViewProjection.For(map, away, Two);

        Assert.Equal(before.Seats, [.. after.Seats.Select(seat => seat with { IsStandIn = false })]);
        Assert.Equal((false, true), (before.Seats[0].IsStandIn, after.Seats[0].IsStandIn));
    }

    /// <summary>The view of every side shows the stand-in seat as human too.</summary>
    [Fact]
    public void TheViewOfEverySideShowsAStandInSeatAsHuman()
    {
        (GameMap map, MatchState match) = Prepared(SeatKind.Human, SeatKind.Ai);

        SeatSummary row = AllSidesView.For(map, SeatHandover.ToStandIn(match, One, Doctrine)).Seats[0];

        Assert.Equal((SeatKind.Human, true), (row.Kind, row.IsStandIn));
    }

    /// <summary>A hex between a stand-in seat and an AI side is offered to the stand-in seat under the battles of humans against AI sides.</summary>
    [Fact]
    public void AHexBetweenAStandInSeatAndAnAiSideIsOffered()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai], "caribbean");
        scene.Place(1, UnitType.Infantry, scene.Land(5));
        scene.Place(2, UnitType.Infantry, scene.Land(5));
        MatchState away = SeatHandover.ToStandIn(scene.State, One, Doctrine);
        var random = new RememberingRandomSources(new SeededRandomSources());
        PausedTurn pause = StrategicTurn.ResolveToMelee(away, scene.Map, new Dictionary<SeatId, AgentWars.Core.Orders.OrderSet>(), random, ImmutableHashSet<SeatId>.Empty);

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.HumanAgainstAi), random);

        Assert.Equal([scene.Land(5)], offers.Seats.Single().Offered);
        Assert.Null(offers.AiOnly);
    }
}
