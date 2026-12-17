namespace AgentWars.Core.Maps;

/// <summary>Finds the pack files of a map.</summary>
/// <remarks>
/// <para>Purpose: Builds the paths of the zips in one place, so that no loader makes a path by hand. The global map's files start with <c>terrain_res1_</c> and <c>terrain_res4_</c> and a region's with <c>terrain_res_s_</c> and <c>terrain_res_t_</c>.</para>
/// <para>When to use: By the loader after the map ID has been checked against the catalog.</para>
/// <para>Expected outcome: Absolute or relative paths under the pack folder.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PackPaths
{
    /// <summary>Gives the short name of a pack file for messages.</summary>
    /// <remarks>
    /// <para>Purpose: Every region uses the same file names, so a message needs the folder too. The full path stays out, because it can name a user's home folder.</para>
    /// <para>When to use: In log lines and errors about a pack file.</para>
    /// <para>Expected outcome: The folder and file name, such as <c>maghreb/region_manifest.json.zip</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zipPath">The path of the zip.</param>
    public static string Label(string zipPath) => $"{Path.GetFileName(Path.GetDirectoryName(zipPath))}/{Path.GetFileName(zipPath)}";

    /// <summary>Gives the folder that holds a map's files.</summary>
    /// <remarks>
    /// <para>Purpose: The global map's files sit in the pack folder, and a region's in <c>regions/&lt;id&gt;</c>.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: The folder path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The folder that holds <c>terrain_res1_metadata.json.zip</c>.</param>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    private static string Folder(string packFolder, string mapId) =>
        string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal) ? packFolder : Path.Combine(packFolder, "regions", mapId);

    /// <summary>Gives the file name prefix of the strategic grid.</summary>
    /// <remarks>
    /// <para>Purpose: <c>terrain_res1_</c> for the global map, <c>terrain_res_s_</c> for a region.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: The prefix.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    private static string StrategicPrefix(string mapId) => string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal) ? "terrain_res1_" : "terrain_res_s_";

    /// <summary>Gives the file name prefix of the tactical grid.</summary>
    /// <remarks>
    /// <para>Purpose: <c>terrain_res4_</c> for the global map, <c>terrain_res_t_</c> for a region.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: The prefix.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    private static string TacticalPrefix(string mapId) => string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal) ? "terrain_res4_" : "terrain_res_t_";

    /// <summary>Gives the path of a regional manifest.</summary>
    /// <remarks>
    /// <para>Purpose: Names <c>region_manifest.json.zip</c>.</para>
    /// <para>When to use: When loading a region.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A regional map ID that the catalog knows.</param>
    public static string Manifest(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), "region_manifest.json.zip");

    /// <summary>Gives the path of the strategic metadata pack.</summary>
    /// <remarks>
    /// <para>Purpose: Names the strategic terrain metadata.</para>
    /// <para>When to use: When loading a map.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    public static string StrategicMetadata(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), StrategicPrefix(mapId) + "metadata.json.zip");

    /// <summary>Gives the path of the tactical metadata pack.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tactical terrain metadata.</para>
    /// <para>When to use: When loading a map.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    public static string TacticalMetadata(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), TacticalPrefix(mapId) + "metadata.json.zip");

    /// <summary>Gives the path of the strategic land mass pack.</summary>
    /// <remarks>
    /// <para>Purpose: Names the land mass data.</para>
    /// <para>When to use: When loading a map.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    public static string StrategicLandMass(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), StrategicPrefix(mapId) + "landmass.json.zip");

    /// <summary>Gives the path of the strategic naming pack.</summary>
    /// <remarks>
    /// <para>Purpose: Names the place names of the strategic grid.</para>
    /// <para>When to use: When building home regions and birth countries.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    public static string StrategicNaming(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), StrategicPrefix(mapId) + "naming.json.zip");

    /// <summary>Gives the path of the tactical naming pack.</summary>
    /// <remarks>
    /// <para>Purpose: Names the place names of the tactical grid.</para>
    /// <para>When to use: When building birth countries.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A map ID that the catalog knows.</param>
    public static string TacticalNaming(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), TacticalPrefix(mapId) + "naming.json.zip");

    /// <summary>The path of the strategic weather pack.</summary>
    /// <remarks>
    /// <para>Purpose: Names the pack file, <c>terrain_res1_weather.json.zip</c> for the global map and <c>terrain_res_s_weather.json.zip</c> for a region.</para>
    /// <para>When to use: By the map loader.</para>
    /// <para>Expected outcome: A path that may not exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The folder of the packs.</param>
    /// <param name="mapId">The map's ID.</param>
    public static string StrategicWeather(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), StrategicPrefix(mapId) + "weather.json.zip");

    /// <summary>Gives the path of the origin unit pack of a region.</summary>
    /// <remarks>
    /// <para>Purpose: Names <c>terrain_res_t_origin_units.json.zip</c>.</para>
    /// <para>When to use: When building origin areas.</para>
    /// <para>Expected outcome: The path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The pack folder.</param>
    /// <param name="mapId">A regional map ID that the catalog knows.</param>
    public static string OriginUnits(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), TacticalPrefix(mapId) + "origin_units.json.zip");

    /// <summary>Gives the path of the pack that lists the road and railway sides of each tactical cell.</summary>
    /// <remarks>
    /// <para>Purpose: Names the optional pack that battle marches read for roads and railways.</para>
    /// <para>When to use: By <see cref="RoadRailSidesReader"/>.</para>
    /// <para>Expected outcome: <c>terrain_res4_road_rail_sides.json.zip</c> on the global map and <c>terrain_res_t_road_rail_sides.json.zip</c> in a region's folder. The file need not exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The folder of the map packs.</param>
    /// <param name="mapId">The map's catalog ID.</param>
    public static string TacticalRoadRailSides(string packFolder, string mapId) => Path.Combine(Folder(packFolder, mapId), TacticalPrefix(mapId) + "road_rail_sides.json.zip");
}
