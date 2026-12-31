using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage;

/// <summary>Turns a battle into the text of the match file and back.</summary>
/// <remarks>
/// <para>Purpose: Writes the battle in the reference's field names, as <c>tactical_battle_snapshot_json_v1</c>, and reads it again without the map. The text is the port's own file format, so the sub-unit owners are seat ids.</para>
/// <para>When to use: By <see cref="Tables.BattleConfig"/>.</para>
/// <para>Expected outcome: A write and a read give an equal battle.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> from <see cref="Read"/> for text that is not a battle.</para>
/// </remarks>
internal static class BattleJson
{
    /// <summary>Writes a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the stored text of a battle.</para>
    /// <para>When to use: When the match is written.</para>
    /// <para>Expected outcome: JSON with camel-case names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    public static string Write(Battle battle)
    {
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Debug("Writing the battle {0}", battle.Id);
        bool twoParty = battle.Parties.Shape == BattleShape.TwoParty;
        var stored = new StoredBattle
        {
            BattleId = battle.Id.Value,
            EnclosingStrategicH3Index = battle.Hex.ToString(),
            StrategicTurnNumber = battle.StrategicTurn,
            TacticalTurnNumber = battle.Beat,
            LeadPartyId = twoParty ? StoredText.Of(battle.Parties.Lead) : null,
            HumanPartyId = twoParty ? null : StoredText.Of(battle.Parties.Lead),
            OpposingPartyId = StoredText.Of(battle.Parties.Opposing),
            QuietBeatStreak = battle.QuietBeatStreak,
            LastBeatActivity = battle.LastBeatActivity is { } activity ? new StoredBeatActivity(activity.BeatNumber, activity.LeadShots, activity.OpposingShots, activity.MeleeFought) : null,
            AiOnlyEndReason = battle.EndReason is { } reason ? EndReasonText(reason) : null,
            TacticalFortificationOwnerByH3 = battle.FortificationOwners.IsEmpty ? null : battle.FortificationOwners.ToDictionary(pair => pair.Key.ToString(), pair => StoredText.Of(pair.Value)),
            Weather = battle.Weather is { } weather ? WeatherText(weather) : null,
            WeatherBonusLevel = battle.WeatherLevel == BonusLevel.Off ? null : StoredCombatText.Of(battle.WeatherLevel),
            TerrainBonusEnabled = battle.TerrainBonus,
            TechBonusLevel = battle.TechLevel == BonusLevel.Off ? null : StoredCombatText.Of(battle.TechLevel),
            TacticalTerrainKindByH3 = battle.TerrainKinds.ToDictionary(pair => pair.Key.ToString(), pair => StoredText.Of(pair.Value)),
            TacticalIsSeaportByH3 = Flags(battle.Seaports),
            TacticalIsAirportByH3 = Flags(battle.Airports),
            TacticalIsUrbanByH3 = Flags(battle.Urban),
            TacticalIsRubbleByH3 = Flags(battle.Rubble),
            InitialPlacedSubUnitCountByParentId = battle.InitialPlaced.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            SubUnits =
            [
                .. battle.SubUnits.Select(unit => new StoredSubUnit(
                    unit.Id.ToString(), unit.Parent.ToString(), StoredText.Of(unit.Owner), StoredText.Of(unit.Type), unit.Cell.ToString(), unit.EmbarkedOn?.ToString(), unit.IsMercenary, unit.Origin is { } origin ? WriteOrigin(origin) : null) { StepsLost = unit.StepsLost }),
            ],
            DestroyedParents =
            [
                .. battle.DestroyedParents.Select(parent => new StoredDestroyedParent(
                    StoredText.Of(parent.Unit.Id), StoredText.Of(parent.Unit.Owner), StoredText.Of(parent.Unit.Cell), WriteOrigin(parent.Unit.Origin), parent.Unit.DisplayOrder,
                    parent.Unit.FormedTurn, parent.Unit.IsMercenary, parent.Unit.Carrier is { } carrier ? StoredText.Of(carrier) : null, parent.DisplayName)),
            ],
        };
        return StoredJson.Write(stored);
    }

    /// <summary>Reads a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the battle from the match file.</para>
    /// <para>When to use: When the match is read.</para>
    /// <para>Expected outcome: The battle that <see cref="Write"/> was given.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when a field is missing or wrong.</para>
    /// </remarks>
    /// <param name="json">The stored text.</param>
    public static Battle Read(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        StoredBattle stored = StoredJson.Read<StoredBattle>(json);
        GameLog.Debug("Reading the battle {0}", stored.BattleId);
        Owner opposing = StoredText.ParseOwner(stored.OpposingPartyId);
        BattleParties parties = stored.LeadPartyId is { } lead
            ? new BattleParties(StoredText.ParseOwner(lead), opposing, BattleShape.TwoParty)
            : new BattleParties(StoredText.ParseOwner(stored.HumanPartyId ?? throw new MatchStorageException("The stored battle names no lead party and no human party.")), opposing, BattleShape.WithHuman);
        return new Battle(
            new BattleId(stored.BattleId), StoredText.ParseCell(stored.EnclosingStrategicH3Index), stored.StrategicTurnNumber, parties,
            [.. stored.SubUnits.Select(ReadSubUnit)])
        {
            Beat = stored.TacticalTurnNumber,
            QuietBeatStreak = stored.QuietBeatStreak,
            LastBeatActivity = stored.LastBeatActivity is { } activity ? new BeatActivity(activity.BeatNumber, activity.LeadShots, activity.OpposingShots, activity.MeleeFought) : null,
            EndReason = stored.AiOnlyEndReason is { } reason ? ParseEndReason(reason) : null,
            FortificationOwners = (stored.TacticalFortificationOwnerByH3 ?? []).ToImmutableSortedDictionary(pair => StoredText.ParseCell(pair.Key), pair => StoredText.ParseOwner(pair.Value)),
            Weather = stored.Weather is { } weather ? ParseWeather(weather) : null,
            WeatherLevel = stored.WeatherBonusLevel is { } weatherLevel ? StoredCombatText.ParseBonusLevel(weatherLevel) : BonusLevel.Off,
            TerrainBonus = stored.TerrainBonusEnabled,
            TechLevel = stored.TechBonusLevel is { } techLevel ? StoredCombatText.ParseBonusLevel(techLevel) : BonusLevel.Off,
            TerrainKinds = stored.TacticalTerrainKindByH3.ToImmutableSortedDictionary(pair => StoredText.ParseCell(pair.Key), pair => StoredText.ParseTerrain(pair.Value)),
            Seaports = Cells(stored.TacticalIsSeaportByH3),
            Airports = Cells(stored.TacticalIsAirportByH3),
            Urban = Cells(stored.TacticalIsUrbanByH3),
            Rubble = Cells(stored.TacticalIsRubbleByH3),
            InitialPlaced = stored.InitialPlacedSubUnitCountByParentId.ToImmutableSortedDictionary(pair => StoredText.ParseUnit(pair.Key), pair => pair.Value),
            DestroyedParents =
            [
                .. stored.DestroyedParents.Select(parent => new DestroyedBattleParent(
                    new MatchUnit(StoredText.ParseUnit(parent.Id), StoredText.ParseOwner(parent.Player), StoredText.ParseCell(parent.H3Index), ReadOrigin(parent.Origin), parent.DisplayOrder)
                    {
                        FormedTurn = parent.FormedTurn,
                        IsMercenary = parent.IsMercenary,
                        Carrier = parent.Carrier is { } carrier ? StoredText.ParseUnit(carrier) : null,
                    },
                    parent.DisplayName)),
            ],
        };
    }

    /// <summary>Gives the stored text of an end reason.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyEndReason</c> strings.</para>
    /// <para>When to use: When a battle is written.</para>
    /// <para>Expected outcome: <c>elimination</c>, <c>mutual</c>, <c>idle</c>, <c>quiet</c>, <c>exit</c> or <c>beat_limit</c>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a reason.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    public static string EndReasonText(BattleEndReason reason) => reason switch
    {
        BattleEndReason.Elimination => "elimination",
        BattleEndReason.Mutual => "mutual",
        BattleEndReason.Idle => "idle",
        BattleEndReason.Quiet => "quiet",
        BattleEndReason.Exit => "exit",
        BattleEndReason.BeatLimit => "beat_limit",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not an end reason."),
    };

    /// <summary>Reads an end reason.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="EndReasonText"/>.</para>
    /// <para>When to use: When a battle is read.</para>
    /// <para>Expected outcome: The reason.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for text that is not a reason.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static BattleEndReason ParseEndReason(string text) =>
        Enum.GetValues<BattleEndReason>().Where(reason => string.Equals(EndReasonText(reason), text, StringComparison.Ordinal)).Select(reason => (BattleEndReason?)reason).FirstOrDefault()
        ?? throw new MatchStorageException(string.Create(CultureInfo.InvariantCulture, $"The match file names the unknown battle end reason '{text}'."));

    /// <summary>Gives the stored text of a weather.</summary>
    /// <remarks>
    /// <para>Purpose: One spelling for writing and reading, compared exactly as the rules compare weather.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: The lower case name of the weather.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The weather.</param>
    private static string WeatherText(WeatherState weather) => weather.ToString().ToLowerInvariant();

    /// <summary>Reads a weather name.</summary>
    /// <remarks>
    /// <para>Purpose: Turns stored text into a weather state.</para>
    /// <para>When to use: When a battle is read.</para>
    /// <para>Expected outcome: The weather.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for text that is not a weather.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static WeatherState ParseWeather(string text) =>
        Enum.GetValues<WeatherState>().Where(state => string.Equals(WeatherText(state), text, StringComparison.Ordinal)).Select(state => (WeatherState?)state).FirstOrDefault()
        ?? throw new MatchStorageException(string.Create(CultureInfo.InvariantCulture, $"The match file names the unknown weather '{text}'."));

    /// <summary>Makes the stored map of true flags for some cells.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>Record&lt;string, boolean&gt;</c> of true cells, left out when empty.</para>
    /// <para>When to use: When a battle is written.</para>
    /// <para>Expected outcome: Cell to true in cell order, or null for no cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells.</param>
    private static Dictionary<string, bool>? Flags(ImmutableSortedSet<HexCell> cells) => cells.IsEmpty ? null : cells.ToDictionary(cell => cell.ToString(), _ => true);

    /// <summary>Reads the cells that a stored flag map marks.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="Flags"/>.</para>
    /// <para>When to use: When a battle is read.</para>
    /// <para>Expected outcome: The cells whose flag is true.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a cell that is not one.</para>
    /// </remarks>
    /// <param name="flags">The stored map, or null.</param>
    private static ImmutableSortedSet<HexCell> Cells(Dictionary<string, bool>? flags) =>
        [.. (flags ?? []).Where(pair => pair.Value).Select(pair => StoredText.ParseCell(pair.Key))];

    /// <summary>Reads one stored sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of the sub-unit part of <see cref="Write"/>.</para>
    /// <para>When to use: When a battle is read.</para>
    /// <para>Expected outcome: The sub-unit.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an id or a cell that is not one, a parent that is not the id's own, or lost steps that its type cannot hold.</para>
    /// </remarks>
    /// <param name="stored">The stored sub-unit.</param>
    private static SubUnit ReadSubUnit(StoredSubUnit stored)
    {
        SubUnit unit = ReadSubUnitRow(stored);
        if (unit.StepsLost < 0 || unit.StepsLost >= UnitStrength.MaxHitsWithStepLosses(unit.Type))
        {
            throw new MatchStorageException(string.Create(CultureInfo.InvariantCulture, $"The match file says that the sub-unit '{stored.Id}' has lost {unit.StepsLost} steps."));
        }

        return string.Equals(unit.Parent.ToString(), stored.ParentUnitId, StringComparison.Ordinal)
            ? unit
            : throw new MatchStorageException(string.Create(CultureInfo.InvariantCulture, $"The match file gives the sub-unit '{stored.Id}' the parent '{stored.ParentUnitId}'."));
    }

    /// <summary>Builds a sub-unit from its stored row.</summary>
    /// <remarks>
    /// <para>Purpose: The row's fields, before the parent is checked.</para>
    /// <para>When to use: By <see cref="ReadSubUnit"/>.</para>
    /// <para>Expected outcome: The sub-unit.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an id or a cell that is not one.</para>
    /// </remarks>
    /// <param name="stored">The stored sub-unit.</param>
    private static SubUnit ReadSubUnitRow(StoredSubUnit stored) =>
        new(ParseSubUnit(stored.Id), StoredText.ParseOwner(stored.Player), StoredText.ParseUnitType(stored.UnitType), StoredText.ParseCell(stored.H3Index))
        {
            EmbarkedOn = stored.EmbarkedOnSubUnitId is { } carrier ? ParseSubUnit(carrier) : null,
            IsMercenary = stored.IsMercenary,
            StepsLost = stored.StepsLost,
            Origin = stored.Origin is { } origin ? ReadOrigin(origin) : null,
        };

    /// <summary>Writes a sub-unit's origin.</summary>
    /// <remarks>
    /// <para>Purpose: The origin of a sub-unit in the match file.</para>
    /// <para>When to use: When a battle is written.</para>
    /// <para>Expected outcome: Plain data with the cells and the terrain as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin.</param>
    private static StoredOrigin WriteOrigin(UnitOrigin origin) =>
        new(origin.StrategicCell.ToString(), origin.TacticalCell?.ToString(), StoredText.Of(origin.Terrain), origin.IsUrban, origin.Country, origin.Area);

    /// <summary>Reads a sub-unit's origin.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="WriteOrigin"/>.</para>
    /// <para>When to use: When a battle is read.</para>
    /// <para>Expected outcome: The origin.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a cell or terrain that is not one.</para>
    /// </remarks>
    /// <param name="stored">The stored origin.</param>
    private static UnitOrigin ReadOrigin(StoredOrigin stored) =>
        new(StoredText.ParseCell(stored.StrategicCell), stored.TacticalCell is { } tactical ? StoredText.ParseCell(tactical) : null, StoredText.ParseTerrain(stored.Terrain), stored.IsUrban)
        {
            Country = stored.Country,
            Area = stored.Area,
        };

    /// <summary>Reads a sub-unit id.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses an id that is not one with the file's own exception.</para>
    /// <para>When to use: By <see cref="ReadSubUnit"/>.</para>
    /// <para>Expected outcome: The id.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for text that is not an id.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static SubUnitId ParseSubUnit(string text) =>
        SubUnitId.TryParse(text) ?? throw new MatchStorageException(string.Create(CultureInfo.InvariantCulture, $"The match file names the sub-unit '{text}', which is not an id."));
}
