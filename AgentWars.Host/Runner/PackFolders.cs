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
    /// <para>Purpose: Uses the <c>--data</c> folder when one is given, and otherwise takes the nearest <c>data/generated</c> folder that holds a <c>SHA256SUMS</c> file above the program's folder, which is the client's rule. In a download that is the packs beside the program, and in the repository it is the committed packs.</para>
    /// <para>When to use: Before a map is loaded.</para>
    /// <para>Expected outcome: The folder path. It may not exist when <c>--data</c> names a missing folder, which loading reports.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <exception cref="DirectoryNotFoundException">No folder was given and none of the program's parent folders holds the packs. The message names no folder.</exception>
    public static string Find(RunnerOptions options) => Find(options, AppContext.BaseDirectory);

    /// <summary>Finds the folder of the map packs for a command line and a program folder.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test place the program in a made-up download instead of the build folder.</para>
    /// <para>When to use: By <see cref="Find(RunnerOptions)"/> and by tests.</para>
    /// <para>Expected outcome: The <c>--data</c> folder when given, otherwise the nearest <c>data/generated</c> with a <c>SHA256SUMS</c> file above the program's folder.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <param name="programFolder">The folder to walk up from.</param>
    /// <exception cref="DirectoryNotFoundException">No folder was given and none above the program holds the packs. The message names no folder, because the locator's own message lists them and a folder can show a home folder.</exception>
    internal static string Find(RunnerOptions options, string programFolder)
    {
        GameLog.Debug("Looking for the map packs");
        if (options.DataFolder is { } given)
        {
            return given;
        }

        try
        {
            return PackFolderLocator.Find([programFolder]);
        }
        catch (DirectoryNotFoundException)
        {
            throw new DirectoryNotFoundException("The map packs were not found. Give the folder with --data.");
        }
    }

    /// <summary>Checks the map and the seat count against the pack folder, before any large pack is read.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a missing pack folder, a missing manifest or a seat list that is longer than the map takes into a usage error, so the program ends with the usage line and not with a failure in the middle of a match.</para>
    /// <para>When to use: At startup, right after the command line is parsed.</para>
    /// <para>Expected outcome: Returns when the command line can be played. A joiner is only checked for its pack folder, because it learns the map from the host.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <exception cref="FormatException">The pack folder does not exist, the manifest of the map cannot be read, or the seats do not fit the map.</exception>
    public static void Check(RunnerOptions options)
    {
        GameLog.Debug("Checking the map and the seats");
        string folder;
        try
        {
            folder = Find(options);
        }
        catch (DirectoryNotFoundException exception)
        {
            throw new FormatException(exception.Message, exception);
        }

        if (!Directory.Exists(folder))
        {
            throw new FormatException($"The map pack folder {folder} does not exist.");
        }

        if (options.Mode == RunnerMode.Join || options.Load is not null)
        {
            return;
        }

        int sides;
        try
        {
            sides = GameMapLoader.ReadMaxSides(folder, options.MapId);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            // Only the type is named, because the message of a file exception can hold a path.
            throw new FormatException($"The packs of {options.MapId} cannot be read ({exception.GetType().Name}).", exception);
        }

        if (options.Seats.Length > sides)
        {
            throw new FormatException($"{options.MapId} takes at most {sides} seats, not {options.Seats.Length}.");
        }

        if (options.Dedicated is { } dedicated)
        {
            // The homes that the file fixes must exist on the map, which only its summary can say.
            dedicated.Settings.CheckAgainst(ReadSummary(folder, options.MapId));
        }
    }

    /// <summary>Reads the summary of a map and turns a failure into a bad start.</summary>
    /// <param name="folder">The pack folder.</param>
    /// <param name="mapId">The map.</param>
    /// <exception cref="FormatException">The summary cannot be read. The message names the type of the failure and no path.</exception>
    private static MapSummary ReadSummary(string folder, string mapId)
    {
        try
        {
            return GameMapLoader.ReadSummary(folder, mapId);
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            throw new FormatException($"The packs of {mapId} cannot be read ({exception.GetType().Name}).", exception);
        }
    }

    /// <summary>Loads one map from the pack folder of a command line.</summary>
    /// <remarks>
    /// <para>Purpose: Reads and checks the packs.</para>
    /// <para>When to use: Once for each match this process plays or joins.</para>
    /// <para>Expected outcome: The map.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <param name="mapId">The ID of the map to load.</param>
    /// <exception cref="DirectoryNotFoundException">The pack folder was not found.</exception>
    /// <exception cref="InvalidDataException">A pack is missing or fails its checks.</exception>
    public static GameMap Load(RunnerOptions options, string mapId)
    {
        string folder = Find(options);
        GameLog.Debug("Loading the map {0}", mapId);
        return GameMapLoader.Load(folder, mapId);
    }

    /// <summary>Loads one map off the caller's thread.</summary>
    /// <remarks>
    /// <para>Purpose: A global map takes seconds to read, so the host loads it without blocking its caller.</para>
    /// <para>When to use: Once for each match this process plays.</para>
    /// <para>Expected outcome: The map.</para>
    /// </remarks>
    /// <param name="options">The command line.</param>
    /// <param name="mapId">The ID of the map to load.</param>
    /// <exception cref="DirectoryNotFoundException">The pack folder was not found.</exception>
    /// <exception cref="InvalidDataException">A pack is missing or fails its checks.</exception>
    public static Task<GameMap> LoadAsync(RunnerOptions options, string mapId) => Task.Run(() => Load(options, mapId));

    /// <summary>Lists the maps whose packs are in the folder.</summary>
    /// <remarks>
    /// <para>Purpose: A joiner tells the host which maps it has, so a host can refuse a player who lacks its map in one sentence.</para>
    /// <para>When to use: By the join mode, before it signs in.</para>
    /// <para>Expected outcome: The IDs of the catalog whose main pack is there. An unreadable folder gives an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    public static IReadOnlyList<string> InstalledMapIds(RunnerOptions options)
    {
        try
        {
            string folder = Find(options);
            return [.. MapCatalog.Ids.Where(id => File.Exists(string.Equals(id, MapCatalog.GlobalId, StringComparison.Ordinal)
                ? Path.Combine(folder, "terrain_res1_naming.json.zip")
                : Path.Combine(folder, "regions", id, "region_manifest.json.zip")))];
        }
        catch (Exception exception) when (exception is DirectoryNotFoundException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
