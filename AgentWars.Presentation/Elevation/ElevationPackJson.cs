using System.Collections.Immutable;

namespace AgentWars.Presentation.Elevation;

/// <summary>The JSON shape of an elevation pack's manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors <c>elevation_pack.json</c>, so that the serializer checks which keys exist before <see cref="ElevationPack"/> checks their values.</para>
/// <para>When to use: Only by <see cref="ElevationPack"/> and its tests.</para>
/// <para>Expected outcome: The schema, the map, both zooms, two hashes, the partition digests and the tile lists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, which must be <c>1.0.0</c>.</param>
/// <param name="MapId">The map that the pack belongs to.</param>
/// <param name="StrategicZoom">The zoom of the strategic map's tiles.</param>
/// <param name="BattleZoom">The zoom of the battle tiles.</param>
/// <param name="SettingsHash">The hash of the recipe.</param>
/// <param name="SourcesHash">The hash of the source files.</param>
/// <param name="Partitions">The SHA-256 of each partition zip, by partition key.</param>
/// <param name="Tiles">The stored tiles, as <c>z/x/y</c>.</param>
/// <param name="OceanTiles">The covered tiles that are all sea and are not stored.</param>
public sealed record ElevationPackJson(
    string SchemaVersion,
    string MapId,
    int StrategicZoom,
    int BattleZoom,
    string SettingsHash,
    string SourcesHash,
    ImmutableDictionary<string, string> Partitions,
    ImmutableArray<string> Tiles,
    ImmutableArray<string> OceanTiles);
