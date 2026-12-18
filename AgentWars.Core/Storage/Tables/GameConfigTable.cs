using System.Reflection;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The <c>game_config</c> table, written by every config group.</summary>
/// <remarks>
/// <para>Purpose: Holds the keys of <see cref="ConfigGroups.All"/>, and the fixed keys <c>match_id</c>, <c>scenario_id</c> and <c>save_app_version</c>, which are written once at creation.</para>
/// <para>When to use: In <see cref="MatchTables.All"/>, after the seats and the turn state.</para>
/// <para>Expected outcome: A replace deletes every key except the fixed ones, and then writes the groups' keys.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a missing required key.</para>
/// </remarks>
internal sealed class GameConfigTable : IMatchTable
{
    /// <summary>The keys that are written once, when the file is created.</summary>
    /// <remarks>
    /// <para>Purpose: They describe the file and not the turn, so a replace must keep them.</para>
    /// <para>When to use: By <see cref="WriteFixed"/>. <see cref="DeleteSql"/> names the same keys.</para>
    /// <para>Expected outcome: The match ID, the scenario and the version of the program.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] FixedKeys = ["match_id", "scenario_id", "save_app_version"];

    /// <summary>Gets the name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the table.</para>
    /// <para>When to use: By <see cref="MatchTables"/>.</para>
    /// <para>Expected outcome: <c>game_config</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => "game_config";

    /// <summary>Gets the statement that creates the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns.</para>
    /// <para>When to use: When the file is created.</para>
    /// <para>Expected outcome: A <c>CREATE TABLE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CreateSql => "CREATE TABLE IF NOT EXISTS game_config (key TEXT PRIMARY KEY, value TEXT NOT NULL)";

    /// <summary>Gets the statement that deletes every key but the fixed ones.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the keys that are written once.</para>
    /// <para>When to use: Before each replace.</para>
    /// <para>Expected outcome: A <c>DELETE</c> statement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string DeleteSql => "DELETE FROM game_config WHERE key NOT IN ('match_id', 'scenario_id', 'save_app_version')";

    /// <summary>Writes the fixed keys.</summary>
    /// <remarks>
    /// <para>Purpose: Records the match ID, the scenario and the version of the core that wrote the file.</para>
    /// <para>When to use: Once, when the file is created.</para>
    /// <para>Expected outcome: Three rows.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="matchId">The match ID.</param>
    public static void WriteFixed(RowWriter writer, Guid matchId)
    {
        ArgumentNullException.ThrowIfNull(writer);
        string version = typeof(MatchState).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(MatchState).Assembly.GetName().Version?.ToString() ?? "unknown";
        using RowInsert insert = writer.Insert("INSERT INTO game_config (key, value) VALUES ($1, $2)", 2);
        insert.Run(FixedKeys[0], matchId.ToString("N"));
        insert.Run(FixedKeys[1], MatchFileSettings.ScenarioId);
        insert.Run(FixedKeys[2], version);
    }

    /// <summary>Gives a file a new match ID.</summary>
    /// <remarks>
    /// <para>Purpose: A copy of a match file that a load made is a new match from now on, and its ID must not be the original's.</para>
    /// <para>When to use: Once, on the copy that a load made, before it gets its file name.</para>
    /// <para>Expected outcome: The fixed key <c>match_id</c> holds the new ID.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused the row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="matchId">The new match ID.</param>
    public static void SetMatchId(RowWriter writer, Guid matchId)
    {
        ArgumentNullException.ThrowIfNull(writer);
        using RowInsert update = writer.Insert("UPDATE game_config SET value = $1 WHERE key = 'match_id'", 1);
        update.Run(matchId.ToString("N"));
    }

    /// <summary>Writes the keys of every group.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the settings, result and other keyed parts.</para>
    /// <para>When to use: By <see cref="MatchTables.Replace"/>.</para>
    /// <para>Expected outcome: One row for each key.</para>
    /// </remarks>
    /// <exception cref="Microsoft.Data.Sqlite.SqliteException">The database refused a row.</exception>
    /// <param name="writer">The writer on the transaction.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public void Write(RowWriter writer, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(writer);
        using RowInsert insert = writer.Insert("INSERT INTO game_config (key, value) VALUES ($1, $2)", 2);
        foreach (KeyValuePair<string, string> pair in ConfigGroups.All.SelectMany(group => group.Write(map, state)))
        {
            insert.Run(pair.Key, pair.Value);
        }
    }

    /// <summary>Reads every key and gives it to each group.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the settings, result and other keyed parts.</para>
    /// <para>When to use: By <see cref="MatchTables.ReadAll"/>.</para>
    /// <para>Expected outcome: The state with the groups' parts.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(RowReader reader, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(reader);
        Dictionary<string, string> values = reader.Query("SELECT key, value FROM game_config", row => KeyValuePair.Create(RowReader.Text(row, 0), RowReader.Text(row, 1)))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        return ConfigGroups.All.Aggregate(state, (current, group) => group.Read(values, map, current));
    }
}
