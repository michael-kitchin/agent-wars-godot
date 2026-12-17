using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage;

/// <summary>Reads the state of a match from its file.</summary>
/// <remarks>
/// <para>Purpose: Opens a match file for reading and returns the state it holds, after checking that it is a match file of this format and of the given map.</para>
/// <para>When to use: To load a finished or saved match, and in tests.</para>
/// <para>Expected outcome: The state of the last turn written.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/>.</para>
/// </remarks>
public static class MatchStateReader
{
    /// <summary>Gets the empty state that the tables fill in.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the first table something to add to.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: A state with no seats and no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static MatchState Blank { get; } =
        new(string.Empty, 0, new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [], []);

    /// <summary>Reads the state from a file.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the application ID, the format version and the map before it reads any table.</para>
    /// <para>When to use: When the writer has closed the file or its program has ended, also in a crash, or on a copy of it.</para>
    /// <para>Expected outcome: The stored state.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The file is locked, is not a match file, has another version, names another map or has no opening state.</exception>
    /// <param name="path">The path of the match file.</param>
    /// <param name="map">The map the match was played on.</param>
    public static MatchState Read(string path, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Reading the match file {0}", path);
        using MatchFile file = MatchFile.OpenRead(path);
        MatchFileChecks.Check(file.Connection, map);
        return MatchTables.ReadAll(file, map);
    }
}
