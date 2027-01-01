using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Builds the stored states that hold a battle in progress.</summary>
/// <remarks>
/// <para>Purpose: Gives the battle members of the state values that vary between samples, apart from the samples of a match without one.</para>
/// <para>When to use: By <see cref="StoredStates.All"/>.</para>
/// <para>Expected outcome: Each method gives a state on a map that <see cref="StoredStates.Map"/> loads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StoredBattleStates
{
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
            new(new SubUnitId(second, 1), parties.Opposing, UnitType.Infantry, cells[2]) { StepsLost = variant ? 0 : 1 },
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
        GameMap map = StoredStates.Map("global");
        MatchState state = StoredStates.SixSeats();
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
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredStates.TwoSeats();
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
}
