using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Memories;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds the states that the storage tests write and read.</summary>
/// <remarks>
/// <para>Purpose: Gives every member of the state a value that varies between samples, with hand-made values where a played match does not reach them. The hand-made values satisfy the table checks.</para>
/// <para>When to use: By the storage tests.</para>
/// <para>Expected outcome: Each sample is a map and a state on it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StoredStates
{
    /// <summary>The maps that were loaded, by ID.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, and many tests share one.</para>
    /// <para>When to use: By <see cref="Map"/>.</para>
    /// <para>Expected outcome: One entry for each map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ConcurrentDictionary<string, GameMap> Maps = new(StringComparer.Ordinal);

    /// <summary>Loads a map once and reuses it.</summary>
    /// <remarks>
    /// <para>Purpose: Loading the global map is slow.</para>
    /// <para>When to use: By the tests of storage.</para>
    /// <para>Expected outcome: The same map for the same ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    public static GameMap Map(string mapId) => Maps.GetOrAdd(mapId, id => GameMapLoader.Load(PackFolder.Root(), id));

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from a real opening.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: The state of turn one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    /// <param name="settings">The match settings.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="seats">The seats to ask for.</param>
    public static MatchState Start(string mapId, MatchSettings settings, uint seed, params SeatRequest[] seats) =>
        MatchSetup.Create(Map(mapId), new NewMatchRequest(settings, [.. seats], seed), new SeededRandomSources());

    /// <summary>Gives the match settings of the usual opening.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fog and victory choices in one place.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Small size with the given fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog of war is on.</param>
    public static MatchSettings Settings(bool fog) => new(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog);

    /// <summary>Lists every sample state.</summary>
    /// <remarks>
    /// <para>Purpose: One list for the round trip and the coverage tests.</para>
    /// <para>When to use: By the storage tests.</para>
    /// <para>Expected outcome: Named samples, each with its map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<(string Name, GameMap Map, MatchState State)> All() =>
    [
        ("six seats opening", Map("global"), SixSeats()),
        ("knocked out seat", Map("global"), KnockedOut()),
        ("orders, fog, hires and reports", Map("global"), Busy()),
        ("ended match", Map("global"), Ended()),
        ("ended with no winner", Map("caribbean"), EndedWithoutWinner()),
        ("two seats on another map", Map("caribbean"), TwoSeats()),
        ("a battle with a human", Map("global"), HumanBattle()),
        ("a battle between two parties", Map("caribbean"), TwoPartyBattle()),
        ("a battle that went quiet", Map("caribbean"), QuietBattle()),
    ];

    /// <summary>The opening of a match with six seats, fog of war and every doctrine choice.</summary>
    /// <remarks>
    /// <para>Purpose: The largest opening.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Six seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState SixSeats() => Start(
        "global", Settings(true), 12345,
        new SeatRequest(SeatKind.Human, Nickname: "Ada"), new SeatRequest(SeatKind.Ai, Doctrine: DoctrineChoice.Aggressive),
        new SeatRequest(SeatKind.Human, Doctrine: DoctrineChoice.Cautious), new SeatRequest(SeatKind.Ai, Doctrine: DoctrineChoice.Random),
        new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai));

    /// <summary>Makes a battle on the first strategic hex of the map that has plains, with a few sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the storage tests a battle whose cells are real, without playing a match to one. The two samples differ in every member, so the coverage test sees each vary.</para>
    /// <para>When to use: By <see cref="HumanBattle"/> and <see cref="TwoPartyBattle"/>.</para>
    /// <para>Expected outcome: A battle with sub-units of two owners, one of them carried.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="parties">The two sides.</param>
    /// <param name="first">The unit of the first side.</param>
    /// <param name="second">The unit of the other side.</param>
    /// <param name="variant">Whether to make the second sample, which differs in every member.</param>
    private static Battle SampleBattle(GameMap map, BattleParties parties, UnitId first, UnitId second, bool variant)
    {
        HexCell hex = map.Hexes.Values.First(candidate => candidate.Terrain == TerrainKind.Plains).Cell;
        BattleArea area = BattleArea.For(map, hex);
        HexCell[] cells = [.. area.Core.Take(5)];
        UnitType type = variant ? UnitType.Armor : UnitType.Infantry;
        List<SubUnit> subUnits =
        [
            new(new SubUnitId(first, 1), parties.Lead, type, cells[0]) { Origin = new UnitOrigin(hex, variant ? cells[1] : null, variant ? TerrainKind.Arctic : TerrainKind.Plains, variant) },
            new(new SubUnitId(first, 2), parties.Lead, UnitType.Infantry, cells[1]) { EmbarkedOn = new SubUnitId(first, 1), IsMercenary = true },
            new(new SubUnitId(second, 1), parties.Opposing, UnitType.Infantry, cells[2]),
        ];
        if (variant)
        {
            subUnits.Add(new SubUnit(new SubUnitId(second, 2), parties.Opposing, UnitType.Naval, cells[4]));
        }

        return new Battle(BattleId.For(hex, variant ? 6 : 3, 2), hex, variant ? 6 : 3, parties, [.. subUnits])
        {
            TerrainKinds = variant ? BattleTerrain.ForArea(map, area).Remove(cells[4]) : BattleTerrain.ForArea(map, area),
            Urban = variant ? [cells[0], cells[3], cells[4]] : [cells[0], cells[3]],
            Airports = variant ? [cells[0], cells[3]] : [cells[0]],
            Seaports = variant ? [cells[4]] : [cells[3], cells[4]],
            Rubble = variant ? [cells[2], cells[3]] : [cells[3]],
            FortificationOwners = variant ? ImmutableSortedDictionary<HexCell, Owner>.Empty.Add(cells[4], parties.Lead) : ImmutableSortedDictionary<HexCell, Owner>.Empty.Add(cells[3], parties.Lead).Add(cells[4], parties.Opposing),
            InitialPlaced = variant ? ImmutableSortedDictionary<UnitId, int>.Empty.Add(first, 8) : ImmutableSortedDictionary<UnitId, int>.Empty.Add(first, 2).Add(second, 1),
            QuietBeatStreak = variant ? 2 : null,
            LastBeatActivity = variant ? new BeatActivity(5, 3, 0, true) : null,
        };
    }

    /// <summary>A match that is in the middle of a battle that a human fights, with the battle options on.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the battle members with one value, the human shape, a weather and the options, and a seat that does not want to be offered battles.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: A state with a battle, a baseline and a stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState HumanBattle()
    {
        GameMap map = Map("global");
        MatchState state = SixSeats();
        UnitId human = state.Units.First(unit => unit.Owner.Seat == new SeatId(1)).Id;
        UnitId other = state.Units.First(unit => unit.Owner.Seat == new SeatId(2)).Id;
        Battle battle = SampleBattle(map, new BattleParties(Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), BattleShape.WithHuman), human, other, false);
        CallbackSubscription callback = new("unit_destroyed", "{\"side\":\"enemy\"}", 1);
        return (state with
        {
            Settings = state.Settings with { Battles = new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Every) },
            Battle = battle with
            {
                Beat = 4,
                Weather = WeatherState.Rain,
                WeatherLevel = BonusLevel.Low,
                TerrainBonus = true,
                TechLevel = BonusLevel.High,
            },
            TransportBaseline = [new TransportLink(human, other)],
            CallbackStash = new CallbackStash([new SeatCallbacks(new SeatId(2), [callback])]),
            FoughtThisTurn = [new SeatId(1)],
            BattlesThisTurn = 1,
            PreviousHexes = ImmutableSortedDictionary<UnitId, HexCell>.Empty.Add(human, state.Units.First(unit => unit.Id == other).Cell),
        }).WithSeat(new SeatId(3), seat => seat with { OffersBattles = false });
    }

    /// <summary>A match that is in the middle of a battle between two parties, ended by a limit, with other battle options.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the battle members a second value: the two-party shape, a quiet streak, an end reason, no weather and a different stash.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: A state with a battle, two baseline links and a stash of two seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState TwoPartyBattle()
    {
        GameMap map = Map("caribbean");
        MatchState state = TwoSeats();
        UnitId first = state.Units.First(unit => unit.Owner.Seat == new SeatId(2)).Id;
        UnitId second = state.Units.First(unit => unit.Owner.Seat == new SeatId(1)).Id;
        Battle battle = SampleBattle(map, new BattleParties(Owner.Of(new SeatId(2)), Owner.Neutral, BattleShape.TwoParty), first, second, true);
        CallbackSubscription one = new("turn_start", "{}", 2);
        CallbackSubscription two = new("hex_captured", "{\"hex\":\"x\"}", 3);
        return state with
        {
            Settings = state.Settings with { Battles = new BattleSettings(AiOnlyBattles.Random, null, HumanBattles.HumanAgainstAi) },
            Battle = battle with { EndReason = BattleEndReason.BeatLimit },
            TransportBaseline = [new TransportLink(first, second), new TransportLink(second, first)],
            CallbackStash = new CallbackStash([new SeatCallbacks(new SeatId(2), [one, two]), new SeatCallbacks(new SeatId(1), [])]),
            FoughtThisTurn = [new SeatId(2)],
            BattlesThisTurn = 2,
            PreviousHexes = ImmutableSortedDictionary<UnitId, HexCell>.Empty.Add(first, state.Units.First(unit => unit.Id == second).Cell).Add(second, state.Units.First(unit => unit.Id == first).Cell),
        };
    }

    /// <summary>The battle between two parties after a beat with no fighting.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the beat activity and the end reason a second value.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: A state whose battle ended quietly after a streak of three.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState QuietBattle()
    {
        MatchState state = TwoPartyBattle();
        return state with { Battle = state.Battle! with { QuietBeatStreak = 3, LastBeatActivity = new BeatActivity(8, 0, 4, false), EndReason = BattleEndReason.Quiet } };
    }

    /// <summary>The opening of a match with two seats on the Caribbean map.</summary>
    /// <remarks>
    /// <para>Purpose: A second map, seed and size of state.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Two seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState TwoSeats() => Start(
        "caribbean", new MatchSettings(GameSize.Medium, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30), false) { Bonuses = new MatchBonuses(BonusLevel.High, BonusLevel.Off, BonusLevel.Low, BonusLevel.Low, 12), Diplomacy = new DiplomacySettings { AiMessages = false, Agreements = new AgreementOptions(AgreementAllowance.Off, AgreementAllowance.Exclusive, AgreementAllowance.Unlimited, AgreementAllowance.Off, AgreementAllowance.Exclusive), KnockedOutMayMessage = true, RevealDirectMessages = true } }, uint.MaxValue - 5,
        new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai));

    /// <summary>A state with a knocked-out seat, paused queues, a kept item and stored points.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the members that an opening leaves empty: knockouts, sequences, production, neutral control and mercenaries.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: A state in the middle of a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState KnockedOut()
    {
        GameMap map = Map("global");
        MatchState state = SixSeats();
        ImmutableArray<HexCell> land = [.. map.Hexes.Values.Where(hex => hex.Terrain != TerrainKind.Water).Select(hex => hex.Cell).Take(6)];
        MatchUnit mercenary = state.Units.First(unit => unit.Owner.Seat is not null && unit.Type != UnitType.Missile);
        MatchUnit[] units = [.. state.Units];
        int mercenaryIndex = Array.IndexOf(units, mercenary);
        MatchUnit plain = units.First(unit => unit.Id != mercenary.Id && unit.Origin.Country is not null);
        units[Array.IndexOf(units, plain)] = plain with { Origin = plain.Origin with { Country = null } };
        units[mercenaryIndex] = mercenary with { FormedTurn = 7, IsMercenary = true, Origin = mercenary.Origin with { Country = new BirthCountry("Atlantis", "AT"), Area = new OriginArea("at-1", "Northern Atlantis", "AT", "AT-N") } };
        MatchState changed = state with
        {
            Units = [.. units],
            TurnNumber = 12,
            Phase = MatchPhase.Resolving,
            Diplomacy = MatchDiplomacy.Empty with { LimitNotes = [new AgreementLimitNote(new SeatId(3), 10, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.CeasefireInPlace, new SeatId(5), 2)])] },
            Control = state.Control.SetItem(land[0], Owner.Neutral).SetItem(land[1], Owner.Of(new SeatId(2))).Remove(land[2]),
            Production = state.Production
                .SetItem(land[0], new HexProduction([new QueueEntry(QueueItem.Infantry, 2), new QueueEntry(QueueItem.Fortification, 1), new QueueEntry(QueueItem.Credits, 4)], 5, QueueItem.Armor))
                .SetItem(land[1], new HexProduction([new QueueEntry(QueueItem.Naval, 1)], 0, null))
                .SetItem(land[3], new HexProduction([], 9, null)),
        };
        return changed
            .WithSeat(new SeatId(2), seat => seat with
            {
                Credits = 410,
                Knockout = new SeatKnockout(9, new SeatId(1), [SeatOutReason.HomeControl, SeatOutReason.NoCityHexes]),
                Place = 4,
                PausedQueues = [land[0], land[1]],
                Sequences = seat.Sequences.SetItem(UnitType.Armor, new UnitSequence(7, 9)).SetItem(UnitType.Air, new UnitSequence(0, 3)),
            })
            .WithSeat(new SeatId(3), seat => seat with { Credits = 0, Knockout = new SeatKnockout(10, null, [SeatOutReason.HomeCitiesDestroyed]), Place = 5 });
    }

    /// <summary>A mid-match state that has orders of every type and status, fog, hires of both kinds, fortified and damaged cells, units aboard and reports.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the members that a played match does not, with values that satisfy the table checks.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: A state with every list filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState Busy()
    {
        GameMap map = Map("global");
        MatchState state = KnockedOut();
        HexCell[] land = [.. map.Hexes.Values.Where(hex => hex.Terrain != TerrainKind.Water).Select(hex => hex.Cell).Skip(10).Take(8)];
        MatchUnit[] own = [.. state.Units.Where(unit => unit.Owner.Seat is not null && !unit.IsMercenary).Take(7)];
        MatchUnit dismissed = state.Units.Where(unit => unit.Owner.Seat is not null && !unit.IsMercenary).Skip(7).First();
        MatchUnit neutral = dismissed with { Owner = Owner.Neutral };
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == dismissed.Id ? neutral : unit)] };
        (StandingOrderType, StandingOrderStatus)[] kinds =
        [
            (StandingOrderType.Defend, StandingOrderStatus.Holding), (StandingOrderType.March, StandingOrderStatus.EnRoute),
            (StandingOrderType.Pursue, StandingOrderStatus.Closing), (StandingOrderType.Patrol, StandingOrderStatus.Patrolling),
            (StandingOrderType.HoldFire, StandingOrderStatus.Blocked), (StandingOrderType.March, StandingOrderStatus.Contact),
            (StandingOrderType.Pursue, StandingOrderStatus.TargetOutOfRange),
        ];
        var orders = new List<StandingOrder>();
        for (int index = 0; index < own.Length; index++)
        {
            bool pursues = kinds[index].Item1 == StandingOrderType.Pursue;
            orders.Add(new StandingOrder
            {
                Unit = own[index].Id,
                Owner = own[index].Owner,
                Type = kinds[index].Item1,
                Status = kinds[index].Item2,
                Origin = own[index].Cell,
                CreatedTurn = 2 + index,
                Target = pursues || index == 4 ? null : land[index],
                TargetUnit = pursues ? neutral.Id : null,
                MaxDistance = index % 2 == 0 ? 3 + index : null,
                AvoidsEnemies = index % 3 == 0,
                EngagesEnRoute = index == 1,
                Waypoints = kinds[index].Item1 == StandingOrderType.Patrol ? [land[4], land[5], land[6]] : [],
                WaypointIndex = kinds[index].Item1 == StandingOrderType.Patrol ? 2 : 0,
                TurnEnds = index == 1 ? [land[2], land[3]] : [],
                TurnsRemaining = index == 1 ? 2 : 0,
                NextMove = index == 1 ? land[2] : null,
                RouteSegments = index == 1 ? [[own[index].Cell, land[2]], [land[2], land[3]]] : index == 3 ? [[own[index].Cell, land[2], land[3]]] : [],
            });
        }

        IGrouping<HexCell, HexCell>[] urbanByParent = [.. map.TacticalCells.Where(pair => pair.Value.IsUrban).Select(pair => pair.Key).Order()
            .GroupBy(cell => map.Profile.Resolutions.StrategicParentOf(cell)).Where(group => group.Count() >= 2).Take(2)];
        HexCell parentA = urbanByParent[0].Key;
        HexCell parentB = urbanByParent[1].Key;
        HexCell[] fortifiedA = [.. urbanByParent[0].Take(2)];
        HexCell fortifiedB = urbanByParent[1].First();
        UnitIntel seen = new(neutral.Id, Owner.Neutral, land[7], true, 5, 9);
        UnitIntel stale = new(own[0].Id, Owner.Of(new SeatId(4)), land[6], false, 3, 12);
        TurnReport report = new(
            new SeatId(1),
            new ProductionReport(
                new SeatId(1), ImmutableSortedDictionary<UnitType, int>.Empty.Add(UnitType.Infantry, 2).Add(UnitType.Armor, 1), [UnitType.Air, UnitType.Naval], 3, 40,
                [new QueuePause(land[0], [QueuePauseReason.Occupation, QueuePauseReason.UnitCap]), new QueuePause(land[1], [QueuePauseReason.AllCellsFortified])]),
            2, 1, 30, [own[1].Id, own[2].Id], [land[3], land[4]], [new LostHex(land[1], null), new LostHex(land[2], Owner.Of(new SeatId(3)))]) { Combat = Fought(own, land) };
        MatchState busy = state with
        {
            StandingOrders = orders.ToImmutableSortedDictionary(order => order.Unit, order => order),
            Infrastructure = state.Infrastructure.SetItem(land[0], new HexInfrastructure(5, 1, 0)).SetItem(land[1], new HexInfrastructure(0, 0, 2)),
            FortifiedCells = ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>>.Empty.Add(parentA, [.. fortifiedA]).Add(parentB, [fortifiedB]),
        };
        return WithCargo(Damaged(map, busy, [.. fortifiedA, fortifiedB]))
            .WithSeat(new SeatId(1), seat => seat with
            {
                NextHireNumber = 6,
                HireOrders = [new HireOrder(3, HireKind.Raise, land[0], UnitType.Infantry, 4, 120, null), new HireOrder(5, HireKind.Rehire, land[1], UnitType.Armor, 1, 80, neutral.Id)],
                Intel = new SeatIntel(
                    ImmutableSortedDictionary<HexCell, HexIntel>.Empty.Add(land[0], new HexIntel(true, 6)).Add(land[1], new HexIntel(false, 2)),
                    ImmutableSortedDictionary<UnitId, UnitIntel>.Empty.Add(seen.Unit, seen).Add(stale.Unit, stale)),
                LastTurn = report,
            })
            .WithSeat(new SeatId(2), seat => seat with { NextHireNumber = 2 })
            .WithSeat(new SeatId(3), seat => seat with
            {
                LastTurn = new TurnReport(new SeatId(3), new ProductionReport(new SeatId(3), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []),
            })
            .WithSeat(new SeatId(4), seat => seat with { Memory = StoredMemories.Rich(own, land) })
            .WithSeat(new SeatId(6), seat => seat with { Memory = StoredMemories.Variant(own, land) })
            .WithSeat(new SeatId(5), seat => seat with { Doctrine = null, Memory = StoredMemories.Minimal(land) });
    }

    /// <summary>Damages three cells, so that each kind of feature is kept by one cell and lost by another.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the damaged cells, including one that is still urban.</para>
    /// <para>When to use: By <see cref="Busy"/>.</para>
    /// <para>Expected outcome: Three cells of rubble that are not fortified.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="fortified">The fortified cells, which cannot be rubble.</param>
    private static MatchState Damaged(GameMap map, MatchState state, HexCell[] fortified)
    {
        KeyValuePair<HexCell, TacticalCell>[] cells = [.. map.TacticalCells.Where(pair => !fortified.Contains(pair.Key)).OrderBy(pair => pair.Key)];
        HexCell[] airports = [.. cells.Where(pair => pair.Value.IsUrban && pair.Value.IsAirport && !pair.Value.IsSeaport).Select(pair => pair.Key).Take(2)];
        HexCell seaport = cells.First(pair => pair.Value.IsUrban && pair.Value.IsSeaport && !pair.Value.IsAirport).Key;
        state = InfrastructureDamage.Destroy(map, state, airports[0], new TacticalFeatures(false, true, false));
        state = InfrastructureDamage.Destroy(map, state, airports[1], new TacticalFeatures(true, false, false));
        return InfrastructureDamage.Destroy(map, state, seaport, new TacticalFeatures(true, false, false));
    }

    /// <summary>Puts one infantry unit aboard a ship and one aboard an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the units aboard. An opening has none.</para>
    /// <para>When to use: By <see cref="Busy"/>.</para>
    /// <para>Expected outcome: Two units with a carrier of their own side, in its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static MatchState WithCargo(MatchState state)
    {
        foreach (UnitType type in (UnitType[])[UnitType.Naval, UnitType.Air])
        {
            MatchUnit carrier = state.Units.First(unit => unit.Type == type && unit.Owner.Seat is not null
                && state.Units.Any(other => other.Type == UnitType.Infantry && other.Owner == unit.Owner && other.Carrier is null));
            MatchUnit cargo = state.Units.Last(unit => unit.Type == UnitType.Infantry && unit.Owner == carrier.Owner && unit.Carrier is null);
            state = state with { Units = [.. state.Units.Select(unit => unit.Id == cargo.Id ? cargo with { Carrier = carrier.Id, Cell = carrier.Cell } : unit)] };
        }

        return state;
    }

    /// <summary>A combat report with two different entries in every list.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches every member of the report, with and without the parts that may be missing.</para>
    /// <para>When to use: By <see cref="Busy"/>.</para>
    /// <para>Expected outcome: A report that no real turn would give, with every list filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">At least seven units.</param>
    /// <param name="land">At least eight hexes.</param>
    private static CombatReport Fought(MatchUnit[] units, HexCell[] land)
    {
        Owner first = Owner.Of(new SeatId(1));
        Owner second = Owner.Of(new SeatId(2));
        return new CombatReport
        {
            OwnLosses = [new UnitLoss(units[0].Id, first, land[0], LossCause.Melee, second), new UnitLoss(units[1].Id, second, land[1], LossCause.AirBaseLost, null)],
            EnemyLosses = [new UnitLoss(units[2].Id, Owner.Neutral, land[2], LossCause.ReturnFire, first)],
            Infrastructure = [new InfrastructureLoss(land[3], StrikeTarget.Airport, 2, 1, second), new InfrastructureLoss(land[4], StrikeTarget.Urban, 5, 0, first)],
            MissileStrikes = [new MissileStrikeReport(first, land[5], 4, 1, 0, 2, units[3].Id, land[6]), new MissileStrikeReport(second, land[6], 1, 0, 1, 0)],
            Fortifications = [new FortificationReport(land[0], first, 2, 1), new FortificationReport(land[1], null, 1, 0)],
            Ferries = [new FerryReport(units[4].Id, land[0], land[2], [land[1], land[2]]), new FerryReport(units[5].Id, land[3], land[4], [land[4]])],
            AirDrops = [new AirDropReport(units[4].Id, land[1], land[5], true, [units[0].Id]), new AirDropReport(units[5].Id, land[2], land[6], false, [units[1].Id, units[2].Id])],
            HeadOnHeld = [units[6].Id, units[3].Id],
        };
    }

    /// <summary>A state of an ended match.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the result and the ended phase.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Ended with a winner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState Ended() => SixSeats() with
    {
        Settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 100), false) { Bonuses = new MatchBonuses(BonusLevel.Low, BonusLevel.High, BonusLevel.Off, BonusLevel.High, 7) },
        TurnNumber = 31,
        Phase = MatchPhase.Ended,
        Result = new MatchResult(GameEndReason.TurnLimit, new SeatId(4)),
        Diplomacy = Talk(),
        Relations = History(),
        Statistics = Statistics(),
    };

    /// <summary>Messages, drafts and stances of every shape that the match file stores.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the coverage test a value for each member of the diplomacy records: a message to a seat and one to Public, seen and unseen, drafts to a seat and to Public, and stances with and without scores.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Three messages, two drafts and three stances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchDiplomacy Talk() => new()
    {
        Messages =
        [
            new SideMessage(2, new SeatId(1), new SeatId(2), "We offer peace.", 3, true),
            new SideMessage(5, new SeatId(2), null, "To everyone: hold your ships.", 4, false),
            new SideMessage(9, new SeatId(4), new SeatId(1), "A line\nbreak and a quote \" and \u00e9.", 30, false),
        ],
        Drafts = [new MessageDraft(new SeatId(1), new SeatId(4), "Draft for a seat."), new MessageDraft(new SeatId(3), null, "Draft for Public.")],
        Stances =
        [
            new SideStance(new SeatId(2), new SeatId(1), Stance.Wary, "They massed on the border.", 3) { Trust = 1, Threat = 3 },
            new SideStance(new SeatId(2), new SeatId(4), Stance.Friendly, "A steady partner.", 12) { Trust = 4 },
            new SideStance(new SeatId(6), new SeatId(3), Stance.Hostile, "They crossed the line.", 30),
        ],
        Agreements =
        [
            new SideAgreement(1, new SeatId(2), new SeatId(1), AgreementKind.NoEntryZone, 2, 7)
            {
                Terms = "Keep out of the pass.",
                Zone = [HexCell.Parse("8140fffffffffff"), HexCell.Parse("813d7ffffffffff")],
                Status = AgreementStatus.Active,
                Intent = AgreementIntent.PlanToBreak,
                Reason = "It suits us.",
                UpdatedTurn = 4,
                Decision = AgreementDecision.Break,
                DecisionReason = string.Empty,
                DecisionTurn = 4,
            },
            new SideAgreement(2, new SeatId(1), new SeatId(4), AgreementKind.JointAction, 3, 9)
            {
                Terms = "Strike together.",
                Against = new SeatId(3),
                Status = AgreementStatus.BrokenByThem,
                Intent = AgreementIntent.Opportunistic,
                Reason = "They left.",
                UpdatedTurn = 8,
                Decision = AgreementDecision.Keep,
                DecisionReason = "Still useful.",
                DecisionTurn = 5,
            },
            new SideAgreement(3, new SeatId(1), new SeatId(2), AgreementKind.NonAggression, 6, 6)
            {
                Terms = "No strikes.",
                Status = AgreementStatus.Proposed,
                Intent = AgreementIntent.Keep,
                Reason = "Quiet.",
                UpdatedTurn = 6,
            },
        ],
        LimitNotes =
        [
            new AgreementLimitNote(new SeatId(2), 2, [new NotRecordedAgreement(NotRecordedCause.KindUnavailable, AgreementKind.InformationSharing, new SeatId(3), 0), new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, new SeatId(1), 1)]),
        ],
    };

    /// <summary>The history of agreements, stances and postures, with every shape of record.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the coverage test two different values for each member of the history records.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Two or three records of each kind, with and without scores, zones, third sides and declared postures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RelationsHistory History() => new()
    {
        Stances =
        [
            new StanceEntry(new SeatId(2), new SeatId(1), 3, Stance.Wary, 2) { Trust = 1, Threat = 3 },
            new StanceEntry(new SeatId(2), new SeatId(4), 12, Stance.Friendly, 11) { Trust = 4 },
            new StanceEntry(new SeatId(6), new SeatId(3), 30, Stance.Hostile, 30),
        ],
        Agreements =
        [
            new AgreementEntry(1, new SeatId(2), new SeatId(1), AgreementKind.NoEntryZone, 2),
            new AgreementEntry(2, new SeatId(1), new SeatId(4), AgreementKind.JointAction, 3) { Against = new SeatId(3) },
        ],
        Versions =
        [
            new AgreementVersion(1, 2, AgreementStatus.Proposed, 7, new AgreementIntention(AgreementIntent.Keep, "A start.")) { Terms = "Keep out of the pass.", Zone = [HexCell.Parse("8140fffffffffff"), HexCell.Parse("813d7ffffffffff")] },
            new AgreementVersion(1, 4, AgreementStatus.Active, 9, new AgreementIntention(AgreementIntent.PlanToBreak, "It suits us.")) { Terms = "Keep out of the pass, and the road." },
            new AgreementVersion(2, 8, AgreementStatus.BrokenByThem, 9, new AgreementIntention(AgreementIntent.Opportunistic, "They left.")),
        ],
        Verdicts =
        [
            new AgreementVerdict(1, 4, AgreementDecision.Break, string.Empty),
            new AgreementVerdict(2, 5, AgreementDecision.Keep, "Still useful."),
        ],
        Attacks = [new AgreementAttack(1, 5, 2), new AgreementAttack(2, 6, 7)],
        Postures =
        [
            new PostureEntry(new SeatId(2), 3, Posture.Overland, false, false),
            new PostureEntry(new SeatId(2), 4, Posture.Maritime, true, true),
            new PostureEntry(new SeatId(4), 4, Posture.Strangle, true, false),
        ],
    };

    /// <summary>The side statistics, with every shape of record.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the coverage test two different values for each member of the statistics records.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Two turns of two seats, with and without losses, a cost and a side that is out, and two captures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static StatisticsHistory Statistics() => new()
    {
        Sides =
        [
            new SideStatistics { Seat = new SeatId(1), TurnNumber = 1, BuiltUnits = new UnitTally(5, 3, 2, 1, 0), MercenaryUnits = new UnitTally(0, 0, 0, 0, 0), Hexes = 12, ProductionPerTurn = 9, StoredPoints = 4, Treasury = 100, UpkeepPerTurn = 0, CostUsd = 0, IsOut = false },
            new SideStatistics { Seat = new SeatId(2), TurnNumber = 1, BuiltUnits = new UnitTally(4, 2, 1, 2, 1), MercenaryUnits = new UnitTally(1, 1, 1, 1, 0), Hexes = 10, ProductionPerTurn = 7, StoredPoints = 0, Treasury = 40, UpkeepPerTurn = 6, UnitsLost = 2, CostUsd = 0.25, IsOut = false },
            new SideStatistics { Seat = new SeatId(1), TurnNumber = 2, BuiltUnits = new UnitTally(6, 2, 3, 0, 1), MercenaryUnits = new UnitTally(2, 0, 0, 0, 0), Hexes = 13, ProductionPerTurn = 10, StoredPoints = 8, Treasury = 80, UpkeepPerTurn = 3, UnitsLost = 0, CostUsd = 1.5, IsOut = true },
        ],
        Taken = [new HexesTaken(2, new SeatId(1), new SeatId(2), 3), new HexesTaken(3, new SeatId(2), new SeatId(1), 1)],
    };

    /// <summary>A state of a match that ended with no winner.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches a result with no winner and another reason.</para>
    /// <para>When to use: By the samples.</para>
    /// <para>Expected outcome: Ended by mutual elimination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchState EndedWithoutWinner() => TwoSeats() with
    {
        TurnNumber = 3,
        Phase = MatchPhase.Ended,
        Result = new MatchResult(GameEndReason.MutualElimination, null),
    };

    /// <summary>Writes a state to a new match file and reads it back.</summary>
    /// <remarks>
    /// <para>Purpose: The round trip of the storage tests.</para>
    /// <para>When to use: By the storage tests.</para>
    /// <para>Expected outcome: The state as the reader returns it.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The file cannot be written or read.</exception>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to write.</param>
    public static MatchState RoundTrip(GameMap map, MatchState state)
    {
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, state);
        }

        return MatchStateReader.Read(path, map);
    }
}
