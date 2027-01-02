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
    /// <summary>Gets the cell that the flight goes to.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>targetH3Index</c> of the recorded JSON, where it strikes or drops.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TargetH3Index { get; init; }

    /// <summary>Gets whether the flight turns back.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>returnsToBase</c> of the recorded JSON, which the animation draws as a way home.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? ReturnsToBase { get; init; }

    /// <summary>Gets the infantry that the flight drops.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>infantryUnitIds</c> of the recorded JSON, which only an air drop has.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
    /// <summary>Gets the moves of the person's side.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>humanMoves</c> of the recorded JSON, which is empty when no person fights.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatMoveJson>? HumanMoves { get; init; }

    /// <summary>Gets the moves of every other side.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>opponentMoves</c> of the recorded JSON, which holds both sides of a battle between AI seats.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatMoveJson>? OpponentMoves { get; init; }

    /// <summary>Gets whether the person's side ordered fire or flights.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>humanBeatHadSubmittedRangedOrAirOrders</c> of the recorded JSON, which decides whether its fire stage is shown.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? HumanBeatHadSubmittedRangedOrAirOrders { get; init; }

    /// <summary>Gets whether the other side ordered fire or flights.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>opponentBeatHadSubmittedRangedOrAirOrders</c> of the recorded JSON, which counts only when no AI seat is named in <see cref="AiSeatsWithRangedOrAirOrders"/>.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? OpponentBeatHadSubmittedRangedOrAirOrders { get; init; }

    /// <summary>Gets the AI seats that ordered fire or flights.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>aiSeatsWithRangedOrAirOrders</c> of the recorded JSON, which tells two AI sides apart.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? AiSeatsWithRangedOrAirOrders { get; init; }

    /// <summary>Gets the cells of ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedCombatHexes</c> of the recorded JSON, where the animation marks a fight.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? RangedCombatHexes { get; init; }

    /// <summary>Gets the cells where ranged fire destroyed a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedCasualtyHexes</c> of the recorded JSON, where the animation marks a loss.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? RangedCasualtyHexes { get; init; }

    /// <summary>Gets the units that ranged fire destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedRemovedUnits</c> of the recorded JSON, as they stood before the fire.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BattleSubUnitJson>? RangedRemovedUnits { get; init; }

    /// <summary>Gets the lines of the shots.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedResolutionShotLines</c> of the recorded JSON, from the shooter's cell to the target's.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<ShotJson>? RangedResolutionShotLines { get; init; }

    /// <summary>Gets who destroyed whom by direct fire.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>killsByDirectFire</c> of the recorded JSON, one row for each destroyed unit.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatKillJson>? KillsByDirectFire { get; init; }

    /// <summary>Gets who destroyed whom by return fire.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>killsByReturnFire</c> of the recorded JSON, one row for each destroyed unit.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatKillJson>? KillsByReturnFire { get; init; }

    /// <summary>Gets who destroyed whom from the air.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>killsByAirStrike</c> of the recorded JSON, one row for each destroyed unit.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatKillJson>? KillsByAirStrike { get; init; }

    /// <summary>Gets who destroyed whom in close combat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>killsByMelee</c> of the recorded JSON, one row for each destroyed unit.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatKillJson>? KillsByMelee { get; init; }

    /// <summary>Gets the strikes that ruined a city, an airport or a seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>infrastructureDestroyedEvents</c> of the recorded JSON, each of which names the battle's world map hex.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatInfrastructureJson>? InfrastructureDestroyedEvents { get; init; }

    /// <summary>Gets what the beat did to fortifications.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>fortificationReports</c> of the recorded JSON, one row for each reported cell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatFortificationJson>? FortificationReports { get; init; }

    /// <summary>Gets how many air strikes were tried.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeAttemptCount</c> of the recorded JSON, the ones that were shot down included.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? AirStrikeAttemptCount { get; init; }

    /// <summary>Gets the flights of the air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeMoves</c> of the recorded JSON, which the animation draws.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatStrikeMoveJson>? AirStrikeMoves { get; init; }

    /// <summary>Gets the flights of the air drops.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airDropMoves</c> of the recorded JSON, each with the infantry that it drops.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BeatStrikeMoveJson>? AirDropMoves { get; init; }

    /// <summary>Gets the cells that were struck from the air.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeHexes</c> of the recorded JSON, where the animation marks a strike.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? AirStrikeHexes { get; init; }

    /// <summary>Gets the cells where the air stage destroyed a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeCasualtyHexes</c> of the recorded JSON, where the animation marks a loss.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? AirStrikeCasualtyHexes { get; init; }

    /// <summary>Gets the units that the air stage destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeRemovedUnits</c> of the recorded JSON, as they stood before the strikes.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BattleSubUnitJson>? AirStrikeRemovedUnits { get; init; }

    /// <summary>Gets the cells of close combat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>meleeCombatHexes</c> of the recorded JSON, where the animation marks a fight.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? MeleeCombatHexes { get; init; }

    /// <summary>Gets the cells where close combat destroyed a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>meleeCasualtyHexes</c> of the recorded JSON, where the animation marks a loss.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? MeleeCasualtyHexes { get; init; }

    /// <summary>Gets the units that close combat destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>meleeRemovedUnits</c> of the recorded JSON, as they stood before the fight.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<BattleSubUnitJson>? MeleeRemovedUnits { get; init; }

    /// <summary>Gets the dice of the air stage.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeDiceRolls</c> of the recorded JSON, in the order in which they fell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieJson>? AirStrikeDiceRolls { get; init; }

    /// <summary>Gets the dice of ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedDiceRolls</c> of the recorded JSON, in the order in which they fell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieJson>? RangedDiceRolls { get; init; }

    /// <summary>Gets the dice of close combat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>meleeDiceRolls</c> of the recorded JSON, in the order in which they fell.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieJson>? MeleeDiceRolls { get; init; }
}
