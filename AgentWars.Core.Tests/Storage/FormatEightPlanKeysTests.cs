using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that a match file of format version 8 with the stored turn plans and consultation basis keeps both through the upgrade.</summary>
/// <remarks>
/// <para>Purpose: The base branch writes version 8 files with the optional <c>turn_plans</c> and <c>consult_basis</c> keys. A missing key means something else than an empty one, so the upgrade to version 9 must neither add nor remove them, also while a battle is open.</para>
/// <para>When to use: Run it after a change to the upgrade or to either key.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FormatEightPlanKeysTests : IDisposable
{
    /// <summary>The columns that version 9 added, which a version 8 file lacks.</summary>
    private static readonly string[] NewColumns = ["seats.stand_in", "side_messages.from_stand_in", "side_messages.to_stand_in", "units.steps_lost"];

    /// <summary>The folder of one test.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of the battle.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Deletes the folder.</summary>
    public void Dispose() => _folder.Dispose();

    /// <summary>The two keys of a version 8 file are read back unchanged after the upgrade, with the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a load of the base branch's file keeps the plans and the basis of its open turn and beat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Version 9, the same two texts in the file, and both values and the battle in the loaded state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task BothKeysOfAnOpenBattleSurviveTheUpgrade()
    {
        MatchState written = WithBothKeys(StoredBattleStates.TwoPartyBattle());
        string path = WriteVersionEight(written);
        string?[] before = [ConfigValue(path, "turn_plans"), ConfigValue(path, "consult_basis")];

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal(12L, Scalar(path, "PRAGMA user_version"));
        Assert.Equal((before[0], before[1]), (ConfigValue(path, "turn_plans"), ConfigValue(path, "consult_basis")));
        Assert.All(before, Assert.NotNull);
        Assert.NotNull(state.Battle);
        SeatTurnPlan plan = Assert.Single(state.TurnPlans!.Seats);
        Assert.Equal((new SeatId(2), true, false), (plan.Seat, plan.Model, plan.Standing));
        Assert.Equal((state.Battle.Id.Value, 1, new SeatId(2)), (state.ConsultBasis!.Battle!.Battle, state.ConsultBasis.Battle.Beat, Assert.Single(state.ConsultBasis.Battle.Skipped)));
    }

    /// <summary>A version 8 file without either key gains neither through the upgrade.</summary>
    /// <remarks>
    /// <para>Purpose: A missing key means that a load asks every led side, so the upgrade must not write an empty one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No key in the file and null for both in the loaded state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFileWithoutTheKeysGainsNone()
    {
        string path = WriteVersionEight(StoredBattleStates.TwoPartyBattle());

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal((null, null), (ConfigValue(path, "turn_plans"), ConfigValue(path, "consult_basis")));
        Assert.Equal((null, null), (state.TurnPlans, state.ConsultBasis));
    }

    /// <summary>Gives a state a plan for its AI seat and a basis that skipped that seat at the battle's first beat.</summary>
    private static MatchState WithBothKeys(MatchState state) => state with
    {
        TurnPlans = new TurnPlans(state.TurnNumber, [new SeatTurnPlan(new SeatId(2), true, false, null)]),
        ConsultBasis = ConsultBasis.Of(state.TurnNumber, null, new BattleSkips(state.Battle!.Id.Value, 1, [new SeatId(2)])),
    };

    /// <summary>Writes a state as today's program does and takes the file back to version 8, as the base branch writes it.</summary>
    private string WriteVersionEight(MatchState state)
    {
        string path;
        using (MatchFile file = MatchFile.Create(_folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, _map);
            MatchTables.Replace(file, _map, state);
        }

        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite));
        connection.Open();
        foreach (string column in NewColumns)
        {
            string[] parts = column.Split('.');
            Execute(connection, $"ALTER TABLE {parts[0]} DROP COLUMN {parts[1]}");
        }

        Execute(connection, "PRAGMA user_version=8");
        SqliteConnection.ClearPool(connection);
        return path;
    }

    /// <summary>Runs one statement.</summary>
    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Reads one value from a closed file.</summary>
    private static object? Scalar(string path, string sql)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        object? value = command.ExecuteScalar();
        SqliteConnection.ClearPool(connection);
        return value;
    }

    /// <summary>Reads one key of the game configuration, or null when the file has none.</summary>
    private static string? ConfigValue(string path, string key) => Scalar(path, $"SELECT value FROM game_config WHERE key = '{key}'") as string;
}
