using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Host.Runner;

/// <summary>Finds the map packs and loads maps from them.</summary>
/// <remarks>
/// <para>Purpose: Gives every mode of the console program one way to find the pack folder and to load a map, so the host, the local player and a joiner agree.</para>
/// <para>When to use: At the start of each mode, before the session is made.</para>
/// <para>Expected outcome: A loaded map, which the caller passes on and never stores in a static field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PackFolders
{
    /// <summary>Finds the folder of the map packs for a command line.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the <c>--data</c> folder when one is given, and otherwise walks up from the program's folder to the one that holds <c>AgentWars.slnx</c> and takes its <c>data/generated</c> folder.</para>
    /// <para>When to use: Before a map is loaded.</para>
    /// <para>Expected outcome: The folder path. It may not exist, which loading reports.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <exception cref="DirectoryNotFoundException">No folder was given and none of the program's parent folders holds the solution file.</exception>
    public static string Find(RunnerOptions options)
    {
        GameLog.Debug("Looking for the map packs");
        if (options.DataFolder is { } given)
        {
            return given;
        }

        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "AgentWars.slnx")))
            {
                return Path.Combine(folder.FullName, "data", "generated");
            }
        }

        throw new DirectoryNotFoundException("The map packs were not found. Give the folder with --data.");
    }

    /// <summary>Loads one map from the pack folder of a command line.</summary>
    /// <remarks>
    /// <para>Purpose: Reads and checks the packs off the caller's thread, because a global map takes seconds.</para>
    /// <para>When to use: Once for each match this process plays or joins.</para>
    /// <para>Expected outcome: The map.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <param name="mapId">The ID of the map to load.</param>
    /// <exception cref="DirectoryNotFoundException">The pack folder was not found.</exception>
    /// <exception cref="InvalidDataException">A pack is missing or fails its checks.</exception>
    public static Task<GameMap> LoadAsync(RunnerOptions options, string mapId)
    {
        string folder = Find(options);
        GameLog.Debug("Loading the map {0}", mapId);
        return Task.Run(() => GameMapLoader.Load(folder, mapId));
    }
}
