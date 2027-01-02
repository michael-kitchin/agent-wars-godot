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
    public string? BattleId { get; init; }

    public string? LeadPartyId { get; init; }

    public string? OpposingPartyId { get; init; }

    public int? QuietBeatStreak { get; init; }

    public string? AiOnlyEndReason { get; init; }

    public string? EnclosingStrategicH3Index { get; init; }

    public List<string>? TacticalChildH3Indexes { get; init; }

    public List<string>? CoreChildH3Indexes { get; init; }

    public Dictionary<string, string>? TacticalFortificationOwnerByH3 { get; init; }

    public int? StrategicTurnNumber { get; init; }

    public int? TacticalTurnNumber { get; init; }

    public Dictionary<string, string>? TacticalTerrainKindByH3 { get; init; }

    public Dictionary<string, bool>? TacticalIsSeaportByH3 { get; init; }

    public Dictionary<string, bool>? TacticalIsAirportByH3 { get; init; }

    public Dictionary<string, bool>? TacticalIsUrbanByH3 { get; init; }

    public Dictionary<string, bool>? TacticalIsRubbleByH3 { get; init; }

    public Dictionary<string, List<bool>>? TacticalRoadSidesByH3 { get; init; }

    public Dictionary<string, List<bool>>? TacticalRailSidesByH3 { get; init; }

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
