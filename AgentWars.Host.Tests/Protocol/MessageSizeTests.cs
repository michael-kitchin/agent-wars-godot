using System.Collections.Immutable;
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
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests that a very large view fits the socket's line limit with room to spare.</summary>
/// <remarks>
/// <para>Purpose: A view grows from about 10 KB at the opening to about 0.4 MB late in a match, so this proves the 1 MB limit still leaves room then.</para>
/// <para>When to use: Runs with the host tests. It loads the global map, which has the most strategic hexes.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageSizeTests
{
    private const int RouteTurns = 60;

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
    private static MatchState LateMatch(GameMap map, MatchState opening)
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
        return late.WithSeat(viewer, seat => seat with { Intel = intel });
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
