using System.Collections.Immutable;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Tests how seat requests become seats.</summary>
/// <remarks>
/// <para>Purpose: Ports the seat and home cases of the reference's new match seats test, and covers the order, side codes, doctrine draws and the seed stream.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers, with several humans allowed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatResolutionTests
{
    /// <summary>The settings that every test uses.</summary>
    /// <remarks>
    /// <para>Purpose: A small match with the deathmatch rule.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly MatchSettings Settings = new(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false);

    /// <summary>Makes a request.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a list of seat requests into a match request.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static NewMatchRequest Request(uint? seed, params SeatRequest[] seats) => new(Settings, [.. seats], seed);

    /// <summary>Resolves seats with real random sources.</summary>
    /// <remarks>
    /// <para>Purpose: Uses seed 12345 unless told otherwise.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<MatchSeat> Resolve(GameMap map, params SeatRequest[] seats) =>
        SeatResolution.Resolve(map, Request(12345, seats), 12345, new SeededRandomSources());

    /// <summary>Four seats start in their own homes in the order given.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the four seats case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seats 1 to 4 with homes 1 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FourSeatsTakeTheirOwnHomes()
    {
        GameMap map = TestMaps.Create();

        ImmutableArray<MatchSeat> seats = Resolve(map, new(SeatKind.Human, "home3"), new(SeatKind.Ai, "home1"), new(SeatKind.Ai, "home4"), new(SeatKind.Ai, "home2"));

        Assert.Equal(["seat1", "seat2", "seat3", "seat4"], seats.Select(seat => seat.Id.ToString()));
        Assert.Equal(["home3", "home1", "home4", "home2"], seats.Select(seat => seat.Home.Id));
        Assert.Equal(["h1", "a1", "a2", "a3"], seats.Select(seat => seat.Code.ToString()));
    }

    /// <summary>Seats with no home take the first free homes in order.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the default home rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Homes 1 to 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeatsWithoutAHomeTakeTheFirstFreeOnes()
    {
        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(), new(SeatKind.Ai), new(SeatKind.Ai, "  "), new(SeatKind.Human, null));

        Assert.Equal(["home1", "home2", "home3"], seats.Select(seat => seat.Home.Id));
    }

    /// <summary>A seat with no home gets Antarctica only when nothing else is left, and a seat may still name it.</summary>
    /// <remarks>
    /// <para>Purpose: Antarctica is the first home of the global map and has no cities, so a match with default homes would end on turn 1.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The other homes go first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AntarcticaIsTheLastDefaultHome()
    {
        GameMap map = TestMaps.Create();
        map = map with { Homes = [map.Homes[0] with { Id = "Antarctica" }, map.Homes[1], map.Homes[2]] };

        ImmutableArray<MatchSeat> byDefault = Resolve(map, new(SeatKind.Human), new(SeatKind.Ai), new(SeatKind.Ai));
        ImmutableArray<MatchSeat> named = Resolve(map, new(SeatKind.Human, "Antarctica"), new(SeatKind.Ai));

        Assert.Equal(["home2", "home3", "Antarctica"], byDefault.Select(seat => seat.Home.Id));
        Assert.Equal(["Antarctica", "home2"], named.Select(seat => seat.Home.Id));
    }

    /// <summary>A named home that an earlier seat was given by default is a duplicate.</summary>
    /// <remarks>
    /// <para>Purpose: Seats are handled once, in order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ArgumentException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANamedHomeTakenByDefaultIsADuplicate() =>
        Assert.Throws<ArgumentException>(() => Resolve(TestMaps.Create(), new(SeatKind.Ai), new(SeatKind.Ai, "home1")));

    /// <summary>Three AI seats and no human start with seat 1 as an AI.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the observe case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Codes a1 to a3 and no human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllAiSeatsStartWithTheFirstAsSeatOne()
    {
        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(), new(SeatKind.Ai), new(SeatKind.Ai), new(SeatKind.Ai));

        Assert.Equal(SeatKind.Ai, seats[0].Kind);
        Assert.Equal(["a1", "a2", "a3"], seats.Select(seat => seat.Code.ToString()));
        Assert.DoesNotContain(seats, seat => seat.Kind == SeatKind.Human);
    }

    /// <summary>Human, AI, human keeps that order and has the codes h1, a1, h2.</summary>
    /// <remarks>
    /// <para>Purpose: Several humans are allowed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seats in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HumanAiHumanKeepsItsOrder()
    {
        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(), new(SeatKind.Human), new(SeatKind.Ai), new(SeatKind.Human));

        Assert.Equal([SeatKind.Human, SeatKind.Ai, SeatKind.Human], seats.Select(seat => seat.Kind));
        Assert.Equal(["h1", "a1", "h2"], seats.Select(seat => seat.Code.ToString()));
        Assert.Equal([1, 2, 3], seats.Select(seat => seat.Id.Number));
    }

    /// <summary>A count outside the map's limits is refused, and the message names the map and its maximum.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the unusable seat list case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: ArgumentException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountOutsideTheMapsLimitsIsRefused()
    {
        GameMap map = TestMaps.Create();

        ArgumentException tooMany = Assert.Throws<ArgumentException>(() => Resolve(map, [.. Enumerable.Repeat(new SeatRequest(SeatKind.Ai), 5)]));
        Assert.Contains("Test Map", tooMany.Message, StringComparison.Ordinal);
        Assert.Contains("2 to 4", tooMany.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => Resolve(map, new SeatRequest(SeatKind.Ai)));
        Assert.Throws<ArgumentException>(() => Resolve(map));
    }

    /// <summary>An unknown home and a repeated home are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the same region and unknown group cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: ArgumentException with readable text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownOrRepeatedHomeIsRefused()
    {
        GameMap map = TestMaps.Create();

        Assert.Contains("not a home region", Assert.Throws<ArgumentException>(() => Resolve(map, new(SeatKind.Ai, "home1"), new(SeatKind.Ai, "nowhere"))).Message, StringComparison.Ordinal);
        Assert.Contains("different home region", Assert.Throws<ArgumentException>(() => Resolve(map, new(SeatKind.Ai, "home1"), new(SeatKind.Ai, "home1"))).Message, StringComparison.Ordinal);
    }

    /// <summary>A human nickname is cleaned, a rejected one is stored as none, and an AI nickname equal to the short home name is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the nickname cases without a default text.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Scout, null, Grok, null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NicknamesAreCleanedAndNeverDefaulted()
    {
        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(),
            new(SeatKind.Human, Nickname: "  Scout "), new(SeatKind.Human, Nickname: "you"), new(SeatKind.Ai, Nickname: "Grok"), new(SeatKind.Ai, Nickname: "Home 4"));

        Assert.Equal(["Scout", null, "Grok", null], seats.Select(seat => seat.Nickname));
    }

    /// <summary>A human seat has no doctrine, and a chosen doctrine is kept.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the explicit choices.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null, then the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExplicitDoctrinesAreKept()
    {
        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(), new(SeatKind.Human, Doctrine: DoctrineChoice.Aggressive), new(SeatKind.Ai, Doctrine: DoctrineChoice.Cautious), new(SeatKind.Ai));

        Assert.Null(seats[0].Doctrine);
        Assert.Equal(new SeatDoctrine(DoctrineChoice.Cautious, Doctrine.Cautious), seats[1].Doctrine);
        Assert.Equal(new SeatDoctrine(DoctrineChoice.Balanced, Doctrine.Balanced), seats[2].Doctrine);
    }

    /// <summary>A doctrine choice outside the list is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The request comes from a client, so a number that names no choice must not reach the match.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An argument error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownDoctrineChoiceIsRefused() =>
        Assert.Throws<ArgumentException>(() => Resolve(TestMaps.Create(), new(SeatKind.Human), new(SeatKind.Ai, Doctrine: (DoctrineChoice)99)));

    /// <summary>A seat kind that is neither human nor AI.</summary>
    /// <remarks>
    /// <para>Purpose: The request comes from a client, and such a seat would share the side code of the first AI seat.</para>
    /// <para>When to use: Run it after a change to the request checks.</para>
    /// <para>Expected outcome: The request is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownSeatKindIsRefused() =>
        Assert.Throws<ArgumentException>(() => Resolve(TestMaps.Create(), new(SeatKind.Ai), new((SeatKind)99)));

    /// <summary>A turn limit that no match offers.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a new match stores only a listed limit, whatever settings the request carries.</para>
    /// <para>When to use: Run it after a change to how a match is created.</para>
    /// <para>Expected outcome: The match stores the default of 50 turns, and no limit for last side standing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewMatchStoresOnlyAnOfferedTurnLimit()
    {
        int? Stored(VictoryRule rule) => MatchSetup.Create(
            TestMaps.Create(),
            new NewMatchRequest(Settings with { Victory = new VictorySettings(rule, 1) }, [new(SeatKind.Human), new(SeatKind.Human)], 1),
            new SeededRandomSources()).Settings.Victory.TurnLimit;

        Assert.Equal(50, Stored(VictoryRule.MostCityHexesAtTurnLimit));
        Assert.Null(Stored(VictoryRule.LastSideStanding));
    }

    /// <summary>With seed 12345 a random doctrine is balanced, cautious and aggressive for seats 2 to 4.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gave these.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three doctrines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RandomDoctrinesFollowTheSeedWithAHumanFirst()
    {
        SeatRequest random = new(SeatKind.Ai, Doctrine: DoctrineChoice.Random);

        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(), new(SeatKind.Human), random, random, random);

        Assert.Equal([Doctrine.Balanced, Doctrine.Cautious, Doctrine.Aggressive], seats.Skip(1).Select(seat => seat.Doctrine?.Doctrine));
        Assert.All(seats.Skip(1), seat => Assert.Equal(DoctrineChoice.Random, seat.Doctrine?.Choice));
    }

    /// <summary>With seed 12345 and all seats AI a random doctrine is cautious, balanced and cautious for seats 1 to 3.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gave these.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three doctrines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RandomDoctrinesFollowTheSeedWithOnlyAiSeats()
    {
        SeatRequest random = new(SeatKind.Ai, Doctrine: DoctrineChoice.Random);

        ImmutableArray<MatchSeat> seats = Resolve(TestMaps.Create(), random, random, random);

        Assert.Equal([Doctrine.Cautious, Doctrine.Balanced, Doctrine.Cautious], seats.Select(seat => seat.Doctrine?.Doctrine));
    }

    /// <summary>A missing seed opens the game seed stream before the doctrine streams.</summary>
    /// <remarks>
    /// <para>Purpose: Replays a log in which the seed draw is 0.5.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seed 1073741824 and a doctrine stream seeded from it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingSeedOpensTheGameSeedStreamFirst()
    {
        uint seed = 1073741824;
        var replay = new ReplayRandomSources(RandomDrawLog.Parse(
            $$"""{"streams":[{"purpose":"gameSeed","seed":null,"skippedDraws":0},{"purpose":"doctrine","seed":{{seed + 104729u * 2}},"skippedDraws":0}],"draws":[[0,0.5],[1,0.9]]}"""));

        uint resolved = MatchSeed.Resolve(null, replay);
        ImmutableArray<MatchSeat> seats = SeatResolution.Resolve(
            TestMaps.Create(), Request(null, new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai, Doctrine: DoctrineChoice.Random)), resolved, replay);

        Assert.Equal(seed, resolved);
        Assert.Equal(Doctrine.Cautious, seats[1].Doctrine?.Doctrine);
        replay.AssertFinished();
        Assert.Equal(7u, MatchSeed.Resolve(7, replay));
    }
}
