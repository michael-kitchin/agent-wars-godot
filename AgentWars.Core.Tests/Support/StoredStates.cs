using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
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
    private static readonly ConcurrentDictionary<string, GameMap> Maps = new(StringComparer.Ordinal);

    /// <summary>Loads a map once and reuses it.</summary>
    /// <remarks><para>Purpose: Loading the global map is slow.</para><para>When to use: By the tests of storage.</para><para>Expected outcome: The same map for the same ID.</para><para>Exceptions: None.</para></remarks>
    /// <param name="mapId">The map ID.</param>
    public static GameMap Map(string mapId) => Maps.GetOrAdd(mapId, id => GameMapLoader.Load(PackFolder.Root(), id));

    /// <summary>Makes the opening state of a match.</summary>
    /// <remarks><para>Purpose: Starts from a real opening.</para><para>When to use: By the samples.</para><para>Expected outcome: The state of turn one.</para><para>Exceptions: None.</para></remarks>
    /// <param name="mapId">The map ID.</param>
    /// <param name="settings">The match settings.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="seats">The seats to ask for.</param>
    public static MatchState Start(string mapId, MatchSettings settings, uint seed, params SeatRequest[] seats) =>
        MatchSetup.Create(Map(mapId), new NewMatchRequest(settings, [.. seats], seed), new SeededRandomSources());

    /// <summary>Gives the match settings of the usual opening.</summary>
    /// <remarks><para>Purpose: Keeps the fog and victory choices in one place.</para><para>When to use: By the samples.</para><para>Expected outcome: Small size with the given fog.</para><para>Exceptions: None.</para></remarks>
    /// <param name="fog">Whether fog of war is on.</param>
    public static MatchSettings Settings(bool fog) => new(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog);

    /// <summary>Lists every sample state.</summary>
    /// <remarks><para>Purpose: One list for the round trip and the coverage tests.</para><para>When to use: By the storage tests.</para><para>Expected outcome: Named samples, each with its map.</para><para>Exceptions: None.</para></remarks>
    public static IReadOnlyList<(string Name, GameMap Map, MatchState State)> All() =>
    [
        ("six seats opening", Map("global"), SixSeats()),
        ("knocked out seat", Map("global"), KnockedOut()),
        ("ended match", Map("global"), Ended()),
        ("two seats on another map", Map("caribbean"), TwoSeats()),
    ];

    /// <summary>The opening of a match with six seats, fog of war and every doctrine choice.</summary>
    /// <remarks><para>Purpose: The largest opening.</para><para>When to use: By the samples.</para><para>Expected outcome: Six seats.</para><para>Exceptions: None.</para></remarks>
    public static MatchState SixSeats() => Start(
        "global", Settings(true), 12345,
        new SeatRequest(SeatKind.Human, Nickname: "Ada"), new SeatRequest(SeatKind.Ai, Doctrine: DoctrineChoice.Aggressive),
        new SeatRequest(SeatKind.Human, Doctrine: DoctrineChoice.Cautious), new SeatRequest(SeatKind.Ai, Doctrine: DoctrineChoice.Random),
        new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai));

    /// <summary>The opening of a match with two seats on the Caribbean map.</summary>
    /// <remarks><para>Purpose: A second map, seed and size of state.</para><para>When to use: By the samples.</para><para>Expected outcome: Two seats.</para><para>Exceptions: None.</para></remarks>
    public static MatchState TwoSeats() => Start(
        "caribbean", new MatchSettings(GameSize.Medium, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30), false), uint.MaxValue - 5,
        new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai));

    /// <summary>A state with a knocked-out seat, paused queues, a kept item and stored points.</summary>
    /// <remarks><para>Purpose: Reaches the members that an opening leaves empty: knockouts, sequences, production, neutral control and mercenaries.</para><para>When to use: By the samples.</para><para>Expected outcome: A state in the middle of a match.</para><para>Exceptions: None.</para></remarks>
    public static MatchState KnockedOut()
    {
        GameMap map = Map("global");
        MatchState state = SixSeats();
        ImmutableArray<HexCell> land = [.. map.Hexes.Values.Where(hex => hex.Terrain != TerrainKind.Water).Select(hex => hex.Cell).Take(6)];
        MatchUnit mercenary = state.Units.First(unit => unit.Owner.Seat is not null && unit.Type != UnitType.Missile);
        MatchUnit[] units = [.. state.Units];
        int mercenaryIndex = Array.IndexOf(units, mercenary);
        units[mercenaryIndex] = mercenary with { FormedTurn = 7, IsMercenary = true, Origin = mercenary.Origin with { Country = new BirthCountry("Atlantis", "AT"), Area = new OriginArea("at-1", "Northern Atlantis", "AT", "AT-N") } };
        MatchState changed = state with
        {
            Units = [.. units],
            TurnNumber = 12,
            Phase = MatchPhase.Resolving,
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

    /// <summary>A state of an ended match.</summary>
    /// <remarks><para>Purpose: Reaches the result and the ended phase.</para><para>When to use: By the samples.</para><para>Expected outcome: Ended with a winner.</para><para>Exceptions: None.</para></remarks>
    public static MatchState Ended() => SixSeats() with
    {
        Settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 100), false),
        TurnNumber = 31,
        Phase = MatchPhase.Ended,
        Result = new MatchResult(GameEndReason.TurnLimit, new SeatId(4)),
    };

    /// <summary>Writes a state to a new match file and reads it back.</summary>
    /// <remarks><para>Purpose: The round trip of the storage tests.</para><para>When to use: By the storage tests.</para><para>Expected outcome: The state as the reader returns it.</para><para>Exceptions: <see cref="MatchStorageException"/>.</para></remarks>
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
