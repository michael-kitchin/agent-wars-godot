using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests that a very large view fits the socket's line limit with room to spare.</summary>
/// <remarks>
/// <para>Purpose: A view grows from about 10 KB at the opening to about 0.4 MB late in a match, and to about 0.65 MB with the largest report, so this proves the 1 MB limit still leaves room then.</para>
/// <para>When to use: Runs with the host tests. It loads the global map, which has the most strategic hexes.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageSizeTests
{
    /// <summary>How many turns each march takes.</summary>
    /// <remarks>
    /// <para>Purpose: Longer than a walk across the global map.</para>
    /// <para>When to use: For the routes of the late view.</para>
    /// <para>Expected outcome: 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RouteTurns = 60;

    /// <summary>A build queue with every entry at its highest count.</summary>
    /// <remarks>
    /// <para>Purpose: A city's queue is as long in text as it can be.</para>
    /// <para>When to use: For every city of the late view.</para>
    /// <para>Expected outcome: Three entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<QueueEntry> FullQueue =
    [
        new(QueueItem.Fortification, BuildRules.MaxEntryCount),
        new(QueueItem.Infantry, BuildRules.MaxEntryCount),
        new(QueueItem.Armor, BuildRules.MaxEntryCount),
    ];

    /// <summary>A late view of a six-seat global match is below half the limit.</summary>
    /// <remarks>
    /// <para>Purpose: With fog on, a seat is also sent what it knows of every hex and enemy unit, so a late view with fog on is larger than one with fog off.</para>
    /// <para>When to use: Run it after a change to the view or to the line limit.</para>
    /// <para>Expected outcome: The encoded update is larger than the opening's and smaller than half of <see cref="SocketLimits.MaxLineBytes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LateViewIsBelowHalfTheLineLimit()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), MapCatalog.GlobalId);
        var settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        SeatList seats = SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        var request = new NewMatchRequest(settings, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind))], 1);
        MatchState opening = MatchSetup.Create(map, request, new SeededRandomSources());

        int first = EncodedSize(map, opening, seats);
        int late = EncodedSize(map, LateMatch(map, opening), seats);

        Assert.True(late > first, $"The late view takes {late} bytes and the opening {first}.");
        Assert.True(late < SocketLimits.MaxLineBytes / 2, $"The late view takes {late} bytes.");
    }

    /// <summary>A late view of a six-seat global match with a full combat report and damage in every city leaves a quarter of the limit free.</summary>
    /// <remarks>
    /// <para>Purpose: The report lists every unit in the match as lost, every hex as both gained and lost, and a row for every city of each kind, which is more than any real turn holds. A view over the limit would cut the client off, and every attempt to rejoin would fail the same way.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The encoded update stays under three quarters of the socket's line limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LateViewWithAFullCombatReportLeavesAQuarterOfTheLineLimit()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), MapCatalog.GlobalId);
        var settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        SeatList seats = SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        var request = new NewMatchRequest(settings, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind))], 1);
        MatchState opening = MatchSetup.Create(map, request, new SeededRandomSources());

        int late = EncodedSize(map, LateMatch(map, opening, withReport: true), seats);

        Assert.True(late < SocketLimits.MaxLineBytes * 3 / 4, $"The late view with a full combat report takes {late} bytes.");
    }

    /// <summary>A part of 200 lines of 280 characters outside the basic plane stays under the line limit.</summary>
    /// <remarks>
    /// <para>Purpose: An emoji is one character to the limit on a message and 12 bytes in JSON, so a full part is the largest line that the feed can send.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The encoded part is under three quarters of <see cref="SocketLimits.MaxLineBytes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFullPartOfMessagesStaysUnderTheLineLimit()
    {
        string text = string.Concat(Enumerable.Repeat("\U0001F600", 280));
        MessageLine[] lines = [.. Enumerable.Range(0, AgentWars.Host.Sessions.MessageFeed.PartSize).Select(_ => new MessageLine(new SeatId(1), new SeatId(2), text, 99))];

        int size = MessageCodec.Encode<HostMessage>(new MessagesUpdate(true, [.. lines])).Length;

        Assert.True(size > AgentWars.Host.Sessions.MessageFeed.PartSize * 280 * 12, $"The part takes {size} bytes.");
        Assert.True(size < SocketLimits.MaxLineBytes * 3 / 4, $"The part takes {size} bytes.");
    }

    /// <summary>The largest view, with five agreements of each other side, stays under the line limit.</summary>
    /// <remarks>
    /// <para>Purpose: The agreements are part of the view, which is sent again after every edit.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Twenty-five agreements add little, and the view with a full combat report stays under three quarters of <see cref="SocketLimits.MaxLineBytes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLargestViewWithAgreementsOfEveryOtherSideStaysUnderTheLineLimit()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), MapCatalog.GlobalId);
        var settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        SeatList seats = SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        var request = new NewMatchRequest(settings, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind))], 1);
        MatchState late = LateMatch(map, MatchSetup.Create(map, request, new SeededRandomSources()), withReport: true);
        MatchDiplomacy diplomacy = late.Diplomacy;
        foreach (Seat other in seats.Seats.Skip(1))
        {
            foreach (AgreementKind kind in Enum.GetValues<AgreementKind>())
            {
                diplomacy = AgreementRecords.Insert(diplomacy, new SideAgreement(0, other.Id, seats.Seats[0].Id, kind, 1, 12) { Status = AgreementStatus.Active }).Diplomacy;
            }
        }

        int without = EncodedSize(map, late, seats);
        int with = EncodedSize(map, late with { Diplomacy = diplomacy }, seats);

        Assert.True(with - without < 8 * 1024, $"Twenty-five agreements add {with - without} bytes.");
        Assert.True(with < SocketLimits.MaxLineBytes * 3 / 4, $"The view takes {with} bytes.");
    }

    /// <summary>A late view of every side and a full playback of a crowded turn stay under the limits of a seat's messages.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's view lists every unit, and its playback hides nothing, so both are bigger than a seat's. A message over the limit would cut the observer off. The playback has a row of each kind for every unit in the match, and a 40-hex path for the first thirty moves, because only ferries and their cargo have a path.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The view stays under three quarters of the line limit, and the playback under half of it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserversLateViewAndFullPlaybackStayUnderTheLimits()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), MapCatalog.GlobalId);
        var settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        SeatList seats = SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        var request = new NewMatchRequest(settings, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind))], 1);
        MatchState late = LateMatch(map, MatchSetup.Create(map, request, new SeededRandomSources()));
        ImmutableArray<SeatStatus> statuses = [.. seats.Seats.Select(seat => new SeatStatus(seat.Id, seat.Kind, seat.Nickname, SeatPhase.Planning))];
        HexCell[] path = [.. map.Hexes.Keys.Take(40)];
        TurnPlayback playback = new(60)
        {
            Moves = [.. late.Units.Select((unit, index) => new PlaybackMove(unit.Id, unit.Owner, path[0], path[^1], index < 30 ? [.. path] : []) { Carrier = unit.Id })],
            Flights = [.. late.Units.Select(unit => new PlaybackFlight(unit.Id, unit.Owner, path[0], path[^1], true, [unit.Id]) { Aboard = [unit.Id] })],
            Shots = [.. late.Units.Select(unit => new PlaybackShot(unit.Owner, path[0], path[^1], true))],
            Losses = [.. late.Units.Select(unit => new PlaybackLoss(PlaybackStage.Melee, unit.Id, unit.Owner, path[0]))],
        };

        int view = MessageCodec.Encode<HostMessage>(new ObserverViewUpdate(AllSidesView.For(map, late), null, statuses)).Length;
        int played = MessageCodec.Encode<HostMessage>(new TurnPlayed(playback)).Length;

        Assert.True(view < SocketLimits.MaxLineBytes * 3 / 4, $"The view of every side takes {view} bytes.");
        Assert.True(played < SocketLimits.MaxLineBytes / 2, $"The full playback takes {played} bytes.");
    }

    /// <summary>Measures the first seat's update.</summary>
    /// <remarks>
    /// <para>Purpose: Encodes the view and every seat's status the way the host sends them.</para>
    /// <para>When to use: For each state the test compares.</para>
    /// <para>Expected outcome: The length of the line in bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The global map.</param>
    /// <param name="state">The state to show.</param>
    /// <param name="seats">The seats of the match.</param>
    private static int EncodedSize(GameMap map, MatchState state, SeatList seats)
    {
        ImmutableArray<SeatStatus> statuses = [.. seats.Seats.Select(seat => new SeatStatus(seat.Id, seat.Kind, seat.Nickname, SeatPhase.Planning))];
        return MessageCodec.Encode<HostMessage>(new SeatViewUpdate(MatchViewProjection.For(map, state, seats.Seats[0].Id), statuses)).Length;
    }

    /// <summary>Makes a state in which the first seat has as much to see as a match can give it.</summary>
    /// <remarks>
    /// <para>Purpose: No short match reaches this state, so the test builds it: the seat holds and has explored every hex, every seat is at its unit caps, each of the seat's units is on a long march, and every city has a queue and a fortification.</para>
    /// <para>When to use: Once, for the late view.</para>
    /// <para>Expected outcome: A state for measuring only. The rules would not produce these positions and routes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The global map.</param>
    /// <param name="opening">The opening state.</param>
    /// <param name="withReport">Whether the seat also gets a full combat report and knows of damage in every city.</param>
    private static MatchState LateMatch(GameMap map, MatchState opening, bool withReport = false)
    {
        SeatId viewer = opening.Seats[0].Id;
        var owner = Owner.Of(viewer);
        ImmutableArray<HexCell> cells = [.. map.Hexes.Keys.Order()];
        ImmutableArray<HexCell> cities = [.. cells.Where(cell => map.Hexes[cell].Infrastructure.UrbanCells > 0)];
        UnitCaps caps = UnitCaps.ForSize(GameSize.Large);
        ImmutableArray<MatchUnit> units =
        [
            .. from seat in opening.Seats
               from type in Enum.GetValues<UnitType>()
               from number in Enumerable.Range(1, caps.For(type))
               select new MatchUnit(new UnitId(seat.Code, type, number), Owner.Of(seat.Id), cells[number % cells.Length], opening.Units[0].Origin, number),
        ];
        var intel = new SeatIntel(
            cells.ToImmutableSortedDictionary(cell => cell, _ => new HexIntel(false, 100)),
            units.Where(unit => unit.Owner != owner).ToImmutableSortedDictionary(unit => unit.Id, unit => new UnitIntel(unit.Id, unit.Owner, unit.Cell, true, 100, 102)));
        MatchState late = opening with
        {
            Units = units,
            Control = cells.ToImmutableSortedDictionary(cell => cell, _ => owner),
            StandingOrders = units.Where(unit => unit.Owner == owner).ToImmutableSortedDictionary(unit => unit.Id, unit => LongMarch(unit, [.. cells.Take(RouteTurns)])),
            Production = cities.ToImmutableSortedDictionary(cell => cell, _ => new HexProduction(FullQueue, 100, QueueItem.Armor)),
            FortifiedCells = cities.ToImmutableSortedDictionary(cell => cell, cell => ImmutableSortedSet.Create(cell)),
        };
        late = late with { Infrastructure = withReport ? cities.ToImmutableSortedDictionary(cell => cell, cell => map.Hexes[cell].Infrastructure with { UrbanCells = 0 }) : late.Infrastructure };
        return late.WithSeat(viewer, seat => seat with { Intel = intel, LastTurn = withReport ? FullReport(viewer, units, cells, cities) : null });
    }

    /// <summary>Makes a turn report with more in it than any turn can hold.</summary>
    /// <remarks>
    /// <para>Purpose: Every unit in the match is lost, every hex changes hands, and every city is bombed, hit by a missile of the seat and stripped.</para>
    /// <para>When to use: For the late view with a report.</para>
    /// <para>Expected outcome: A report for measuring only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewer">The seat that gets the report.</param>
    /// <param name="units">Every unit in the match.</param>
    /// <param name="cells">Every hex of the map.</param>
    /// <param name="cities">Every hex with a city.</param>
    private static TurnReport FullReport(SeatId viewer, ImmutableArray<MatchUnit> units, ImmutableArray<HexCell> cells, ImmutableArray<HexCell> cities)
    {
        var owner = Owner.Of(viewer);
        ImmutableArray<UnitLoss> losses = [.. units.Select(unit => new UnitLoss(unit.Id, unit.Owner, unit.Cell, LossCause.Melee, unit.Owner == owner ? Owner.Neutral : owner))];
        return new TurnReport(viewer, new ProductionReport(viewer, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], cells, [.. cells.Select(cell => new LostHex(cell, Owner.Neutral))])
        {
            Combat = new CombatReport
            {
                OwnLosses = [.. losses.Where(loss => loss.Owner == owner)],
                EnemyLosses = [.. losses.Where(loss => loss.Owner != owner)],
                Infrastructure = [.. cities.Select(cell => new InfrastructureLoss(cell, StrikeTarget.Urban, 9, 3, owner))],
                MissileStrikes = [.. cities.Select(cell => new MissileStrikeReport(owner, cell, 9, 2, 2, 5, new UnitId(units[0].Id.Side, UnitType.Missile, 1), cell))],
                Fortifications = [.. cities.Select(cell => new FortificationReport(cell, owner, 4, 6))],
                Ferries = [.. units.Where(unit => unit.Owner == owner && unit.Type == UnitType.Air).Select(unit => new FerryReport(unit.Id, unit.Cell, unit.Cell, [.. cities.Take(RouteTurns)]))],
                AirDrops = [.. units.Where(unit => unit.Owner == owner && unit.Type == UnitType.Air).Select(unit => new AirDropReport(unit.Id, unit.Cell, unit.Cell, true, [unit.Id]))],
                HeadOnHeld = [.. units.Where(unit => unit.Owner == owner).Select(unit => unit.Id)],
            },
        };
    }

    /// <summary>Gives a unit a march with a long route.</summary>
    /// <remarks>
    /// <para>Purpose: A view lists where each turn of a march ends, so long marches are the largest part of a late view.</para>
    /// <para>When to use: For each unit of the viewing seat.</para>
    /// <para>Expected outcome: A march that is under way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The marching unit.</param>
    /// <param name="turnEnds">Where each turn of the march ends.</param>
    private static StandingOrder LongMarch(MatchUnit unit, ImmutableArray<HexCell> turnEnds) =>
        new()
        {
            Unit = unit.Id,
            Owner = unit.Owner,
            Type = StandingOrderType.March,
            Status = StandingOrderStatus.EnRoute,
            Origin = unit.Cell,
            CreatedTurn = 10,
            Target = turnEnds[^1],
            TargetUnit = null,
            MaxDistance = null,
            AvoidsEnemies = true,
            Waypoints = [],
            WaypointIndex = 0,
            TurnEnds = turnEnds,
            TurnsRemaining = turnEnds.Length,
            NextMove = turnEnds[0],
        };
}
