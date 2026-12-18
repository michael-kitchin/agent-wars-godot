using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>A view built from a recorded snapshot, with what the playback needs beside it.</summary>
/// <remarks>
/// <para>Purpose: The view has no place for who carries whom, which the animation of a ship's cargo needs, so the carriers travel next to it.</para>
/// <para>When to use: By <see cref="SnapshotViews.Build"/> and the readers of results.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The view of every side.</param>
/// <param name="Carriers">The carrier of each unit that is aboard one.</param>
/// <param name="Names">The seat lookup of the snapshot.</param>
internal sealed record BuiltSnapshot(MatchView View, ImmutableDictionary<UnitId, UnitId> Carriers, RecordingNames Names)
{
    /// <summary>Gets the hired units.</summary>
    /// <remarks>
    /// <para>Purpose: A view does not say which units of another owner are mercenaries, and the Forces readout leaves them out.</para>
    /// <para>When to use: When the turn is handed to the client.</para>
    /// <para>Expected outcome: The IDs of every side's mercenaries in <see cref="View"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<UnitId> Mercenaries { get; init; } = [];
}

/// <summary>Turns a recorded snapshot into a view of every side.</summary>
/// <remarks>
/// <para>Purpose: Builds a <see cref="MatchView"/> directly, with the same parts that <see cref="AllSidesView"/> fills. No match state is built, because the file gives the number of fortified cells and not the cells themselves.</para>
/// <para>When to use: By the recording, for each turn that is read.</para>
/// <para>Expected outcome: A view with no own data and no sightings, whose first seat is only there because the record needs one.</para>
/// <para>Exceptions: <see cref="RecordingException"/> for a snapshot that is not valid or does not fit the map.</para>
/// </remarks>
internal static class SnapshotViews
{
    /// <summary>The newest month number.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the start month.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int LastMonth = 12;

    /// <summary>Builds the view of one snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the snapshot, reads its seats, settings, territory, damage and units, and refuses anything that a later dictionary or the drawing would fail on.</para>
    /// <para>When to use: For each turn that is shown or checked.</para>
    /// <para>Expected outcome: The view and its carriers.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The snapshot is damaged, or it has a hex, a unit or a home that the map lacks.</exception>
    /// <param name="snapshot">The parsed snapshot.</param>
    /// <param name="rowTurn">The turn number of the row, which the snapshot must repeat.</param>
    /// <param name="map">The loaded map.</param>
    public static BuiltSnapshot Build(SnapshotJson snapshot, int rowTurn, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(map);
        if (snapshot.TurnNumber != rowTurn || rowTurn < 1)
        {
            throw RecordingNames.Damaged();
        }

        string mapId = snapshot.GameMap?.Id ?? MapCatalog.GlobalId;
        if (!string.Equals(mapId, map.Profile.Id, StringComparison.Ordinal))
        {
            throw MapDiffers(map);
        }

        var names = RecordingNames.From(snapshot.Seats);
        MatchSettings settings = Settings(snapshot);
        bool over = snapshot.GameOver == true;
        ImmutableArray<SeatSummary> seats = Seats(names, map, over);
        ImmutableArray<HexControl> controllers = Controllers(snapshot, names, map);
        (ImmutableArray<HexFortification> fortifications, ImmutableArray<HexDamage> damage, ImmutableDictionary<HexCell, HexInfrastructure> current) = Infrastructure(snapshot, map);
        (ImmutableArray<SeenUnit> units, ImmutableDictionary<UnitId, UnitId> carriers) = Units(snapshot, names, map);
        MatchResult? result = over ? Result(snapshot, names) : null;
        ImmutableArray<SeatCityCount>? counts = settings.Victory.TurnLimit is null && !over
            ? null
            : CityCounts(seats, controllers, current);
        var view = new MatchView(
            seats[0].Id, mapId, rowTurn, over ? MatchPhase.Ended : MatchPhase.Planning, settings, seats, result, counts,
            new OwnView([], [], [], 0, [], null), controllers, fortifications, units, [], [])
        {
            Damage = damage,
        };
        ImmutableHashSet<UnitId> mercenaries = [.. RecordingNames.Guard(snapshot.Units).Where(row => row.IsMercenary == true).Select(row => RecordingNames.Unit(row.Id))];
        return new BuiltSnapshot(view, carriers, names) { Mercenaries = mercenaries };
    }

    /// <summary>Makes the refusal for a snapshot that does not fit the map.</summary>
    /// <remarks>
    /// <para>Purpose: Names the installed map in the sentence.</para>
    /// <para>When to use: When a hex, a unit, a home or the map ID is not on the loaded map.</para>
    /// <para>Expected outcome: An exception with <see cref="RecordingProblem.MapDiffers"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    public static RecordingException MapDiffers(GameMap map) => new(RecordingProblem.MapDiffers, RecordingMessages.MapDiffers(map.Profile.Id));

    /// <summary>Reads the match settings.</summary>
    /// <remarks>
    /// <para>Purpose: Size, victory rule, fog and bonus levels. A missing size, rule or level takes the default, and a text that no value has makes the snapshot damaged. The options for messages and agreements are not read and keep their defaults, so a replay must not show them as those of its match.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The settings with the start month.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A text is unknown or the start month is out of range.</exception>
    /// <param name="snapshot">The snapshot.</param>
    private static MatchSettings Settings(SnapshotJson snapshot)
    {
        int month = snapshot.StartMonth ?? 1;
        if (month is < 1 or > LastMonth)
        {
            throw RecordingNames.Damaged();
        }

        GameSize size = snapshot.GameSize is null ? GameSize.Medium : RecordingNames.Parse(StoredText.ParseSize, snapshot.GameSize);
        VictoryRule rule = snapshot.Victory?.Rule is { } text ? RecordingNames.Parse(StoredText.ParseVictoryRule, text) : VictoryRule.LastSideStanding;
        int? limit = rule == VictoryRule.MostCityHexesAtTurnLimit ? snapshot.Victory?.TurnLimit : null;
        if (limit is < 1)
        {
            throw RecordingNames.Damaged();
        }

        return new MatchSettings(size, new VictorySettings(rule, limit), snapshot.FogOfWarEnabled == true)
        {
            SightCues = snapshot.SightCues != false,
            Bonuses = new MatchBonuses(
                Level(snapshot.OriginBonusEnabled, snapshot.OriginBonusLevel),
                Level(snapshot.TerrainBonusEnabled, snapshot.TerrainBonusLevel),
                Level(snapshot.WeatherBonusEnabled, snapshot.WeatherBonusLevel),
                Level(snapshot.TechBonusEnabled, snapshot.TechBonusLevel),
                month),
        };
    }

    /// <summary>Reads one bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: A missing level, or a bonus that is switched off, is off.</para>
    /// <para>When to use: For each of the four bonuses.</para>
    /// <para>Expected outcome: Off, low or high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enabled">The flag of the bonus.</param>
    /// <param name="level">The level text.</param>
    private static BonusLevel Level(bool? enabled, string? level) => enabled == false ? BonusLevel.Off : level switch
    {
        "low" => BonusLevel.Low,
        "high" => BonusLevel.High,
        _ => BonusLevel.Off,
    };

    /// <summary>Reads the seat summaries.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the side codes from <see cref="SideCode.ForSeats"/>, cleans each nickname with the game's own rule, and finds each home on the map by its ID or, in older files, by its display name.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: One summary for each seat, in seat order.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A text is unknown, or a home is not on the map.</exception>
    /// <param name="names">The seat lookup.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="over">Whether the match has ended, which releases each AI seat's doctrine.</param>
    private static ImmutableArray<SeatSummary> Seats(RecordingNames names, GameMap map, bool over)
    {
        ImmutableArray<SeatKind> kinds = [.. names.Seats.Select(seat => RecordingNames.Parse(StoredText.ParseSeatKind, seat.Kind))];
        ImmutableArray<SideCode> codes = SideCode.ForSeats(kinds);
        var seats = ImmutableArray.CreateBuilder<SeatSummary>(kinds.Length);
        for (int index = 0; index < kinds.Length; index++)
        {
            SnapshotSeatJson seat = names.Seats[index];
            HomeRegion home = map.Homes.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, seat.HomeRegion, StringComparison.Ordinal) || string.Equals(candidate.DisplayName, seat.HomeRegion, StringComparison.Ordinal))
                ?? throw MapDiffers(map);
            string nickname = Nicknames.Normalize(seat.Nickname);
            seats.Add(new SeatSummary(names.Seat(seat.SeatId), kinds[index], codes[index], home.Id, nickname.Length == 0 ? null : nickname, Knockout(seat, names), seat.Place) { RevealedDoctrine = over ? RecordedCommanders.TryDoctrine(seat) : null });
        }

        return seats.MoveToImmutable();
    }

    /// <summary>Reads how a seat went out.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with a knockout turn is out.</para>
    /// <para>When to use: For each seat.</para>
    /// <para>Expected outcome: The knockout, or null while the seat is in.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A seat or a reason is unknown.</exception>
    /// <param name="seat">The seat of the file.</param>
    /// <param name="names">The seat lookup.</param>
    private static SeatKnockout? Knockout(SnapshotSeatJson seat, RecordingNames names) =>
        seat.OutTurn is not { } turn
            ? null
            : new SeatKnockout(
                turn,
                names.SeatOrNone(seat.OutBy),
                [.. RecordingNames.Guard(seat.OutReasons).Select(reason => RecordingNames.Parse(StoredText.ParseOutReason, reason))]);

    /// <summary>Reads the result of a finished match.</summary>
    /// <remarks>
    /// <para>Purpose: A winner is a seat of the snapshot, and an empty winner means that no side won.</para>
    /// <para>When to use: When the snapshot says the game is over.</para>
    /// <para>Expected outcome: The reason and the winner. A missing reason is last side standing with a winner and mutual elimination without one.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The reason or the winner is unknown.</exception>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="names">The seat lookup.</param>
    private static MatchResult Result(SnapshotJson snapshot, RecordingNames names)
    {
        SeatId? winner = names.SeatOrNone(snapshot.Winner);
        GameEndReason reason = string.IsNullOrEmpty(snapshot.GameEndReason)
            ? winner is null ? GameEndReason.MutualElimination : GameEndReason.LastSideStanding
            : RecordingNames.Parse(StoredText.ParseEndReason, snapshot.GameEndReason);
        return new MatchResult(reason, winner);
    }

    /// <summary>Reads the territory.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each hex that has a controller, none for a hex that nobody controls.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The controllers in file order.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A hex is twice in the list, or a text is unknown, or a hex is not on the map.</exception>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="names">The seat lookup.</param>
    /// <param name="map">The loaded map.</param>
    private static ImmutableArray<HexControl> Controllers(SnapshotJson snapshot, RecordingNames names, GameMap map)
    {
        var seen = new HashSet<HexCell>();
        var controllers = ImmutableArray.CreateBuilder<HexControl>();
        foreach (SnapshotControlJson row in RecordingNames.Guard(snapshot.StrategicControl))
        {
            HexCell cell = RecordingNames.Cell(row.H3Index);
            if (!seen.Add(cell))
            {
                throw RecordingNames.Damaged();
            }

            if (!map.Hexes.ContainsKey(cell))
            {
                throw MapDiffers(map);
            }

            if (!string.IsNullOrEmpty(row.ControllerPlayerId))
            {
                controllers.Add(new HexControl(cell, names.Owner(row.ControllerPlayerId)));
            }
        }

        return controllers.ToImmutable();
    }

    /// <summary>Reads fortifications and damage.</summary>
    /// <remarks>
    /// <para>Purpose: A fortified count above 0 is a fortification, and counts that differ from the map's printed ones are damage. The current counts of every listed hex are also returned, for the city count.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The three results.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A hex is twice in the list, a count is negative, or a hex is not on the map.</exception>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="map">The loaded map.</param>
    private static (ImmutableArray<HexFortification>, ImmutableArray<HexDamage>, ImmutableDictionary<HexCell, HexInfrastructure>) Infrastructure(SnapshotJson snapshot, GameMap map)
    {
        var fortifications = ImmutableArray.CreateBuilder<HexFortification>();
        var damage = ImmutableArray.CreateBuilder<HexDamage>();
        ImmutableDictionary<HexCell, HexInfrastructure>.Builder current = ImmutableDictionary.CreateBuilder<HexCell, HexInfrastructure>();
        foreach (SnapshotInfrastructureJson row in RecordingNames.Guard(snapshot.StrategicInfrastructure))
        {
            HexCell cell = RecordingNames.Cell(row.H3Index);
            if (row.UrbanHexCount is not (>= 0) || row.AirportCount is not (>= 0) || row.SeaportCount is not (>= 0) || row.FortifiedCount is < 0 || current.ContainsKey(cell))
            {
                throw RecordingNames.Damaged();
            }

            if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
            {
                throw MapDiffers(map);
            }

            var counts = new HexInfrastructure(row.UrbanHexCount.Value, row.AirportCount.Value, row.SeaportCount.Value);
            current[cell] = counts;
            if (counts != hex.Infrastructure)
            {
                damage.Add(new HexDamage(cell, counts));
            }

            if (row.FortifiedCount is > 0 and var fortified)
            {
                fortifications.Add(new HexFortification(cell, fortified));
            }
        }

        return (fortifications.ToImmutable(), damage.ToImmutable(), current.ToImmutable());
    }

    /// <summary>Reads the units.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each unit's ID, owner, hex, display number and flag, and the carrier of every unit that is aboard one.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The units in file order and the carrier table.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A unit is twice in the list, a text is unknown, or a hex is not on the map.</exception>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="names">The seat lookup.</param>
    /// <param name="map">The loaded map.</param>
    private static (ImmutableArray<SeenUnit>, ImmutableDictionary<UnitId, UnitId>) Units(SnapshotJson snapshot, RecordingNames names, GameMap map)
    {
        var seen = new HashSet<UnitId>();
        var units = ImmutableArray.CreateBuilder<SeenUnit>();
        ImmutableDictionary<UnitId, UnitId>.Builder carriers = ImmutableDictionary.CreateBuilder<UnitId, UnitId>();
        foreach (SnapshotUnitJson row in RecordingNames.Guard(snapshot.Units))
        {
            UnitId id = RecordingNames.Unit(row.Id);
            HexCell cell = RecordingNames.Cell(row.H3Index);
            if (!seen.Add(id) || row.DisplayOrder is < 0)
            {
                throw RecordingNames.Damaged();
            }

            if (!map.Hexes.ContainsKey(cell))
            {
                throw MapDiffers(map);
            }

            units.Add(new SeenUnit(id, names.Owner(row.Player), cell, row.DisplayOrder ?? 0) { OriginCode = RecordingNames.OriginCode(row.Origin) });
            if (!string.IsNullOrEmpty(row.EmbarkedOnCarrierUnitId))
            {
                carriers[id] = RecordingNames.Unit(row.EmbarkedOnCarrierUnitId);
            }
        }

        return (units.ToImmutable(), carriers.ToImmutable());
    }

    /// <summary>Counts each seat's city hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A match with a turn limit is decided by city hexes, which the top bar shows.</para>
    /// <para>When to use: Only when the victory rule has a turn limit.</para>
    /// <para>Expected outcome: One count for each seat, as <see cref="AllSidesView"/> makes them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seat summaries.</param>
    /// <param name="controllers">The territory.</param>
    /// <param name="current">The current counts of the listed hexes.</param>
    private static ImmutableArray<SeatCityCount> CityCounts(ImmutableArray<SeatSummary> seats, ImmutableArray<HexControl> controllers, ImmutableDictionary<HexCell, HexInfrastructure> current)
    {
        ImmutableDictionary<SeatId, int> counts = CityHexes.Count(controllers.ToDictionary(row => row.Cell, row => row.Owner), current);
        return [.. seats.Select(seat => new SeatCityCount(seat.Id, counts.GetValueOrDefault(seat.Id)))];
    }
}
