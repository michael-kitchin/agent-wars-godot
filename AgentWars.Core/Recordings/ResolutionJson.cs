namespace AgentWars.Core.Recordings;

/// <summary>The payload of a recorded resolution row.</summary>
/// <remarks>
/// <para>Purpose: The row holds a kind and the result. Only these two are read.</para>
/// <para>When to use: As the type for <see cref="RecordingRows.Unpack{T}"/> of a resolution row.</para>
/// <para>Expected outcome: The result of a strategic turn, or a tactical one that is ignored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind, strategic or tactical.</param>
/// <param name="Result">The result.</param>
internal sealed record ResolutionRowJson(string? Kind, ResolutionJson? Result);

/// <summary>A missile launch of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds who fired from where at which hex. The unit ID tells a launched missile from a lost one.</para>
/// <para>When to use: In <see cref="ResolutionJson.MissileLaunches"/>.</para>
/// <para>Expected outcome: Texts that the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The missile.</param>
/// <param name="Player">The owner.</param>
/// <param name="FromH3Index">The hex it flew from.</param>
/// <param name="TargetH3Index">The hex it hit.</param>
internal sealed record LaunchJson(string? UnitId, string? Player, string? FromH3Index, string? TargetH3Index);

/// <summary>A sight line of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds which seat looks from one hex at another.</para>
/// <para>When to use: In <see cref="ResolutionJson.SightCues"/>.</para>
/// <para>Expected outcome: Texts that the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SeatId">The seat that sees.</param>
/// <param name="FromH3Index">The hex it looks from.</param>
/// <param name="ToH3Index">The hex it sees.</param>
/// <param name="IsNewContact">Whether the contact is new this turn.</param>
internal sealed record SightCueJson(string? SeatId, string? FromH3Index, string? ToH3Index, bool? IsNewContact);

/// <summary>An air strike flight of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds one air unit's flight to its target.</para>
/// <para>When to use: In <see cref="ResolutionJson.AirStrikeMoves"/>.</para>
/// <para>Expected outcome: Texts that the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The air unit.</param>
/// <param name="Player">The owner.</param>
/// <param name="FromH3Index">The hex it flew from.</param>
/// <param name="TargetH3Index">The hex it struck.</param>
/// <param name="ReturnsToBase">Whether it flew back.</param>
internal sealed record AirMoveJson(string? UnitId, string? Player, string? FromH3Index, string? TargetH3Index, bool? ReturnsToBase);

/// <summary>An air drop flight of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds one transport's flight and the infantry it landed.</para>
/// <para>When to use: In <see cref="ResolutionJson.AirDropMoves"/>.</para>
/// <para>Expected outcome: Texts that the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The transport.</param>
/// <param name="Player">The owner.</param>
/// <param name="FromH3Index">The hex it flew from.</param>
/// <param name="TargetH3Index">The hex it dropped on.</param>
/// <param name="ReturnsToBase">Whether it flew back.</param>
/// <param name="InfantryUnitIds">The infantry that landed.</param>
internal sealed record AirDropJson(string? UnitId, string? Player, string? FromH3Index, string? TargetH3Index, bool? ReturnsToBase, List<string>? InfantryUnitIds);

/// <summary>A line of ranged fire of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds one shot's two hexes and its style. The file does not name the shooter's owner.</para>
/// <para>When to use: In <see cref="ResolutionJson.RangedResolutionShotLines"/>.</para>
/// <para>Expected outcome: Texts that the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="FromH3Index">The hex of the shooter.</param>
/// <param name="ToH3Index">The hex hit.</param>
/// <param name="LineStyle">The style, ranged or airStrike.</param>
internal sealed record ShotJson(string? FromH3Index, string? ToH3Index, string? LineStyle);

/// <summary>A unit that a recorded result removed.</summary>
/// <remarks>
/// <para>Purpose: Holds the ID, owner and hex of a lost unit, and nothing of its origin.</para>
/// <para>When to use: In the removed-unit lists of <see cref="ResolutionJson"/>.</para>
/// <para>Expected outcome: Texts that the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit.</param>
/// <param name="Player">The owner.</param>
/// <param name="H3Index">The hex where it was lost.</param>
internal sealed record RemovedUnitJson(string? Id, string? Player, string? H3Index);

/// <summary>A march of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds one unit's move and, when the file has it, the hexes of its path.</para>
/// <para>When to use: In <see cref="ResolutionJson.HumanMoves"/> and <see cref="ResolutionJson.AiMoves"/>.</para>
/// <para>Expected outcome: Texts that the reader checks. The owner is missing for cargo of a ship.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The unit.</param>
/// <param name="FromH3Index">The hex it left.</param>
/// <param name="ToH3Index">The hex it reached.</param>
/// <param name="Player">The owner, or null.</param>
/// <param name="PathH3Indexes">The hexes of its path, or null.</param>
internal sealed record MoveJson(string? UnitId, string? FromH3Index, string? ToH3Index, string? Player, List<string>? PathH3Indexes);

/// <summary>A die of a recorded result.</summary>
/// <remarks>
/// <para>Purpose: Holds one roll with its owner, unit type, hex, number and threshold.</para>
/// <para>When to use: As the target of the JSON reader. It declares only the members that a replay needs, so no other text of the file is ever read.</para>
/// <para>Expected outcome: A value with every member that the file holds, and null for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class DieJson
{
    /// <summary>Gets the kind.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>kind</c> of the recorded JSON, which is airStrike, antiAir, infrastructureCounterFire, ranged, returnFire, meleeAttack or meleeDefense.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Kind { get; init; }

    /// <summary>Gets the owner.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>player</c> of the recorded JSON, which is a seat ID or neutral.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Player { get; init; }

    /// <summary>Gets the unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>unitType</c> of the recorded JSON, which is null for the fire of an infrastructure.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? UnitType { get; init; }

    /// <summary>Gets the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>anchorH3Index</c> of the recorded JSON, which is where the die was rolled.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AnchorH3Index { get; init; }

    /// <summary>Gets the face.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>face</c> of the recorded JSON, which is the number rolled.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? Face { get; init; }

    /// <summary>Gets the threshold.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>threshold</c> of the recorded JSON, which is the number that had to be reached.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Threshold { get; init; }

    /// <summary>Gets the infrastructure type.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>infrastructureType</c> of the recorded JSON, which names the target of a counter fire die.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? InfrastructureType { get; init; }
}

/// <summary>The strategic result of a recorded turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the members of a result that the animation of a replay needs. The commanders' strategy, the report counts and every text are left out.</para>
/// <para>When to use: As the target of the JSON reader. It declares only the members that a replay needs, so no other text of the file is ever read.</para>
/// <para>Expected outcome: A value with every member that the file holds, and null for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ResolutionJson
{
    /// <summary>Gets the missile launches.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>missileLaunches</c> of the recorded JSON, which lists every missile that was fired.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<LaunchJson>? MissileLaunches { get; init; }

    /// <summary>Gets the sight lines.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>sightCues</c> of the recorded JSON, which lists who saw what at the start of the animation.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<SightCueJson>? SightCues { get; init; }

    /// <summary>Gets the air strike flights.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeMoves</c> of the recorded JSON, which lists the air units that flew a strike.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<AirMoveJson>? AirStrikeMoves { get; init; }

    /// <summary>Gets the air drop flights.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airDropMoves</c> of the recorded JSON, which lists the transports that dropped infantry.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<AirDropJson>? AirDropMoves { get; init; }

    /// <summary>Gets the shot lines.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedResolutionShotLines</c> of the recorded JSON, which lists the lines of ranged fire.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<ShotJson>? RangedResolutionShotLines { get; init; }

    /// <summary>Gets the all removed units.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>removedUnits</c> of the recorded JSON, which names every lost unit, also cargo that went down with its carrier.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RemovedUnitJson>? RemovedUnits { get; init; }

    /// <summary>Gets the units lost to missiles.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>missileStrikeRemovedUnits</c> of the recorded JSON, which lists the units that a missile destroyed.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RemovedUnitJson>? MissileStrikeRemovedUnits { get; init; }

    /// <summary>Gets the units lost to air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeRemovedUnits</c> of the recorded JSON, which lists the units lost in the air stage.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RemovedUnitJson>? AirStrikeRemovedUnits { get; init; }

    /// <summary>Gets the units lost to ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedRemovedUnits</c> of the recorded JSON, which lists the units lost in the ranged stage.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RemovedUnitJson>? RangedRemovedUnits { get; init; }

    /// <summary>Gets the units lost in melee.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>meleeRemovedUnits</c> of the recorded JSON, which lists the units lost in the melee stage.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RemovedUnitJson>? MeleeRemovedUnits { get; init; }

    /// <summary>Gets the marches of the human seats.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>humanMoves</c> of the recorded JSON, which lists the moves of the human seats and the cargo of every side.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<MoveJson>? HumanMoves { get; init; }

    /// <summary>Gets the marches of the AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>aiMoves</c> of the recorded JSON, which lists the moves of the AI seats.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<MoveJson>? AiMoves { get; init; }

    /// <summary>Gets the air dice.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>airStrikeDiceRolls</c> of the recorded JSON, which lists the dice of the air stage.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieJson>? AirStrikeDiceRolls { get; init; }

    /// <summary>Gets the ranged dice.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>rangedDiceRolls</c> of the recorded JSON, which lists the dice of the ranged stage.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieJson>? RangedDiceRolls { get; init; }

    /// <summary>Gets the melee dice.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>meleeDiceRolls</c> of the recorded JSON, which lists the dice of the melee stage.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieJson>? MeleeDiceRolls { get; init; }

    /// <summary>Gets the hexes lost without a fight.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>controlLossLightningHexes</c> of the recorded JSON, which lists the hexes that a person lost with no battle.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? ControlLossLightningHexes { get; init; }

    /// <summary>Gets the hex of the battle that was picked after Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>tacticalAutoStartH3Index</c> of the recorded JSON, which puts that battle before the turn that follows it.</para>
    /// <para>When to use: Read by the code that converts the recorded battle.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TacticalAutoStartH3Index { get; init; }
}
