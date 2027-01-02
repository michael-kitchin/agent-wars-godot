using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>Makes the board of a recorded battle from the snapshot that the Electron game stored.</summary>
/// <remarks>
/// <para>Purpose: A past beat of a recording then shows on the same battle scene as one of a match.</para>
/// <para>When to use: For each recorded beat of a battle, once the map is loaded.</para>
/// <para>Expected outcome: The board of every side. The Electron game had no step losses, so no unit has any.</para>
/// <para>Exceptions: <see cref="RecordingException"/> when the battle is damaged or does not fit the map.</para>
/// </remarks>
internal static class RecordedBattleViews
{
    /// <summary>Converts one recorded battle.</summary>
    /// <remarks>
    /// <para>Purpose: Checks every id, owner and cell.</para>
    /// <para>When to use: By the battle reader.</para>
    /// <para>Expected outcome: The board of the beat that the snapshot opens.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when the battle is damaged or does not fit the map.</para>
    /// </remarks>
    /// <param name="battle">The recorded battle.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="map">The recording's map.</param>
    /// <returns>The board.</returns>
    public static BattleView Build(BattleSessionJson battle, RecordingNames names, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(map);
        string id = string.IsNullOrEmpty(battle.BattleId) ? throw RecordingNames.Damaged() : battle.BattleId;
        HexCell hex = RecordingNames.Cell(battle.EnclosingStrategicH3Index);
        if (!map.Hexes.ContainsKey(hex))
        {
            throw SnapshotViews.MapDiffers(map);
        }

        if (battle.StrategicTurnNumber is not (>= 1) || battle.TacticalTurnNumber is not (>= 1))
        {
            throw RecordingNames.Damaged();
        }

        ImmutableArray<BattleCellView> cells = Cells(battle, names, map, BattleArea.For(map, hex));
        ImmutableArray<BattleUnitView> units = Units(battle, names, cells.Select(cell => cell.Cell).ToHashSet());
        (Owner lead, Owner opposing) = Parties(battle, names, units);
        BattleShape shape = names.Seats.Any(seat => string.Equals(seat.Kind, "human", StringComparison.Ordinal) && names.Owner(seat.SeatId) == lead)
            ? BattleShape.WithHuman
            : BattleShape.TwoParty;
        return new BattleView(id, hex, battle.StrategicTurnNumber.Value, battle.TacticalTurnNumber.Value, lead, opposing, shape, cells, units)
        {
            QuietBeatStreak = battle.QuietBeatStreak,
            EndReason = EndReason(battle.AiOnlyEndReason),
        };
    }

    /// <summary>Reads the end reason that the Electron game gave a battle of AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: Says how a battle ended.</para>
    /// <para>When to use: While a board is made.</para>
    /// <para>Expected outcome: The reason, or null when the file has none.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for a reason that the port does not know.</para>
    /// </remarks>
    /// <param name="text">The stored reason, or null.</param>
    private static BattleEndReason? EndReason(string? text) => text switch
    {
        null or "" => null,
        "elimination" => BattleEndReason.Elimination,
        "mutual" => BattleEndReason.Mutual,
        "idle" => BattleEndReason.Idle,
        "quiet" => BattleEndReason.Quiet,
        "exit" => BattleEndReason.Exit,
        "beat_limit" => BattleEndReason.BeatLimit,
        _ => throw RecordingNames.Damaged(),
    };

    /// <summary>Reads the two parties of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Older files name no lead, and then the human side leads, as it did in the Electron game.</para>
    /// <para>When to use: While a board is made.</para>
    /// <para>Expected outcome: The lead and one opposing owner.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when no party can be told.</para>
    /// </remarks>
    /// <param name="battle">The recorded battle.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="units">The battle's units.</param>
    private static (Owner Lead, Owner Opposing) Parties(BattleSessionJson battle, RecordingNames names, ImmutableArray<BattleUnitView> units)
    {
        Owner lead = string.IsNullOrEmpty(battle.LeadPartyId) ? names.HumanOwner() ?? throw RecordingNames.Damaged() : names.Owner(battle.LeadPartyId);
        if (!string.IsNullOrEmpty(battle.OpposingPartyId))
        {
            return (lead, names.Owner(battle.OpposingPartyId));
        }

        BattleUnitView other = units.FirstOrDefault(unit => unit.Owner != lead) ?? throw RecordingNames.Damaged();
        return (lead, other.Owner);
    }

    /// <summary>Reads the cells of a battle in the order of the port's battle area, which gives them their codes.</summary>
    /// <remarks>
    /// <para>Purpose: The board keeps the recorded footprint and terrain.</para>
    /// <para>When to use: While a board is made.</para>
    /// <para>Expected outcome: One view for each recorded cell.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when a cell lies outside the area of the hex or has no terrain.</para>
    /// </remarks>
    /// <param name="battle">The recorded battle.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="map">The map.</param>
    /// <param name="area">The port's area of the hex.</param>
    private static ImmutableArray<BattleCellView> Cells(BattleSessionJson battle, RecordingNames names, GameMap map, BattleArea area)
    {
        HashSet<HexCell> listed = Set(battle.TacticalChildH3Indexes);
        if (listed.Count == 0)
        {
            throw RecordingNames.Damaged();
        }

        if (!listed.All(area.Contains))
        {
            throw SnapshotViews.MapDiffers(map);
        }

        HashSet<HexCell> core = Set(battle.CoreChildH3Indexes);
        Dictionary<HexCell, string> terrain = ByCell(battle.TacticalTerrainKindByH3);
        Dictionary<HexCell, string> fortified = ByCell(battle.TacticalFortificationOwnerByH3);
        Dictionary<HexCell, List<bool>> road = ByCell(battle.TacticalRoadSidesByH3);
        Dictionary<HexCell, List<bool>> rail = ByCell(battle.TacticalRailSidesByH3);
        HashSet<HexCell> seaports = Flagged(battle.TacticalIsSeaportByH3);
        HashSet<HexCell> airports = Flagged(battle.TacticalIsAirportByH3);
        HashSet<HexCell> urban = Flagged(battle.TacticalIsUrbanByH3);
        HashSet<HexCell> rubble = Flagged(battle.TacticalIsRubbleByH3);
        return
        [
            .. area.Cells.Where(listed.Contains).Select(cell => new BattleCellView(
                cell,
                area.TryCode(cell) ?? string.Empty,
                RecordingNames.Parse<TerrainKind>(StoredText.ParseTerrain, terrain.GetValueOrDefault(cell)),
                core.Count == 0 ? area.IsCore(cell) : core.Contains(cell),
                road.TryGetValue(cell, out List<bool>? roads) ? [.. roads] : [],
                rail.TryGetValue(cell, out List<bool>? rails) ? [.. rails] : [])
            {
                Seaport = seaports.Contains(cell),
                Airport = airports.Contains(cell),
                Urban = urban.Contains(cell),
                Rubble = rubble.Contains(cell),
                Fortified = fortified.TryGetValue(cell, out string? owner) ? names.Owner(owner) : null,
            }),
        ];
    }

    /// <summary>Reads a list of cells.</summary>
    /// <remarks>
    /// <para>Purpose: The same cell may be named twice.</para>
    /// <para>When to use: For the lists of a board.</para>
    /// <para>Expected outcome: The cells, or an empty set for a missing list.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for a list that is too long or a cell that does not parse.</para>
    /// </remarks>
    private static HashSet<HexCell> Set(List<string>? cells) => [.. RecordingNames.Guard(cells).Select(RecordingNames.Cell)];

    /// <summary>Reads the cells whose flag is set.</summary>
    /// <remarks>
    /// <para>Purpose: The Electron game stores a flag for each cell, and false means the same as a missing one.</para>
    /// <para>When to use: For the seaports, airports, urban cells and rubble of a board.</para>
    /// <para>Expected outcome: The cells with a true flag.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> as for <see cref="ByCell"/>.</para>
    /// </remarks>
    private static HashSet<HexCell> Flagged(Dictionary<string, bool>? flags) => [.. ByCell(flags).Where(pair => pair.Value).Select(pair => pair.Key)];

    /// <summary>Reads a table that is keyed by cell.</summary>
    /// <remarks>
    /// <para>Purpose: Every table of a board has the same checks.</para>
    /// <para>When to use: For the terrain, the flags and the roads of a board.</para>
    /// <para>Expected outcome: The values by cell, or an empty table for a missing one.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for a table that is too long, a missing value or a cell that does not parse.</para>
    /// </remarks>
    private static Dictionary<HexCell, T> ByCell<T>(Dictionary<string, T>? rows) =>
        rows is null ? []
        : rows.Count > RecordingNames.MaxListLength || rows.Values.Any(value => value is null) ? throw RecordingNames.Damaged()
        : rows.ToDictionary(pair => RecordingNames.Cell(pair.Key), pair => pair.Value);

    /// <summary>Reads the sub-units of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Every unit of the beat, with its owner and cell.</para>
    /// <para>When to use: While a board is made.</para>
    /// <para>Expected outcome: The units in the file's order.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> for an id that does not parse, a repeated id or a cell off the board.</para>
    /// </remarks>
    /// <param name="battle">The recorded battle.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="cells">The cells of the board.</param>
    private static ImmutableArray<BattleUnitView> Units(BattleSessionJson battle, RecordingNames names, HashSet<HexCell> cells)
    {
        var seen = new HashSet<SubUnitId>();
        return
        [
            .. RecordingNames.Guard(battle.SubUnits).Select(row =>
            {
                SubUnitId id = SubUnit(row.Id);
                HexCell cell = RecordingNames.Cell(row.H3Index);
                if (!seen.Add(id) || !cells.Contains(cell))
                {
                    throw RecordingNames.Damaged();
                }

                return new BattleUnitView(id.ToString(), names.Owner(row.Player), RecordingNames.Parse(StoredText.ParseUnitType, row.UnitType), cell)
                {
                    EmbarkedOn = string.IsNullOrEmpty(row.EmbarkedOnSubUnitId) ? null : SubUnit(row.EmbarkedOnSubUnitId).ToString(),
                    IsMercenary = row.IsMercenary == true,
                };
            }),
        ];
    }

    /// <summary>Reads a sub-unit id.</summary>
    /// <remarks>
    /// <para>Purpose: An id that the port cannot read leaves the battle out.</para>
    /// <para>When to use: For each id of a battle.</para>
    /// <para>Expected outcome: The id.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when it does not parse.</para>
    /// </remarks>
    /// <param name="text">The stored id.</param>
    public static SubUnitId SubUnit(string? text) => SubUnitId.TryParse(text) ?? throw RecordingNames.Damaged();
}
