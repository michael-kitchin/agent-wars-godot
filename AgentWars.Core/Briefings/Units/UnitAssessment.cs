using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentWars.Core.Briefings.Units;

/// <summary>One unit's assessment as the briefing reads it.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>UnitAssessmentResult</c> of <c>precomputation.ts</c>: the answer of assess_unit for one unit, with readers for the fields that the briefing rules use.</para>
/// <para>When to use: Built by <see cref="UnitAssessments"/> and read by the unit rules, the status table and the attention flags.</para>
/// <para>Expected outcome: An immutable pair of the unit ID and the answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The unit's ID.</param>
/// <param name="Result">The assess_unit answer.</param>
/// <param name="Codes">The hex codes of the map, to turn the answer's codes back into hexes.</param>
public sealed record UnitAssessment(string UnitId, JsonObject Result, MapCodes Codes)
{
    /// <summary>The <c>unit</c> object of the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Most rules read the unit's own fields.</para>
    /// <para>When to use: By the readers below.</para>
    /// <para>Expected outcome: The object, or null when the answer has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonObject? Unit => Result["unit"] as JsonObject;

    /// <summary>The unit's type name.</summary>
    /// <remarks>
    /// <para>Purpose: The rules treat air, missile and naval units apart.</para>
    /// <para>When to use: By the rules.</para>
    /// <para>Expected outcome: The type text, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Type => Text(Unit, "type") ?? string.Empty;

    /// <summary>The unit's current standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Rules ask whether the unit has an order and what state it is in.</para>
    /// <para>When to use: By the rules.</para>
    /// <para>Expected outcome: The order object, or null when the unit has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonObject? Order => Unit?["currentStandingOrder"] as JsonObject;

    /// <summary>The nearest enemy row.</summary>
    /// <remarks>
    /// <para>Purpose: The table and the flags name the nearest enemy.</para>
    /// <para>When to use: By the table and the rules.</para>
    /// <para>Expected outcome: The first row of nearbyEnemies, or null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonObject? NearestEnemy => Result["nearbyEnemies"] is JsonArray { Count: > 0 } rows ? rows[0] as JsonObject : null;

    /// <summary>The severities of the threats, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The rules ask for the worst severity.</para>
    /// <para>When to use: By the rules.</para>
    /// <para>Expected outcome: One text for each threat, an empty text for a threat with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> Severities => Result["threats"] is JsonArray rows ? [.. rows.Select(row => Text(row as JsonObject, "severity") ?? string.Empty)] : [];

    /// <summary>The attack types of the unit's legal attacks this turn.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with a legal attack needs action.</para>
    /// <para>When to use: By the rules.</para>
    /// <para>Expected outcome: The attack types other than none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> AttackTypes => Result["canAttackThisTurn"] is JsonArray rows
        ? [.. rows.Select(row => Text(row as JsonObject, "attackType")).OfType<string>().Where(type => type != "none")]
        : [];

    /// <summary>Reads a text field of an object.</summary>
    /// <remarks>
    /// <para>Purpose: The answer's fields are loosely typed, so a reader checks the kind.</para>
    /// <para>When to use: By the readers of this record and its rules.</para>
    /// <para>Expected outcome: The text, or null when the field is missing or not a text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The object, or null.</param>
    /// <param name="name">The field name.</param>
    public static string? Text(JsonObject? node, string name) =>
        node?[name] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    /// <summary>Reads a number field of an object.</summary>
    /// <remarks>
    /// <para>Purpose: The same loose reading for numbers.</para>
    /// <para>When to use: By the readers of this record and its rules.</para>
    /// <para>Expected outcome: The number, or null when the field is missing or not a number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The object, or null.</param>
    /// <param name="name">The field name.</param>
    public static double? Number(JsonObject? node, string name) =>
        node?[name] is JsonValue value && value.GetValueKind() == JsonValueKind.Number ? double.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture) : null;
}
