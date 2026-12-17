using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of the pause before melee and of who is offered a battle.</summary>
/// <remarks>
/// <para>Purpose: The port's own rules for several humans, a seat that does not offer, the AI-only choice, fog and the checks of an answer, besides the exported cases.</para>
/// <para>When to use: Part of the targeted checks of the battle rules.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OfferTests
{
    private static readonly BattleSettings HumansAgainstAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private static readonly BattleSettings AllHumans = new(AiOnlyBattles.None, null, HumanBattles.Every);

    private static CombatScene Scene(SeatKind[] kinds, params (int Seat, int Hex)[] meetings) => Scene("caribbean", kinds, meetings);

    private static CombatScene Scene(string mapId, SeatKind[] kinds, params (int Seat, int Hex)[] meetings)
    {
        var scene = new CombatScene(kinds, mapId);
        foreach ((int seat, int hex) in meetings)
        {
            scene.Place(seat, UnitType.Infantry, scene.Land(hex));
            scene.Place(seat, UnitType.Armor, scene.Land(hex));
        }

        return scene;
    }

    private static PausedTurn Pause(CombatScene scene, RememberingRandomSources random) =>
        StrategicTurn.ResolveToMelee(scene.State, scene.Map, new Dictionary<SeatId, OrderSet>(), random, ImmutableHashSet<SeatId>.Empty);

    private static RememberingRandomSources Sources() => new(new SeededRandomSources());

    private static int Probes(RememberingRandomSources random) => random.Streams.Count(row => row.Stream.Purpose == RandomPurpose.BattlePlacement);

    [Fact]
    public void ATurnWithBattlesOffKeepsItsOneCombatStreamAndProbesNothing()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        RememberingRandomSources random = Sources();

        _ = StrategicTurn.Resolve(scene.State, scene.Map, new Dictionary<SeatId, OrderSet>(), random);

        Assert.Single(random.Streams, row => row.Stream.Purpose == RandomPurpose.Combat);
        Assert.Equal(0, Probes(random));
    }

    [Fact]
    public void ATurnThatOffersNothingContinuesOnItsOneCombatStreamAsAnUnpausedTurnDoes()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        RememberingRandomSources whole = Sources();
        TurnResult expected = StrategicTurn.Resolve(scene.State, scene.Map, new Dictionary<SeatId, OrderSet>(), whole, ImmutableHashSet<SeatId>.Empty);
        RememberingRandomSources split = Sources();
        PausedTurn pause = Pause(scene, split);
        Assert.False(BattleOffers.For(scene.Map, pause, BattleSettings.Off, split).Pauses);

        TurnResult result = StrategicTurn.Continue(pause, split);

        Assert.Equal(whole.Streams.Select(row => row.Stream), split.Streams.Select(row => row.Stream));
        Assert.Equal(whole.Streams.SelectMany(row => row.Values), split.Streams.SelectMany(row => row.Values));
        Assert.Equal(expected.State.Units, result.State.Units);
        Assert.Throws<InvalidOperationException>(() => StrategicTurn.Continue(pause, split));
    }

    [Fact]
    public void BattlesOffOffersNothingAndDrawsNothing()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);
        int streams = random.Streams.Count;

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, BattleSettings.Off, random);

        Assert.False(offers.Pauses);
        Assert.Empty(offers.Seats);
        Assert.Null(offers.AiOnly);
        Assert.Equal(streams, random.Streams.Count);
    }

    [Fact]
    public void AHumanIsOfferedAHexWhereItMeetsOneAiSide()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, HumansAgainstAi, random);

        Assert.True(offers.Pauses);
        Assert.Equal([scene.Land(5)], offers.Seats.Single().Offered);
        Assert.True(Probes(random) > 0);
    }

    [Fact]
    public void ASeatThatDoesNotOfferIsProbedAndGetsNoOffer()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        scene.Change(state => state with { Seats = [state.Seats[0] with { OffersBattles = false }, state.Seats[1]] });
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, HumansAgainstAi, random);

        Assert.True(Probes(random) > 0);
        Assert.False(offers.Pauses);
        Assert.Empty(offers.Seats.Single().Offered);
        Assert.Single(offers.Seats.Single().Rows);
    }

    [Fact]
    public void TwoHumansAreOfferedTheirHexOnlyWhenEveryHumanBattleIsOn()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));

        RememberingRandomSources unprobed = Sources();
        BattleOfferSet against = BattleOffers.For(scene.Map, Pause(scene, unprobed), HumansAgainstAi, unprobed);
        RememberingRandomSources random = Sources();
        BattleOfferSet every = BattleOffers.For(scene.Map, Pause(scene, random), AllHumans, random);

        Assert.False(against.Pauses);
        Assert.Equal(0, Probes(unprobed));
        Assert.Equal([scene.Land(5)], every.Seats[0].Offered);
        Assert.Equal([scene.Land(5)], every.Seats[1].Offered);
    }

    [Fact]
    public void AHexWithThreeOwnersIsListedButNotOffered()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai, SeatKind.Ai], (1, 5), (2, 5), (3, 5));
        RememberingRandomSources random = Sources();

        BattleOfferSet offers = BattleOffers.For(scene.Map, Pause(scene, random), HumansAgainstAi, random);

        Assert.False(offers.Pauses);
        Assert.Single(offers.Seats.Single().Rows);
        Assert.Equal(0, Probes(random));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    public void NoSeatIsOfferedAHexItCannotSee(int seats)
    {
        SeatKind[] kinds = [.. Enumerable.Repeat(SeatKind.Human, seats)];
        CombatScene scene = Scene("global", kinds, (1, 5), (2, 5));
        scene.Place(3, UnitType.Infantry, scene.Land(60));
        scene.Change(state => state with { Settings = state.Settings with { FogOfWar = true } });
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, AllHumans, random);

        Assert.Equal(seats, offers.Seats.Length);
        foreach (SeatOffer offer in offers.Seats)
        {
            SeatPerspective view = SeatPerspective.For(scene.Map, pause.StateAtMelee, offer.Seat);
            IReadOnlySet<HexCell> visible = view.Visible;
            Assert.All(offer.Rows, row => Assert.Contains(row.Candidate.Cell, visible));
        }
    }

    [Fact]
    public void WhenNoHumanPlaysTheAiOnlyChoiceTakesOneHexOfTwoAiSides()
    {
        CombatScene scene = Scene([SeatKind.Ai, SeatKind.Ai, SeatKind.Ai], (1, 5), (2, 5), (2, 9), (3, 9));
        var settings = new BattleSettings(AiOnlyBattles.Balanced, null, HumanBattles.HumanAgainstAi);
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, settings, random);
        BattleOfferSet none = BattleOffers.For(scene.Map, pause, BattleSettings.Off, random);

        Assert.True(offers.Pauses);
        Assert.Empty(offers.Seats);
        Assert.NotNull(offers.AiOnly?.Chosen);
        Assert.Equal(2, offers.AiOnly.Rows.Length);
        Assert.Single(offers.AiOnly.Rows, row => row.Eligible);
        Assert.False(none.Pauses);
    }

    [Fact]
    public void FinishingTwiceIsRefusedAndFinishingClearsTheBattleCounts()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        scene.Change(state => state with { FoughtThisTurn = [state.Seats[0].Id], BattlesThisTurn = 2 });
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);

        TurnResult result = StrategicTurn.Finish(pause, new HashSet<HexCell> { scene.Land(5) }, random);

        Assert.Empty(result.State.FoughtThisTurn);
        Assert.Equal(0, result.State.BattlesThisTurn);
        Assert.Equal(pause.CombatSeed, random.Streams.Last(row => row.Stream.Purpose == RandomPurpose.Combat).Stream.Seed);
        Assert.Throws<InvalidOperationException>(() => StrategicTurn.Finish(pause, new HashSet<HexCell>(), random));
    }

    [Fact]
    public void AnAnswerIsCheckedAgainstTheTurnThePhaseAndTheOfferedHexes()
    {
        CombatScene scene = Scene([SeatKind.Human, SeatKind.Ai], (1, 5), (2, 5));
        PausedTurn pause = Pause(scene, Sources());
        HexCell offered = scene.Land(5);
        HexCell other = scene.Land(6);

        Assert.Equal(BattleOffers.NothingPending, BattleOffers.Refusal(null, 1, MatchPhase.Resolving, [offered], offered));
        Assert.Equal(BattleOffers.TurnChanged, BattleOffers.Refusal(pause, pause.TurnNumber + 1, MatchPhase.Resolving, [offered], offered));
        Assert.Equal(BattleOffers.TurnChanged, BattleOffers.Refusal(pause, pause.TurnNumber, MatchPhase.Planning, [offered], offered));
        Assert.Equal(BattleOffers.NotACandidate, BattleOffers.Refusal(pause, pause.TurnNumber, MatchPhase.Resolving, [offered], other));
        Assert.Null(BattleOffers.Refusal(pause, pause.TurnNumber, MatchPhase.Resolving, [offered], offered));
        Assert.Null(BattleOffers.Refusal(pause, pause.TurnNumber, MatchPhase.Resolving, [offered], null));
    }

    [Fact]
    public void OfferedHexesWidenOnlyTheViewOfTheOfferedSeat()
    {
        CombatScene scene = Scene("global", [SeatKind.Human, SeatKind.Human], (1, 5));
        scene.Change(state => state with { Settings = state.Settings with { FogOfWar = true } });
        SeatId first = scene.State.Seats[0].Id;
        SeatPerspective view = SeatPerspective.For(scene.Map, scene.State, first);
        HexCell far = scene.Land(80);

        SeatPerspective widened = BattleOffers.Widen(view, [far]);

        IReadOnlySet<HexCell> before = view.Visible;
        IReadOnlySet<HexCell> visible = widened.Visible;
        IReadOnlySet<HexCell> explored = widened.Explored;
        Assert.DoesNotContain(far, before);
        Assert.Contains(far, visible);
        Assert.Contains(far, explored);
        Assert.Same(view, BattleOffers.Widen(view, []));
    }

    /// <summary>The view of an offered seat shows its offered hex as seen this turn, and no other seat's view changes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference adds the offered hexes to the visible and explored hexes of the offered seat's view while the offers are open.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The far hex is a visible sighting of this turn in the widened view and not in the plain one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewOfAnOfferedSeatShowsItsOfferedHexAsSeen()
    {
        CombatScene scene = Scene("global", [SeatKind.Human, SeatKind.Human], (1, 5));
        scene.Change(state => state with { Settings = state.Settings with { FogOfWar = true } });
        SeatId first = scene.State.Seats[0].Id;
        HexCell far = scene.Land(80);

        MatchView plain = MatchViewProjection.For(scene.Map, scene.State, first);
        MatchView widened = MatchViewProjection.For(scene.Map, scene.State, first, [far]);

        Assert.DoesNotContain(plain.HexSightings, row => row.Cell == far && row.IsVisible);
        Assert.Contains(widened.HexSightings, row => row.Cell == far && row.IsVisible && row.LastSeenTurn == scene.State.TurnNumber);
        Assert.Equal(plain.HexSightings, MatchViewProjection.For(scene.Map, scene.State, first, []).HexSightings);
    }
}
