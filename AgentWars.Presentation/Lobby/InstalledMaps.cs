using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lobby;

/// <summary>Finds the maps whose data is installed.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen lists only maps that the client can draw and play: a map is installed when its map data and its elevation pack are both in the pack folder. An exported client carries two maps by default.</para>
/// <para>When to use: On a worker, when the client opens, because reading the summaries of up to 24 maps opens that many zip files.</para>
/// <para>Expected outcome: The summaries of the installed maps in catalog order. A map whose summary cannot be read is left out and logged.</para>
/// <para>Exceptions: None for a missing map. A folder that does not exist gives an empty list.</para>
/// </remarks>
public static class InstalledMaps
{
    /// <summary>Reads the summaries of the installed maps.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the files of each catalog map before reading its summary.</para>
    /// <para>When to use: Once at start.</para>
    /// <para>Expected outcome: Zero or more summaries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The folder that holds the packs.</param>
    public static ImmutableArray<MapSummary> Read(string packFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(packFolder);
        ImmutableArray<MapSummary>.Builder maps = ImmutableArray.CreateBuilder<MapSummary>();
        foreach (string id in MapCatalog.Ids)
        {
            if (!HasFiles(packFolder, id))
            {
                continue;
            }

            try
            {
                maps.Add(GameMapLoader.ReadSummary(packFolder, id));
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or System.Text.Json.JsonException or ArgumentException)
            {
                GameLog.Error(exception, "The map {0} is installed but its summary could not be read", id);
            }
        }

        return maps.ToImmutable();
    }

    /// <summary>Tells whether the files that decide a map's presence exist.</summary>
    /// <remarks>
    /// <para>Purpose: A cheap check before the zips are opened.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: True when the map data and the elevation pack are there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The folder that holds the packs.</param>
    /// <param name="mapId">The map ID.</param>
    private static bool HasFiles(string packFolder, string mapId)
    {
        string data = string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal)
            ? Path.Combine(packFolder, "terrain_res1_naming.json.zip")
            : Path.Combine(packFolder, "regions", mapId, "region_manifest.json.zip");
        return File.Exists(data) && File.Exists(Path.Combine(packFolder, "elevation", mapId, "elevation_pack.json.zip"));
    }
}
