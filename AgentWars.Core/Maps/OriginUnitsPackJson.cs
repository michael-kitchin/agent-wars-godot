using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AgentWars.Core.Maps;

/// <summary>The JSON shape of an origin units pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors <c>terrain_res_t_origin_units</c>, whose schema is <c>1.0.0</c>. Only regions have one.</para>
/// <para>When to use: Only by the loader.</para>
/// <para>Expected outcome: A header and the origin of each tactical cell that has one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, which must be <c>1.0.0</c>.</param>
/// <param name="Resolution">The tactical resolution.</param>
/// <param name="RecordCount">The number of records that the file says it holds.</param>
/// <param name="Records">The records.</param>
internal sealed record OriginUnitsPackJson(string SchemaVersion, int Resolution, int RecordCount, ImmutableArray<OriginUnitRecordJson> Records);

/// <summary>The origin of one tactical cell.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a record with the cell and the ID of its origin area.</para>
/// <para>When to use: Only by the loader.</para>
/// <para>Expected outcome: A cell and an area ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The tactical cell as text.</param>
/// <param name="OriginId">The ID of the origin area.</param>
internal sealed record OriginUnitRecordJson([property: JsonPropertyName("h3_index")] string H3Index, string OriginId);
