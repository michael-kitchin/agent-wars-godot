using System.Collections.Immutable;

namespace AgentWars.Core.Maps;

/// <summary>The road and railway side pack as it is stored.</summary>
/// <remarks>
/// <para>Purpose: Matches the JSON of <c>terrain_res4_road_rail_sides</c> and <c>terrain_res_t_road_rail_sides</c> for the serializer.</para>
/// <para>When to use: Only by <see cref="RoadRailSidesReader"/>.</para>
/// <para>Expected outcome: The envelope fields that the reference checks and the records. Other fields of the file are ignored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The pack's schema version, which must not be empty.</param>
/// <param name="Resolution">The H3 resolution of the cells, which must be the map's tactical one.</param>
/// <param name="Records">One record for each tactical cell that the pack covers.</param>
internal sealed record RoadRailSidesPackJson(string SchemaVersion, int Resolution, ImmutableArray<RoadRailSidesRecordJson> Records);

/// <summary>One cell of the road and railway side pack.</summary>
/// <remarks>
/// <para>Purpose: Holds the two side masks of one tactical cell as they are stored.</para>
/// <para>When to use: Only by <see cref="RoadRailSidesReader"/>.</para>
/// <para>Expected outcome: Two arrays of the same length, 5 or 6.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The cell's H3 index text.</param>
/// <param name="RoadSides">Which sides carry a road, clockwise from the north-most side.</param>
/// <param name="RailSides">Which sides carry a railway, in the same order.</param>
internal sealed record RoadRailSidesRecordJson(string H3Index, ImmutableArray<bool> RoadSides, ImmutableArray<bool> RailSides);
