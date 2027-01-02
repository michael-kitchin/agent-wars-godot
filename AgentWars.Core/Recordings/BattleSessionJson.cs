namespace AgentWars.Core.Recordings;

/// <summary>A sub-unit of a recorded battle.</summary>
/// <remarks>
/// <para>Purpose: One row of a recorded battle's units and of a beat's removed units.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The fields as the file holds them, not yet checked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The sub-unit's id.</param>
/// <param name="Player">The seat that owns it, or Neutral.</param>
/// <param name="UnitType">Its type.</param>
/// <param name="H3Index">Its tactical cell.</param>
internal sealed record BattleSubUnitJson(string? Id, string? Player, string? UnitType, string? H3Index)
{
    /// <summary>Gets the sub-unit that carries this one.</summary>
    /// <remarks>
    /// <para>Purpose: Cargo shows with its carrier.</para>
    /// <para>When to use: When the row is converted.</para>
    /// <para>Expected outcome: The carrier's id, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? EmbarkedOnSubUnitId { get; init; }

    /// <summary>Gets whether the unit is a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Mercenaries are marked on the map.</para>
    /// <para>When to use: When the row is converted.</para>
    /// <para>Expected outcome: True only when the file says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? IsMercenary { get; init; }
}

/// <summary>The battle that an Electron snapshot holds.</summary>
/// <remarks>
/// <para>Purpose: Only the fields that a board needs are read, so that no other text of the file is looked at.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The fields as the file holds them, not yet checked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleSessionJson
{
    /// <summary>Gets the battle's id.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>battleId</c> of the recorded JSON, which ties a snapshot to its rows.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? BattleId { get; init; }

    /// <summary>Gets the seat that leads the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>leadPartyId</c> of the recorded JSON, which is the person's seat, or an AI seat when no person fights.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? LeadPartyId { get; init; }

    /// <summary>Gets the other side.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>opposingPartyId</c> of the recorded JSON, which may be a seat or Neutral.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OpposingPartyId { get; init; }

    /// <summary>Gets the number of beats in a row without a fight.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>quietBeatStreak</c> of the recorded JSON, which the battle's stalemate rule counts.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? QuietBeatStreak { get; init; }

    /// <summary>Gets why a battle between AI sides ended.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>aiOnlyEndReason</c> of the recorded JSON, which is there only once such a battle has ended by a rule.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AiOnlyEndReason { get; init; }

    /// <summary>Gets the world map's hex of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>enclosingStrategicH3Index</c> of the recorded JSON, on which the battle is fought.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? EnclosingStrategicH3Index { get; init; }

    /// <summary>Gets every cell of the board.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalChildH3Indexes</c> of the recorded JSON, the surrounding ones included.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? TacticalChildH3Indexes { get; init; }

    /// <summary>Gets the cells inside the battle's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>coreChildH3Indexes</c> of the recorded JSON, without the surrounding ones.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? CoreChildH3Indexes { get; init; }

    /// <summary>Gets who owns the fortification on each fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalFortificationOwnerByH3</c> of the recorded JSON, keyed by cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, string>? TacticalFortificationOwnerByH3 { get; init; }

    /// <summary>Gets the turn in which the battle is fought.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>strategicTurnNumber</c> of the recorded JSON, which must match the row's turn.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? StrategicTurnNumber { get; init; }

    /// <summary>Gets the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalTurnNumber</c> of the recorded JSON, counted from 1, which must match the row's beat.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? TacticalTurnNumber { get; init; }

    /// <summary>Gets the terrain of each cell.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalTerrainKindByH3</c> of the recorded JSON, keyed by cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, string>? TacticalTerrainKindByH3 { get; init; }

    /// <summary>Gets which cells hold a seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalIsSeaportByH3</c> of the recorded JSON, keyed by cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsSeaportByH3 { get; init; }

    /// <summary>Gets which cells hold an airport.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalIsAirportByH3</c> of the recorded JSON, keyed by cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsAirportByH3 { get; init; }

    /// <summary>Gets which cells are urban.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalIsUrbanByH3</c> of the recorded JSON, keyed by cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsUrbanByH3 { get; init; }

    /// <summary>Gets which cells are rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalIsRubbleByH3</c> of the recorded JSON, keyed by cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, bool>? TacticalIsRubbleByH3 { get; init; }

    /// <summary>Gets the sides of each cell that a road crosses.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalRoadSidesByH3</c> of the recorded JSON, one flag for each side.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, List<bool>>? TacticalRoadSidesByH3 { get; init; }

    /// <summary>Gets the sides of each cell that a railway crosses.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalRailSidesByH3</c> of the recorded JSON, one flag for each side.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, List<bool>>? TacticalRailSidesByH3 { get; init; }

    /// <summary>Gets the sub-units on the board.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>subUnits</c> of the recorded JSON, those carried by another one included.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BattleSubUnitJson>? SubUnits { get; init; }
}

/// <summary>The part of a recorded snapshot row that holds a battle.</summary>
/// <remarks>
/// <para>Purpose: A beat's snapshot also holds the whole match, which <see cref="SnapshotRowJson"/> reads.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The battle, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Snapshot">The snapshot.</param>
internal sealed record BattleSnapshotRowJson(BattleSnapshotJson? Snapshot);

/// <summary>A recorded snapshot, as far as a battle needs it.</summary>
/// <remarks>
/// <para>Purpose: Names the battle of the snapshot.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The battle, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TacticalBattleSession">The battle.</param>
internal sealed record BattleSnapshotJson(BattleSessionJson? TacticalBattleSession);
