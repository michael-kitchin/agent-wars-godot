using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Tables;
using AgentWars.Core.Units;
using Microsoft.Data.Sqlite;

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
        try
        {
            Check(file, map);
        }
        catch (SqliteException exception)
        {
            GameLog.Error(exception, "Could not check the match file {0}", path);
            throw new MatchStorageException($"Could not read the match file {path}: {exception.Message}", exception);
        }

        return MatchTables.ReadAll(file, map);
    }

    /// <summary>Checks the identifiers of a file.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a wrong file before any table is read.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: Returns when the file is a match file of this version and map.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The file is another kind, version or map, or holds no opening state.</exception>
    /// <exception cref="SqliteException">The file cannot be read.</exception>
    /// <param name="file">The open file.</param>
    /// <param name="map">The expected map.</param>
    private static void Check(MatchFile file, GameMap map)
    {
        long applicationId = Pragma(file, "application_id");
        if (applicationId != MatchFileSettings.ApplicationId)
        {
            throw new MatchStorageException($"{file.FilePath} is not an Agent Wars match file.");
        }

        long version = Pragma(file, "user_version");
        if (version != MatchFileSettings.FormatVersion)
        {
            throw new MatchStorageException(string.Create(CultureInfo.InvariantCulture, $"{file.FilePath} has format version {version}, and this program reads version {MatchFileSettings.FormatVersion}."));
        }

        using SqliteCommand command = file.Connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name = 'game_config'";
        if (command.ExecuteScalar() is null)
        {
            throw new MatchStorageException($"{file.FilePath} holds no opening state.");
        }

        command.CommandText = $"SELECT value FROM game_config WHERE key = '{MatchSettingsConfig.MapKey}'";
        string stored = command.ExecuteScalar() as string
            ?? throw new MatchStorageException($"{file.FilePath} holds no opening state.");
        if (!string.Equals(stored, map.Profile.Id, StringComparison.Ordinal))
        {
            throw new MatchStorageException($"{file.FilePath} was played on the map '{stored}', not '{map.Profile.Id}'.");
        }
    }

    /// <summary>Reads one number from a pragma.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the identifiers.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: The number.</para>
    /// </remarks>
    /// <exception cref="SqliteException">The pragma cannot be read.</exception>
    /// <param name="file">The open file.</param>
    /// <param name="name">The pragma name.</param>
    private static long Pragma(MatchFile file, string name)
    {
        using SqliteCommand command = file.Connection.CreateCommand();
        command.CommandText = "PRAGMA " + name;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
