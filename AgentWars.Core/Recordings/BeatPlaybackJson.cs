namespace AgentWars.Core.Recordings;

/// <summary>A recorded result row of a battle's beat.</summary>
/// <remarks>
/// <para>Purpose: Holds the playback of one beat.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The fields as the file holds them, not yet checked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Says whether the row is of a battle.</param>
/// <param name="Result">The result.</param>
internal sealed record BeatRowJson(string? Kind, BeatResultJson? Result);

/// <summary>The result of a recorded beat.</summary>
/// <remarks>
/// <para>Purpose: Holds the beat's playback.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The playback, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TacticalResolutionPlayback">The playback.</param>
internal sealed record BeatResultJson(BeatPlaybackJson? TacticalResolutionPlayback);

/// <summary>One recorded march.</summary>
/// <remarks>
/// <para>Purpose: Where a sub-unit went in a beat.</para>
/// <para>When to use: While a playback is converted.</para>
/// <para>Expected outcome: The fields as the file holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The sub-unit.</param>
/// <param name="FromH3Index">Where it started.</param>
/// <param name="ToH3Index">Where it ended.</param>
/// <param name="PathH3Indexes">The way it took, or null.</param>
internal sealed record BeatMoveJson(string? UnitId, string? FromH3Index, string? ToH3Index, List<string>? PathH3Indexes);

/// <summary>One recorded kill.</summary>
/// <remarks>
/// <para>Purpose: Who destroyed whom.</para>
/// <para>When to use: While a playback is converted.</para>
/// <para>Expected outcome: The fields as the file holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="VictimId">The destroyed sub-unit.</param>
/// <param name="KillerIds">Who destroyed it.</param>
internal sealed record BeatKillJson(string? VictimId, List<string>? KillerIds);

/// <summary>One recorded strike on a hex's buildings.</summary>
/// <remarks>
/// <para>Purpose: What an air strike destroyed.</para>
/// <para>When to use: While a playback is converted.</para>
/// <para>Expected outcome: The fields as the file holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The cell.</param>
/// <param name="TargetType">What was struck.</param>
/// <param name="ChangedRubbleCount">How many cells turned to rubble.</param>
/// <param name="DestroyedAirUnitsCount">How many air units were lost with it.</param>
internal sealed record BeatInfrastructureJson(string? H3Index, string? TargetType, int? ChangedRubbleCount, int? DestroyedAirUnitsCount);

/// <summary>One recorded loss of a fortification.</summary>
/// <remarks>
/// <para>Purpose: What a beat took from a fortified cell.</para>
/// <para>When to use: While a playback is converted.</para>
/// <para>Expected outcome: The fields as the file holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The cell.</param>
/// <param name="OwnerId">Its owner, or null.</param>
/// <param name="Lost">The levels lost.</param>
/// <param name="Remaining">The levels left.</param>
internal sealed record BeatFortificationJson(string? H3Index, string? OwnerId, int? Lost, int? Remaining);

/// <summary>One recorded air strike flight.</summary>
/// <remarks>
/// <para>Purpose: The flight that the playback draws.</para>
/// <para>When to use: While a playback is converted.</para>
/// <para>Expected outcome: The fields as the file holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The air sub-unit.</param>
/// <param name="Player">Its owner.</param>
/// <param name="UnitType">Its type.</param>
/// <param name="FromH3Index">Where it left.</param>
internal sealed record BeatStrikeMoveJson(string? UnitId, string? Player, string? UnitType, string? FromH3Index)
{
    public string? TargetH3Index { get; init; }

    public bool? ReturnsToBase { get; init; }

    public List<string>? InfantryUnitIds { get; init; }
}

/// <summary>The playback of a recorded beat.</summary>
/// <remarks>
/// <para>Purpose: Only what the animation of a beat needs.</para>
/// <para>When to use: While a battle of a recording is read.</para>
/// <para>Expected outcome: The fields as the file holds them, not yet checked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BeatPlaybackJson
{
    public List<BeatMoveJson>? HumanMoves { get; init; }

    public List<BeatMoveJson>? OpponentMoves { get; init; }

    public bool? HumanBeatHadSubmittedRangedOrAirOrders { get; init; }

    public bool? OpponentBeatHadSubmittedRangedOrAirOrders { get; init; }

    public List<string>? AiSeatsWithRangedOrAirOrders { get; init; }

    public List<string>? RangedCombatHexes { get; init; }

    public List<string>? RangedCasualtyHexes { get; init; }

    public List<BattleSubUnitJson>? RangedRemovedUnits { get; init; }

    public List<ShotJson>? RangedResolutionShotLines { get; init; }

    public List<BeatKillJson>? KillsByDirectFire { get; init; }

    public List<BeatKillJson>? KillsByReturnFire { get; init; }

    public List<BeatKillJson>? KillsByAirStrike { get; init; }

    public List<BeatKillJson>? KillsByMelee { get; init; }

    public List<BeatInfrastructureJson>? InfrastructureDestroyedEvents { get; init; }

    public List<BeatFortificationJson>? FortificationReports { get; init; }

    public int? AirStrikeAttemptCount { get; init; }

    public List<BeatStrikeMoveJson>? AirStrikeMoves { get; init; }

    public List<BeatStrikeMoveJson>? AirDropMoves { get; init; }

    public List<string>? AirStrikeHexes { get; init; }

    public List<string>? AirStrikeCasualtyHexes { get; init; }

    public List<BattleSubUnitJson>? AirStrikeRemovedUnits { get; init; }

    public List<string>? MeleeCombatHexes { get; init; }

    public List<string>? MeleeCasualtyHexes { get; init; }

    public List<BattleSubUnitJson>? MeleeRemovedUnits { get; init; }

    public List<DieJson>? AirStrikeDiceRolls { get; init; }

    public List<DieJson>? RangedDiceRolls { get; init; }

    public List<DieJson>? MeleeDiceRolls { get; init; }
}
