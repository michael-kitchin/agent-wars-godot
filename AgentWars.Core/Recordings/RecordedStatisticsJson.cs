using System.Text.Json;

namespace AgentWars.Core.Recordings;

/// <summary>The facts of one recorded side in a statistics event.</summary>
/// <remarks>
/// <para>Purpose: Declares only the fields that the charts read, so a field that holds text, such as a message, is never deserialized.</para>
/// <para>When to use: Unpacked from a recorded statistics row by <see cref="RecordingCharts"/>.</para>
/// <para>Expected outcome: Missing numbers read as null, and the row is skipped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record RecordedSideJson
{
    /// <summary>The Electron seat ID.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? SeatId { get; init; }

    /// <summary>Whether the side was out.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? Out { get; init; }

    /// <summary>The built units by type.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, int>? BuiltUnits { get; init; }

    /// <summary>The mercenary units by type.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, int>? MercenaryUnits { get; init; }

    /// <summary>The hexes held.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Hexes { get; init; }

    /// <summary>The production each turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? ProductionPerTurn { get; init; }

    /// <summary>The stored production points.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? StoredPoints { get; init; }

    /// <summary>The credits.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Treasury { get; init; }

    /// <summary>The upkeep each turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? UpkeepPerTurn { get; init; }

    /// <summary>The units lost, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? UnitsLost { get; init; }

    /// <summary>The model cost so far.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? CostUsd { get; init; }
}

/// <summary>One recorded stance of a commander toward a side.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts of a relationship report.</para>
/// <para>When to use: Unpacked from a recorded statistics row.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SeatId">The reporting seat.</param>
/// <param name="TowardSeatId">The seat reported on.</param>
/// <param name="Stance">The stance's name.</param>
/// <param name="Trust">The trust, or null.</param>
/// <param name="Threat">The threat, or null.</param>
/// <param name="ReportedTurn">The turn of the report.</param>
internal sealed record RecordedRelationshipJson(string? SeatId, string? TowardSeatId, string? Stance, int? Trust, int? Threat, int? ReportedTurn);

/// <summary>Hexes that one side took from another in a recorded turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts of a capture count.</para>
/// <para>When to use: Unpacked from a recorded statistics row.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="BySeatId">The side that took them.</param>
/// <param name="FromSeatId">The side they were taken from.</param>
/// <param name="Hexes">How many.</param>
internal sealed record RecordedTakenJson(string? BySeatId, string? FromSeatId, int? Hexes);

/// <summary>One recorded posture of an AI side.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts of a posture report.</para>
/// <para>When to use: Unpacked from a recorded statistics row.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SeatId">The seat.</param>
/// <param name="Posture">The posture's name.</param>
/// <param name="Declared">Whether it was declared.</param>
/// <param name="Acting">Whether its lead activity ran.</param>
internal sealed record RecordedPostureJson(string? SeatId, string? Posture, bool? Declared, bool? Acting);

/// <summary>A recorded statistics event.</summary>
/// <remarks>
/// <para>Purpose: The postures stay a raw element, so a bad list can make the turn "not recorded" instead of making the row unreadable.</para>
/// <para>When to use: Unpacked from a recorded statistics row.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The frame's turn.</param>
/// <param name="Sides">The sides.</param>
/// <param name="Relationships">The stances.</param>
/// <param name="HexesTaken">The captures, or null when unknown.</param>
/// <param name="Postures">The postures, as the file holds them.</param>
internal sealed record RecordedStatisticsJson(int? TurnNumber, List<RecordedSideJson>? Sides, List<RecordedRelationshipJson>? Relationships, List<RecordedTakenJson>? HexesTaken, JsonElement? Postures);

/// <summary>A recorded agreement.</summary>
/// <remarks>
/// <para>Purpose: Declares the facts only. The terms and the reason are not declared, so they are skipped when the row is read and are never kept.</para>
/// <para>When to use: Unpacked from a recorded agreement row by <see cref="RecordingCharts"/>.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record RecordedAgreementJson
{
    /// <summary>The agreement's number.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? AgreementId { get; init; }

    /// <summary>The keeper.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? SeatId { get; init; }

    /// <summary>The other side.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? CounterpartSeatId { get; init; }

    /// <summary>The kind's name.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Kind { get; init; }

    /// <summary>The status' name.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Status { get; init; }

    /// <summary>The intent's name.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Intent { get; init; }

    /// <summary>The first turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? StartTurn { get; init; }

    /// <summary>The last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? EndTurn { get; init; }

    /// <summary>The zone's hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string>? ZoneH3 { get; init; }

    /// <summary>The side a joint action is against, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Holds this fact as the recorded event names it, so the deserializer reads it and nothing else.</para>
    /// <para>When to use: Read by <see cref="RecordingCharts"/> when it unpacks the row.</para>
    /// <para>Expected outcome: Null when the event leaves the field out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AgainstSeatId { get; init; }
}

/// <summary>A recorded keep-or-break decision.</summary>
/// <remarks>
/// <para>Purpose: Declares the facts only. The reason is not declared, so it is skipped and never kept.</para>
/// <para>When to use: Unpacked from a recorded decision row.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AgreementId">The agreement's number.</param>
/// <param name="Decision">The decision's name.</param>
internal sealed record RecordedDecisionJson(int? AgreementId, string? Decision);

/// <summary>A recorded list of attributed losses.</summary>
/// <remarks>
/// <para>Purpose: Reads the loss units of each victim by cause, down to the owners that the loss is attributed to.</para>
/// <para>When to use: Unpacked from a recorded losses row.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Source">Where the losses came from.</param>
/// <param name="ByOwner">For each victim, its units by cause.</param>
internal sealed record RecordedLossesJson(string? Source, Dictionary<string, Dictionary<string, List<RecordedLossUnitJson>>>? ByOwner);

/// <summary>One lost unit.</summary>
/// <remarks>
/// <para>Purpose: Holds its attribution only.</para>
/// <para>When to use: In a <see cref="RecordedLossesJson"/>.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Attribution">Who is responsible.</param>
internal sealed record RecordedLossUnitJson(RecordedAttributionJson? Attribution);

/// <summary>Who is responsible for a lost unit.</summary>
/// <remarks>
/// <para>Purpose: Holds the owners' IDs.</para>
/// <para>When to use: In a <see cref="RecordedLossUnitJson"/>.</para>
/// <para>Expected outcome: No text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ResponsibleOwnerIds">The responsible owners.</param>
internal sealed record RecordedAttributionJson(List<string>? ResponsibleOwnerIds);
