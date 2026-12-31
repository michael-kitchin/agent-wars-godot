using AgentWars.Core.Maps;

namespace AgentWars.Core.Storage;

/// <summary>The stored form of a battle, in the reference's field names.</summary>
/// <remarks>
/// <para>Purpose: Gives <see cref="BattleJson"/> a shape whose JSON has the field names of the reference's <c>TacticalBattleSnapshot</c>, so a stored battle reads like an exported one. The cells, the country of each cell and the road sides are not stored, because the map gives them.</para>
/// <para>When to use: Only by <see cref="BattleJson"/>.</para>
/// <para>Expected outcome: Plain data with camel-case names when serialized.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record StoredBattle
{
    /// <summary>The battle's id.</summary>
    /// <remarks>
    /// <para>Purpose: <c>battleId</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Text such as <c>tb-81263ffffffffff-4-1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string BattleId { get; init; } = string.Empty;

    /// <summary>The strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: <c>enclosingStrategicH3Index</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A cell's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string EnclosingStrategicH3Index { get; init; } = string.Empty;

    /// <summary>The strategic turn.</summary>
    /// <remarks>
    /// <para>Purpose: <c>strategicTurnNumber</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StrategicTurnNumber { get; init; }

    /// <summary>The beat.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalTurnNumber</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A beat number from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TacticalTurnNumber { get; init; }

    /// <summary>The lead party of a two-party battle.</summary>
    /// <remarks>
    /// <para>Purpose: <c>leadPartyId</c>, left out for a battle with a human.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A seat, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? LeadPartyId { get; init; }

    /// <summary>The human of a battle with a human.</summary>
    /// <remarks>
    /// <para>Purpose: The port's own field. The reference's human is understood, and the port names the seat.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A seat, or null for a two-party battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? HumanPartyId { get; init; }

    /// <summary>The opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: <c>opposingPartyId</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A seat or <c>neutral</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string OpposingPartyId { get; init; } = string.Empty;

    /// <summary>The quiet streak.</summary>
    /// <remarks>
    /// <para>Purpose: <c>quietBeatStreak</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A count, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? QuietBeatStreak { get; init; }

    /// <summary>The last beat's activity.</summary>
    /// <remarks>
    /// <para>Purpose: <c>lastBeatActivity</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: An object, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StoredBeatActivity? LastBeatActivity { get; init; }

    /// <summary>The end reason.</summary>
    /// <remarks>
    /// <para>Purpose: <c>aiOnlyEndReason</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Text such as <c>beat_limit</c>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AiOnlyEndReason { get; init; }

    /// <summary>The owner of each fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalFortificationOwnerByH3</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Cell to owner, in cell order, or null when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, string>? TacticalFortificationOwnerByH3 { get; init; }

    /// <summary>The frozen weather.</summary>
    /// <remarks>
    /// <para>Purpose: <c>weather</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: <c>mild</c>, <c>rain</c>, <c>snow</c> or <c>heat</c>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Weather { get; init; }

    /// <summary>The weather bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: <c>weatherBonusLevel</c>, left out when the bonus is off.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: <c>low</c> or <c>high</c>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? WeatherBonusLevel { get; init; }

    /// <summary>Whether the terrain bonus is on.</summary>
    /// <remarks>
    /// <para>Purpose: <c>terrainBonusEnabled</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TerrainBonusEnabled { get; init; }

    /// <summary>The tech bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: <c>techBonusLevel</c>, left out when the bonus is off.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: <c>low</c> or <c>high</c>, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TechBonusLevel { get; init; }

    /// <summary>The terrain of each cell.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalTerrainKindByH3</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Cell to terrain kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, string> TacticalTerrainKindByH3 { get; init; } = [];

    /// <summary>The seaport cells.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalIsSeaportByH3</c>, with true for each cell.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Cell to true, or null when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsSeaportByH3 { get; init; }

    /// <summary>The airport cells.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalIsAirportByH3</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Cell to true, or null when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsAirportByH3 { get; init; }

    /// <summary>The urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalIsUrbanByH3</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Cell to true, or null when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsUrbanByH3 { get; init; }

    /// <summary>The rubble cells.</summary>
    /// <remarks>
    /// <para>Purpose: <c>tacticalIsRubbleByH3</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Cell to true, or null when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsRubbleByH3 { get; init; }

    /// <summary>The count of sub-units placed for each parent.</summary>
    /// <remarks>
    /// <para>Purpose: <c>initialPlacedSubUnitCountByParentId</c>.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: Parent to count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, int> InitialPlacedSubUnitCountByParentId { get; init; } = [];

    /// <summary>The sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: <c>subUnits</c>, in the battle's order.</para>
    /// <para>When to use: By the reader and writer.</para>
    /// <para>Expected outcome: One entry for each sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<StoredSubUnit> SubUnits { get; init; } = [];

    /// <summary>The parent units that were destroyed in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what the battle's end applies to the strategic units.</para>
    /// <para>When to use: When a battle is written and read.</para>
    /// <para>Expected outcome: Empty when no parent was destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<StoredDestroyedParent> DestroyedParents { get; init; } = [];
}

/// <summary>The stored form of a beat's activity.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>lastBeatActivity</c> object.</para>
/// <para>When to use: In <see cref="StoredBattle.LastBeatActivity"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="BeatNumber">The beat.</param>
/// <param name="LeadShots">The lead party's shots.</param>
/// <param name="OpposingShots">The opposing party's shots.</param>
/// <param name="MeleeFought">Whether melee was fought.</param>
internal sealed record StoredBeatActivity(int BeatNumber, int LeadShots, int OpposingShots, bool MeleeFought);

/// <summary>The stored form of a sub-unit.</summary>
/// <remarks>
/// <para>Purpose: The reference's sub-unit fields that the port keeps.</para>
/// <para>When to use: In <see cref="StoredBattle.SubUnits"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The sub-unit's id.</param>
/// <param name="ParentUnitId">The parent's id.</param>
/// <param name="Player">The owner: a seat or <c>neutral</c>.</param>
/// <param name="UnitType">The unit type's name.</param>
/// <param name="H3Index">The cell.</param>
/// <param name="EmbarkedOnSubUnitId">The carrier's sub-unit id, or null.</param>
/// <param name="IsMercenary">Whether the parent is hired.</param>
/// <param name="Origin">The origin the sub-unit took from its parent, or null in a file that holds none.</param>
internal sealed record StoredSubUnit(string Id, string ParentUnitId, string Player, string UnitType, string H3Index, string? EmbarkedOnSubUnitId, bool IsMercenary, StoredOrigin? Origin = null)
{
    /// <summary>The steps that the sub-unit has lost.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a sub-unit's damage through a save.</para>
    /// <para>When to use: When a battle is written and read.</para>
    /// <para>Expected outcome: 0 in a file that holds no value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepsLost { get; init; }
}

/// <summary>A sub-unit's stored origin.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>origin</c> of a sub-unit snapshot, in the port's types. A sub-unit keeps it after the roster row of its parent is gone.</para>
/// <para>When to use: In <see cref="StoredSubUnit"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StrategicCell">The birth hex.</param>
/// <param name="TacticalCell">The birth tactical cell, or null.</param>
/// <param name="Terrain">The birth terrain's name.</param>
/// <param name="IsUrban">Whether the birth cell is urban.</param>
/// <param name="Country">The birth country, or null.</param>
/// <param name="Area">The birth area, or null.</param>
internal sealed record StoredOrigin(string StrategicCell, string? TacticalCell, string Terrain, bool IsUrban, BirthCountry? Country, OriginArea? Area);

/// <summary>A destroyed parent unit as the match file holds it.</summary>
/// <remarks>
/// <para>Purpose: Carries the whole strategic unit and its display name, because the unit is gone from the state.</para>
/// <para>When to use: Inside <see cref="StoredBattle"/>.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit's ID.</param>
/// <param name="Player">The owner.</param>
/// <param name="H3Index">The strategic hex.</param>
/// <param name="Origin">Where the unit was formed.</param>
/// <param name="DisplayOrder">The display number.</param>
/// <param name="FormedTurn">The turn the unit was formed.</param>
/// <param name="IsMercenary">Whether the unit was hired.</param>
/// <param name="Carrier">The carrier's ID, if any.</param>
/// <param name="DisplayName">The name shown for the unit.</param>
internal sealed record StoredDestroyedParent(string Id, string Player, string H3Index, StoredOrigin Origin, int DisplayOrder, int FormedTurn, bool IsMercenary, string? Carrier, string DisplayName);
