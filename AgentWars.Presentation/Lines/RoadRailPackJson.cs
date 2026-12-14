

namespace AgentWars.Presentation.Lines;

/// <summary>The JSON of a road and railway pack, as the zip stores it.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the envelope of <c>terrain_res4_road_rail_vectors.json</c>. The rows stay as elements, because the reader drops a bad row instead of failing the pack.</para>
/// <para>When to use: Only through <see cref="RoadRailReader"/>.</para>
/// <para>Expected outcome: The fields as stored, with no checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, or null when the document has none.</param>
/// <param name="Rows">The rows, or null when the document has none.</param>
public sealed record RoadRailPackJson(string? SchemaVersion = null, List<System.Text.Json.JsonElement>? Rows = null);
