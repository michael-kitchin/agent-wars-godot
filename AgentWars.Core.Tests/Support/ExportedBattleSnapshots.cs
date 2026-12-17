using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the battle of an exported snapshot.</summary>
/// <remarks>
/// <para>Purpose: The exported battle files hold the reference's snapshot in its own field names. The tests of the battle rules rebuild the port's battle from it and compare the port's answers with the exported ones.</para>
/// <para>When to use: By the tests that start from the state of an exported or recorded battle.</para>
/// <para>Expected outcome: A battle with the same cells, flags, weather and sub-units. The cells themselves are not stored, because the battle derives them from the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ExportedBattleSnapshots
{
    /// <summary>Builds the battle of a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the reference's player names to the seats of the opening state and its text values to the port's types.</para>
    /// <para>When to use: After <see cref="CombatStates.Start(JsonElement, uint)"/> has made the opening state of the case.</para>
    /// <para>Expected outcome: A battle that is not started by the port.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a value the port does not know.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot, in the reference's field names.</param>
    /// <param name="start">The opening state with the seats.</param>
    public static Battle Read(JsonElement snapshot, MatchState start) => Read(snapshot, start, CombatStates.NamesOf(start.Seats.Length));

    /// <summary>Builds the battle of a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Same as the overload without names, for a match whose seats are not named human, opponent, opponent2.</para>
    /// <para>When to use: After <see cref="CombatStates.Start(JsonElement, uint)"/>, for an all-AI match.</para>
    /// <para>Expected outcome: A battle that is not started by the port.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a value the port does not know.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot, in the reference's field names.</param>
    /// <param name="start">The opening state with the seats.</param>
    /// <param name="names">The seat names in seat order; an all-AI match has no human first.</param>
    public static Battle Read(JsonElement snapshot, MatchState start, string[] names)
    {
        Owner Of(string? name) => CombatStates.OwnerOf(start, names, name);
        string? lead = Text(snapshot, "leadPartyId");
        var parties = new BattleParties(Of(lead ?? "human"), Of(Text(snapshot, "opposingPartyId")), lead is null ? BattleShape.WithHuman : BattleShape.TwoParty);
        HexCell hex = HexCell.Parse(Text(snapshot, "enclosingStrategicH3Index") ?? string.Empty);
        int turn = snapshot.GetProperty("strategicTurnNumber").GetInt32();
        string? weather = Text(snapshot, "weather");
        return new Battle(new BattleId(Text(snapshot, "battleId") ?? string.Empty), hex, turn, parties, [.. snapshot.GetProperty("subUnits").EnumerateArray().Select(row => SubUnitOf(row, Of))])
        {
            Beat = snapshot.GetProperty("tacticalTurnNumber").GetInt32(),
            LastBeatActivity = snapshot.TryGetProperty("lastBeatActivity", out JsonElement activity) && activity.ValueKind == JsonValueKind.Object
                ? new BeatActivity(activity.GetProperty("beatNumber").GetInt32(), activity.GetProperty("leadShots").GetInt32(), activity.GetProperty("opposingShots").GetInt32(), activity.GetProperty("meleeFought").GetBoolean())
                : null,
            FortificationOwners = snapshot.GetProperty("tacticalFortificationOwnerByH3").EnumerateArray().ToImmutableSortedDictionary(row => Cell(row[0]), row => Of(row[1].GetString())),
            Weather = weather is null ? null : Enum.Parse<WeatherState>(weather, true),
            WeatherLevel = Level(Text(snapshot, "weatherBonusLevel")),
            TerrainBonus = snapshot.GetProperty("terrainBonusEnabled").GetBoolean(),
            TechLevel = Level(Text(snapshot, "techBonusLevel")),
            TerrainKinds = snapshot.GetProperty("tacticalTerrainKindByH3").EnumerateArray().ToImmutableSortedDictionary(row => Cell(row[0]), row => KindOf(row[1].GetString())),
            Seaports = Cells(snapshot, "tacticalIsSeaportByH3"),
            Airports = Cells(snapshot, "tacticalIsAirportByH3"),
            Urban = Cells(snapshot, "tacticalIsUrbanByH3"),
            Rubble = Cells(snapshot, "tacticalIsRubbleByH3"),
            InitialPlaced = snapshot.GetProperty("initialPlacedSubUnitCountByParentId").EnumerateArray().ToImmutableSortedDictionary(row => CombatStates.Id(row[0]), row => row[1].GetInt32()),
        };
    }

    /// <summary>Gives each sub-unit the origin of its parent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's snapshot keeps an origin on each sub-unit, and the exported rows do not. A sub-unit whose parent is in the roster takes that parent's origin, as a battle start gives it.</para>
    /// <para>When to use: After <see cref="Read(JsonElement, MatchState, string[])"/>, with the state that holds the parents.</para>
    /// <para>Expected outcome: The same battle, with an origin on each sub-unit whose parent was found. A sub-unit whose parent left the roster keeps none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="state">The state with the parents.</param>
    public static Battle WithOrigins(Battle battle, MatchState state) =>
        battle with { SubUnits = [.. battle.SubUnits.Select(unit => state.Units.FirstOrDefault(parent => parent.Id == unit.Parent) is { } found ? unit with { Origin = found.Origin } : unit)] };

    /// <summary>Gives each sub-unit the origin the export holds for it.</summary>
    /// <remarks>
    /// <para>Purpose: The export's sub-unit rows end with the birth hex and birth cell of the snapshot's own origin, which survives the parent's loss. A row without one takes its parent's origin.</para>
    /// <para>When to use: After <see cref="Read(JsonElement, MatchState, string[])"/>, for a snapshot whose rows may hold an origin.</para>
    /// <para>Expected outcome: The same battle, with the exported origin on each sub-unit that has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle read from the snapshot.</param>
    /// <param name="state">The state that holds the parents.</param>
    /// <param name="snapshot">The snapshot the battle was read from.</param>
    /// <param name="map">The map that gives the origin its country and terrain.</param>
    public static Battle WithOrigins(Battle battle, MatchState state, JsonElement snapshot, GameMap map)
    {
        JsonElement[] rows = [.. snapshot.GetProperty("subUnits").EnumerateArray()];
        Battle parented = WithOrigins(battle, state);
        return parented with
        {
            SubUnits = [.. parented.SubUnits.Select((unit, index) => rows[index].GetArrayLength() > 7 && rows[index][7].ValueKind == JsonValueKind.Array
                ? unit with { Origin = CombatStates.OriginOf(map, Cell(rows[index][7][0]), rows[index][7][1].ValueKind == JsonValueKind.Null ? null : Cell(rows[index][7][1])) }
                : unit)],
        };
    }

    /// <summary>Reads a terrain kind by its stored name.</summary>
    /// <remarks>
    /// <para>Purpose: The snapshot stores the kind as text.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The kind with that name.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public static TerrainKind KindOf(string? name) =>
        Enum.GetValues<TerrainKind>().Cast<TerrainKind?>().FirstOrDefault(kind => TerrainKindNames.Of(kind!.Value) == name) ?? throw new InvalidDataException("Bad terrain kind " + name);

    /// <summary>Reads a bonus level by its stored name.</summary>
    /// <remarks>
    /// <para>Purpose: A missing level is off.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name, or null.</param>
    private static BonusLevel Level(string? name) => name is null ? BonusLevel.Off : Enum.Parse<BonusLevel>(name, true);

    /// <summary>Reads a text field that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Short access to optional text.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="element">The object.</param>
    /// <param name="name">The field.</param>
    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Reads one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Short access to cells.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The cell.</para>
    /// <para>Exceptions: <see cref="FormatException"/> for a bad cell.</para>
    /// </remarks>
    /// <param name="value">The text value.</param>
    private static HexCell Cell(JsonElement value) => HexCell.Parse(value.GetString() ?? string.Empty);

    /// <summary>Reads a list of cells into a set.</summary>
    /// <remarks>
    /// <para>Purpose: The flag lists of the snapshot are lists of cells.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="name">The field.</param>
    private static ImmutableSortedSet<HexCell> Cells(JsonElement snapshot, string name) => [.. snapshot.GetProperty(name).EnumerateArray().Select(Cell)];

    /// <summary>Reads one sub-unit row.</summary>
    /// <remarks>
    /// <para>Purpose: A row is <c>[id, parent, player, unitType, cell, embarkedOn, isMercenary]</c>.</para>
    /// <para>When to use: By <see cref="Read"/> only.</para>
    /// <para>Expected outcome: The sub-unit.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a bad id.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="owner">Maps a player name to an owner.</param>
    private static SubUnit SubUnitOf(JsonElement row, Func<string?, Owner> owner)
    {
        SubUnitId id = SubUnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad sub-unit " + row[0]);
        return new SubUnit(id, owner(row[2].GetString()), Enum.Parse<UnitType>(row[3].GetString() ?? string.Empty, true), Cell(row[4]))
        {
            EmbarkedOn = row[5].ValueKind == JsonValueKind.Null ? null : SubUnitId.TryParse(row[5].GetString()),
            IsMercenary = row[6].ValueKind == JsonValueKind.True || (row[6].ValueKind == JsonValueKind.Number && row[6].GetInt32() != 0),
        };
    }
}
