using System.Collections.Immutable;
using System.Text.Json;

namespace AgentWars.Core.Recordings;

/// <summary>The payload of a recorded snapshot row.</summary>
/// <remarks>
/// <para>Purpose: The row holds a view, a seat ID and the snapshot. Only the snapshot is read.</para>
/// <para>When to use: As the type for <see cref="RecordingRows.Unpack{T}"/> of a snapshot row.</para>
/// <para>Expected outcome: The snapshot, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Snapshot">The snapshot of the strategic game.</param>
internal sealed record SnapshotRowJson(SnapshotJson? Snapshot);

/// <summary>The victory rule of a recorded match.</summary>
/// <remarks>
/// <para>Purpose: Holds the two members of <c>victory</c>.</para>
/// <para>When to use: In <see cref="SnapshotJson.Victory"/>.</para>
/// <para>Expected outcome: The rule text and the limit, which is null without one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rule">The rule text.</param>
/// <param name="TurnLimit">The turn limit, or null.</param>
internal sealed record SnapshotVictoryJson(string? Rule, int? TurnLimit);

/// <summary>The map of a recorded match.</summary>
/// <remarks>
/// <para>Purpose: Holds the map ID. The map's display name is never read.</para>
/// <para>When to use: In <see cref="SnapshotJson.GameMap"/>.</para>
/// <para>Expected outcome: The ID, which is checked against the catalog before it is used.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The map ID.</param>
internal sealed record SnapshotMapJson(string? Id);

/// <summary>The flag of a recorded unit's origin.</summary>
/// <remarks>
/// <para>Purpose: Holds the two codes that the flag of a unit comes from. The names of countries and areas are never read.</para>
/// <para>When to use: In <see cref="SnapshotUnitJson.Origin"/>.</para>
/// <para>Expected outcome: Codes that are used only when they look like an area code.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="BirthSubdivisionCode">The code of the subdivision, or null.</param>
/// <param name="BirthCountryCode">The code of the country, or null.</param>
internal sealed record SnapshotOriginJson(string? BirthSubdivisionCode, string? BirthCountryCode);

/// <summary>A unit of a recorded snapshot.</summary>
/// <remarks>
/// <para>Purpose: Holds what a view needs of a unit and the carrier it is aboard.</para>
/// <para>When to use: In <see cref="SnapshotJson.Units"/>.</para>
/// <para>Expected outcome: Text for the ID, the owner and the hex, which the reader checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit ID.</param>
/// <param name="Player">The owner: a seat ID or neutral.</param>
/// <param name="H3Index">The hex.</param>
/// <param name="DisplayOrder">The display number.</param>
/// <param name="Origin">The flag codes.</param>
/// <param name="EmbarkedOnCarrierUnitId">The ID of the carrier, or null.</param>
internal sealed record SnapshotUnitJson(string? Id, string? Player, string? H3Index, int? DisplayOrder, SnapshotOriginJson? Origin, string? EmbarkedOnCarrierUnitId)
{
    /// <summary>Gets the mercenary flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>isMercenary</c> of the recorded JSON. A hired unit does not count toward its side's Forces.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: True for a hired unit, and null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? IsMercenary { get; init; }
}

/// <summary>The controller of one recorded hex.</summary>
/// <remarks>
/// <para>Purpose: One row of the territory.</para>
/// <para>When to use: In <see cref="SnapshotJson.StrategicControl"/>.</para>
/// <para>Expected outcome: A hex and its controller, which is null when nobody controls it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The hex.</param>
/// <param name="ControllerPlayerId">The controller, or null.</param>
internal sealed record SnapshotControlJson(string? H3Index, string? ControllerPlayerId);

/// <summary>The current counts of one recorded hex.</summary>
/// <remarks>
/// <para>Purpose: One row of the infrastructure, with damage and fortifications.</para>
/// <para>When to use: In <see cref="SnapshotJson.StrategicInfrastructure"/>.</para>
/// <para>Expected outcome: Counts of at least 0.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The hex.</param>
/// <param name="UrbanHexCount">The urban cells now.</param>
/// <param name="AirportCount">The airports now.</param>
/// <param name="SeaportCount">The seaports now.</param>
/// <param name="FortifiedCount">The fortified cells now.</param>
internal sealed record SnapshotInfrastructureJson(string? H3Index, int? UrbanHexCount, int? AirportCount, int? SeaportCount, int? FortifiedCount);

/// <summary>A seat of a recorded snapshot.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts about one side that a view lists.</para>
/// <para>When to use: As the target of the JSON reader. It declares only the members that a replay needs, so no other text of the file is ever read.</para>
/// <para>Expected outcome: A value with every member that the file holds, and null for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SnapshotSeatJson
{
    /// <summary>Gets the seat ID.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>seatId</c> of the recorded JSON, which is the Electron game's text, such as opponent2.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? SeatId { get; init; }

    /// <summary>Gets the seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>seatOrder</c> of the recorded JSON, which starts at 1 and gives the seat its number and color.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? SeatOrder { get; init; }

    /// <summary>Gets the kind.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>kind</c> of the recorded JSON, which is human or ai.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Kind { get; init; }

    /// <summary>Gets the home region.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>homeRegion</c> of the recorded JSON, which is a home ID or, in older files, its display name.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? HomeRegion { get; init; }

    /// <summary>Gets the nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>nickname</c> of the recorded JSON, which is the one text of the file that reaches the screen, after it is cleaned.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Nickname { get; init; }

    /// <summary>Gets the knockout turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>outTurn</c> of the recorded JSON, which is set once the seat is out.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? OutTurn { get; init; }

    /// <summary>Gets the knockout seat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>outBy</c> of the recorded JSON, which names the seat that put it out.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OutBy { get; init; }

    /// <summary>Gets the knockout reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>outReasons</c> of the recorded JSON, which lists why it is out.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? OutReasons { get; init; }

    /// <summary>Gets the place.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>place</c> of the recorded JSON, which is its final place.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Place { get; init; }

    /// <summary>Gets the consultations that the seat finished.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>consultationCount</c> of the recorded JSON as it is, because a value of the wrong kind must not refuse the whole recording.</para>
    /// <para>When to use: Read by <see cref="RecordedCommanders"/>, which accepts only the kind it expects and counts anything else as missing.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonElement? ConsultationCount { get; init; }

    /// <summary>Gets the seat's model cost in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>costUsd</c> of the recorded JSON as it is, because a value of the wrong kind must not refuse the whole recording.</para>
    /// <para>When to use: Read by <see cref="RecordedCommanders"/>, which accepts only the kind it expects and counts anything else as missing.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonElement? CostUsd { get; init; }

    /// <summary>Gets the seat's thinking time in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>thinkTimeMs</c> of the recorded JSON as it is, because a value of the wrong kind must not refuse the whole recording.</para>
    /// <para>When to use: Read by <see cref="RecordedCommanders"/>, which accepts only the kind it expects and counts anything else as missing.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonElement? ThinkTimeMs { get; init; }

    /// <summary>Gets the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>commander</c> of the recorded JSON as it is. Only its members <c>modelId</c>, <c>reasoningEffort</c>, <c>doctrineChoice</c> and <c>doctrine</c> are ever read, and nothing else of it, such as the key flag or the provider sort.</para>
    /// <para>When to use: Read by <see cref="RecordedCommanders"/>.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonElement? Commander { get; init; }
}

/// <summary>The strategic snapshot of a recorded turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the members of a snapshot that a replay reads.</para>
/// <para>When to use: As the target of the JSON reader. It declares only the members that a replay needs, so no other text of the file is ever read.</para>
/// <para>Expected outcome: A value with every member that the file holds, and null for the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SnapshotJson
{
    /// <summary>Gets the turn number.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>turnNumber</c> of the recorded JSON, which the snapshot is of.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? TurnNumber { get; init; }

    /// <summary>Gets the size of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>gameSize</c> of the recorded JSON, which is small, medium or large.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? GameSize { get; init; }

    /// <summary>Gets the victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>victory</c> of the recorded JSON, which holds the rule and the turn limit.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SnapshotVictoryJson? Victory { get; init; }

    /// <summary>Gets the fog of war flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>fogOfWarEnabled</c> of the recorded JSON, which says whether fog was on.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? FogOfWarEnabled { get; init; }

    /// <summary>Gets the sight cues option.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>sightCues</c> of the recorded JSON, which says whether the option was on.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing. The reference's Settings shows a missing value as on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? SightCues { get; init; }

    /// <summary>Gets the game over flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>gameOver</c> of the recorded JSON, which is set once the match has ended.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? GameOver { get; init; }

    /// <summary>Gets the winner.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>winner</c> of the recorded JSON, which is a seat ID, or empty when no side won.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Winner { get; init; }

    /// <summary>Gets the end reason.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>gameEndReason</c> of the recorded JSON, which says why the match ended.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? GameEndReason { get; init; }

    /// <summary>Gets the map.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>gameMap</c> of the recorded JSON, which holds the map ID.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SnapshotMapJson? GameMap { get; init; }

    /// <summary>Gets the start month.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>startMonth</c> of the recorded JSON, which is 1 to 12 and sets the date of turn 1.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? StartMonth { get; init; }

    /// <summary>Gets the origin bonus flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>originBonusEnabled</c> of the recorded JSON, which says whether the origin bonus was on.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? OriginBonusEnabled { get; init; }

    /// <summary>Gets the origin bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>originBonusLevel</c> of the recorded JSON, which is low or high.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OriginBonusLevel { get; init; }

    /// <summary>Gets the terrain bonus flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>terrainBonusEnabled</c> of the recorded JSON, which says whether the terrain bonus was on.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? TerrainBonusEnabled { get; init; }

    /// <summary>Gets the terrain bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>terrainBonusLevel</c> of the recorded JSON, which is low or high.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TerrainBonusLevel { get; init; }

    /// <summary>Gets the weather bonus flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>weatherBonusEnabled</c> of the recorded JSON, which says whether the weather bonus was on.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? WeatherBonusEnabled { get; init; }

    /// <summary>Gets the weather bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>weatherBonusLevel</c> of the recorded JSON, which is low or high.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? WeatherBonusLevel { get; init; }

    /// <summary>Gets the tech bonus flag.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>techBonusEnabled</c> of the recorded JSON, which says whether the tech bonus was on.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? TechBonusEnabled { get; init; }

    /// <summary>Gets the tech bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>techBonusLevel</c> of the recorded JSON, which is low or high.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TechBonusLevel { get; init; }

    /// <summary>Gets the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>seats</c> of the recorded JSON, which lists every side.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<SnapshotSeatJson>? Seats { get; init; }

    /// <summary>Gets the units.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>units</c> of the recorded JSON, which lists every unit on the board.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<SnapshotUnitJson>? Units { get; init; }

    /// <summary>Gets the controllers.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>strategicControl</c> of the recorded JSON, which lists the controller of each controlled hex.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<SnapshotControlJson>? StrategicControl { get; init; }

    /// <summary>Gets the infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the member <c>strategicInfrastructure</c> of the recorded JSON, which lists the current counts of each hex.</para>
    /// <para>When to use: Read by the code that builds a view from the payload.</para>
    /// <para>Expected outcome: The value of the file, or null when the member is missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<SnapshotInfrastructureJson>? StrategicInfrastructure { get; init; }
}
