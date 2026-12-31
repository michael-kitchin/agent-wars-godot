using System.Security.Cryptography;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that a match file of format version 8 or 9 is upgraded once, in place, and only through the paths that may write.</summary>
/// <remarks>
/// <para>Purpose: Proves that the upgrade adds the missing columns and the version in one transaction, changes no row, leaves originals outside the matches folder alone, and that every older or newer version stays refused.</para>
/// <para>When to use: Run it after a change to the match file's version, its checks, its tables or the upgrade.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchFileUpgradeTests : IDisposable
{
    /// <summary>The folder of one test.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of the sample.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Deletes the folder.</summary>
    public void Dispose() => _folder.Dispose();

    /// <summary>Reads one value from a closed file.</summary>
    private static object? Scalar(string path, string sql)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    /// <summary>Runs one statement on a closed file.</summary>
    private static void Run(string path, string sql)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Lists the columns of every table of a closed file, with their types, flags and defaults.</summary>
    private static string[] Columns(string path)
    {
        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();
        List<string> tables = [];
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }
        }

        List<string> columns = [];
        foreach (string table in tables)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = $"SELECT cid, name, type, \"notnull\", dflt_value, pk FROM pragma_table_info('{table}')";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                columns.Add($"{table}|{reader.GetInt32(0)}|{reader.GetString(1)}|{reader.GetString(2)}|{reader.GetInt32(3)}|{(reader.IsDBNull(4) ? "-" : reader.GetString(4))}|{reader.GetInt32(5)}");
            }
        }

        return [.. columns];
    }

    /// <summary>Hashes a file.</summary>
    private static string HashOf(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>The committed sample is a file of format version 8 that has none of the new columns.</summary>
    [Fact]
    public void TheSampleIsFormatEightAndHasNoStandInColumn()
    {
        string path = FormatEightSample.Create(_folder.Path);

        Assert.Equal((8L, 0L), ((long)Scalar(path, "PRAGMA user_version")!, (long)Scalar(path, "SELECT COUNT(*) FROM pragma_table_info('seats') WHERE name = 'stand_in'")!));
    }

    /// <summary>Opening a version 8 file for writing makes it the current version.</summary>
    [Fact]
    public void OpeningForWritingMakesTheFileTheCurrentVersion()
    {
        string path = FormatEightSample.Create(_folder.Path);

        MatchFile.OpenWrite(path).Dispose();

        Assert.Equal(12L, Scalar(path, "PRAGMA user_version"));
    }

    /// <summary>An upgraded file has the columns of a new file, in the same order.</summary>
    [Fact]
    public async Task AnUpgradedFileAndANewFileHaveTheSameColumns()
    {
        string path = FormatEightSample.Create(_folder.Path);
        MatchFile.OpenWrite(path).Dispose();
        MatchDatabase fresh = await MatchDatabase.CreateAsync(Path.Combine(_folder.Path, "fresh"), _map, TestContext.Current.CancellationToken);
        await fresh.DisposeAsync();

        Assert.Equal(Columns(fresh.FilePath), Columns(path));
    }

    /// <summary>The upgrade changes no row: the seats and the messages hold only zeros in the new columns.</summary>
    [Fact]
    public void TheNewColumnsHoldTheDefaultInEveryRow()
    {
        string path = FormatEightSample.Create(_folder.Path);
        MatchFile.OpenWrite(path).Dispose();

        Assert.Equal(
            0L,
            Scalar(path, "SELECT (SELECT COUNT(*) FROM seats WHERE stand_in <> 0) + (SELECT COUNT(*) FROM side_messages WHERE from_stand_in <> 0 OR to_stand_in <> 0)"));
    }

    /// <summary>The upgrade leaves the number of rows of the messages as it was.</summary>
    [Fact]
    public void TheUpgradeKeepsEveryMessageRow()
    {
        string path = FormatEightSample.Create(_folder.Path);
        long before = (long)Scalar(path, "SELECT COUNT(*) FROM side_messages")!;

        MatchFile.OpenWrite(path).Dispose();

        Assert.Equal(before, (long)Scalar(path, "SELECT COUNT(*) FROM side_messages")!);
    }

    /// <summary>A load of the sample gives the options their defaults.</summary>
    [Fact]
    public async Task ALoadOfTheSampleReadsTheOptionsOfSeveralHumansAsTheirDefaults()
    {
        string path = FormatEightSample.Create(_folder.Path);

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal((HumanSettings.Default, 50), (state.Settings.Humans, state.Settings.Battles.HumanBeatLimit));
    }

    /// <summary>A load of the sample marks no seat as the stand-in's.</summary>
    [Fact]
    public async Task ALoadOfTheSampleHasNoStandInSeat()
    {
        string path = FormatEightSample.Create(_folder.Path);

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.DoesNotContain(state.Seats, seat => seat.IsStandIn);
    }

    /// <summary>A match loaded from the sample can store a turn, which a later read finds.</summary>
    [Fact]
    public async Task AMatchLoadedFromTheSampleStoresAFurtherTurn()
    {
        string path = FormatEightSample.Create(_folder.Path);
        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);

        database.Store(state with { TurnNumber = 2 });
        await database.DisposeAsync();

        Assert.Equal(2, MatchStateReader.Read(path, _map).TurnNumber);
    }

    /// <summary>A second load of an upgraded file succeeds, which a second upgrade would not, because its columns exist.</summary>
    [Fact]
    public async Task AnUpgradedFileLoadsASecondTime()
    {
        string path = FormatEightSample.Create(_folder.Path);
        (MatchDatabase first, _) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await first.DisposeAsync();

        (MatchDatabase second, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await second.DisposeAsync();

        Assert.Equal(1, state.TurnNumber);
    }

    /// <summary>A failure in the upgrade leaves the file at version 8.</summary>
    [Fact]
    public void AFailureInTheUpgradeLeavesVersionEight()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "DROP TABLE side_messages");

        Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(8L, Scalar(path, "PRAGMA user_version"));
    }

    /// <summary>A failure in the upgrade also undoes the column that was added before it.</summary>
    [Fact]
    public void AFailureInTheUpgradeLeavesNoStandInColumn()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "DROP TABLE side_messages");
        Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(0L, Scalar(path, "SELECT COUNT(*) FROM pragma_table_info('seats') WHERE name = 'stand_in'"));
    }

    /// <summary>A failure on the last statement of the upgrade undoes the columns that the earlier statements added.</summary>
    [Fact]
    public void AFailureOnTheLastStatementUndoesTheEarlierColumns()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "ALTER TABLE side_messages ADD COLUMN to_stand_in INTEGER NOT NULL DEFAULT 0");

        Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(
            (8L, 0L, 0L),
            ((long)Scalar(path, "PRAGMA user_version")!, (long)Scalar(path, "SELECT COUNT(*) FROM pragma_table_info('seats') WHERE name = 'stand_in'")!, (long)Scalar(path, "SELECT COUNT(*) FROM pragma_table_info('side_messages') WHERE name = 'from_stand_in'")!));
    }

    /// <summary>A failure on the first statement of the upgrade leaves version 8 too.</summary>
    [Fact]
    public void AFailureOnTheFirstStatementLeavesVersionEight()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "ALTER TABLE seats ADD COLUMN stand_in INTEGER NOT NULL DEFAULT 0");

        Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(8L, Scalar(path, "PRAGMA user_version"));
    }

    /// <summary>A file that already lies in the matches folder is upgraded where it lies, and no copy is made.</summary>
    [Fact]
    public async Task AFileInTheMatchesFolderIsUpgradedInPlaceWithNoCopy()
    {
        string matches = Directory.CreateDirectory(Path.Combine(_folder.Path, "matches")).FullName;
        string original = FormatEightSample.Create(matches);

        string prepared = await MatchFileCopy.PrepareAsync(original, matches, TestContext.Current.CancellationToken);
        MatchFile.OpenWrite(prepared).Dispose();

        Assert.Equal((original, 1, 12L), (prepared, Directory.GetFiles(matches).Length, Scalar(original, "PRAGMA user_version")));
    }

    /// <summary>A version 7 file from outside is refused by the copy, which leaves nothing in the matches folder and the original as it was.</summary>
    [Fact]
    public async Task AVersionSevenFileFromOutsideIsRefusedByTheCopyAndLeavesNothing()
    {
        string original = FormatEightSample.Create(Directory.CreateDirectory(Path.Combine(_folder.Path, "outside")).FullName);
        Run(original, "PRAGMA user_version=7");
        string before = HashOf(original);
        string matches = Path.Combine(_folder.Path, "matches");

        MatchStorageException refused = await Assert.ThrowsAsync<MatchStorageException>(() => MatchFileCopy.PrepareAsync(original, matches, TestContext.Current.CancellationToken));

        Assert.Equal(
            (MatchFileProblem.OtherVersion, before, 0),
            (refused.Problem, HashOf(original), Directory.Exists(matches) ? Directory.GetFiles(matches).Length : 0));
    }

    /// <summary>A sample outside the matches folder stays byte for byte the same when it is loaded.</summary>
    [Fact]
    public async Task ASampleOutsideTheMatchesFolderStaysTheSameAfterALoad()
    {
        string original = FormatEightSample.Create(Directory.CreateDirectory(Path.Combine(_folder.Path, "outside")).FullName);
        string before = HashOf(original);

        string prepared = await MatchFileCopy.PrepareAsync(original, Path.Combine(_folder.Path, "matches"), TestContext.Current.CancellationToken);
        (MatchDatabase database, _) = await MatchDatabase.OpenAsync(prepared, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal(before, HashOf(original));
    }

    /// <summary>The copy that a load made of a sample from outside is the current version.</summary>
    [Fact]
    public async Task TheCopyOfASampleFromOutsideIsUpgraded()
    {
        string original = FormatEightSample.Create(Directory.CreateDirectory(Path.Combine(_folder.Path, "outside")).FullName);

        string prepared = await MatchFileCopy.PrepareAsync(original, Path.Combine(_folder.Path, "matches"), TestContext.Current.CancellationToken);

        Assert.Equal(12L, Scalar(prepared, "PRAGMA user_version"));
    }

    /// <summary>Inspecting a version 8 file changes no byte of it.</summary>
    [Fact]
    public void InspectingTheSampleChangesNothing()
    {
        string path = FormatEightSample.Create(_folder.Path);
        string before = HashOf(path);

        _ = MatchFileInspector.Inspect(path);

        Assert.Equal(before, HashOf(path));
    }

    /// <summary>Inspecting a version 8 file reads its header.</summary>
    [Fact]
    public void TheHeaderOfTheSampleIsRead()
    {
        string path = FormatEightSample.Create(_folder.Path);

        MatchFileHeader header = MatchFileInspector.Inspect(path);

        Assert.Equal(("caribbean", 1, 2), (header.MapId, header.TurnNumber, header.Seats.Length));
    }

    /// <summary>The read-only reader still refuses version 8, because it cannot upgrade a file.</summary>
    [Fact]
    public void TheReadOnlyReaderRefusesVersionEight()
    {
        string path = FormatEightSample.Create(_folder.Path);

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map));

        Assert.Equal(MatchFileProblem.OtherVersion, refused.Problem);
    }

    /// <summary>A version 9 file gains the steps lost, with no unit damaged and the option off.</summary>
    [Fact]
    public async Task AVersionNineFileUpgradesWithEveryUnitWhole()
    {
        string path = VersionNineFile();

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal((12L, false), ((long)Scalar(path, "PRAGMA user_version")!, state.Settings.StepLosses));
        Assert.All(state.Units, unit => Assert.Equal(0, unit.StepsLost));
    }

    /// <summary>A version 10 file has no records, and upgrades to the current version with none.</summary>
    [Fact]
    public async Task AVersionTenFileUpgradesWithNoRecords()
    {
        string path = VersionNineFile(10);

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, _map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal(12L, Scalar(path, "PRAGMA user_version"));
        Assert.Empty(state.ServiceRecords);
    }

    /// <summary>A version 11 file with a battle upgrades to the current version, and its sub-units load undamaged.</summary>
    [Fact]
    public async Task AVersionElevenFileWithABattleUpgrades()
    {
        string path;
        GameMap map = StoredStates.Map("global");
        using (MatchFile file = MatchFile.Create(_folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, StoredBattleStates.HumanBattle());
        }

        Run(path, "UPDATE game_config SET value = replace(value, ',\"stepsLost\":1', '') WHERE value LIKE '%stepsLost%'");
        Run(path, "PRAGMA user_version=11");

        (MatchDatabase database, MatchState state) = await MatchDatabase.OpenAsync(path, map, TestContext.Current.CancellationToken);
        await database.DisposeAsync();

        Assert.Equal((12L, 0), ((long)Scalar(path, "PRAGMA user_version")!, state.Battle!.SubUnits.Sum(unit => unit.StepsLost)));
    }

    /// <summary>A step losses key that is neither 1 nor 0 refuses the file, as every other flag does.</summary>
    [Fact]
    public void AStepLossesKeyThatIsNoFlagIsRefused()
    {
        string path;
        using (MatchFile file = MatchFile.Create(_folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, _map);
            MatchTables.Replace(file, _map, StoredStates.TwoSeats());
        }

        Run(path, "UPDATE game_config SET value = 'yes' WHERE key = 'step_losses_enabled'");

        Assert.Contains("step_losses_enabled", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A failure in the statement that version 10 added leaves a version 9 file as it was.</summary>
    [Fact]
    public void AFailureLeavesAVersionNineFileAtNine()
    {
        string path = VersionNineFile();
        Run(path, "DROP TABLE units");

        Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(9L, Scalar(path, "PRAGMA user_version"));
    }

    /// <summary>Makes a new file of the caribbean match and takes it back to version 9, or to version 10, which lacks only the records.</summary>
    private string VersionNineFile(int version = 9)
    {
        string path;
        using (MatchFile file = MatchFile.Create(_folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, _map);
            MatchTables.Replace(file, _map, StoredStates.TwoSeats());
        }

        Run(path, "DELETE FROM game_config WHERE key = 'unit_service_records'");
        if (version == 9)
        {
            Run(path, "ALTER TABLE units DROP COLUMN steps_lost");
            Run(path, "DELETE FROM game_config WHERE key = 'step_losses_enabled'");
        }

        Run(path, $"PRAGMA user_version={version}");
        return path;
    }

    /// <summary>A file of version 7 is refused for writing.</summary>
    [Fact]
    public void VersionSevenIsRefusedForWriting()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "PRAGMA user_version=7");

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(MatchFileProblem.OtherVersion, refused.Problem);
    }

    /// <summary>A file of version 7 is refused by the inspector.</summary>
    [Fact]
    public void VersionSevenIsRefusedByTheInspector()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "PRAGMA user_version=7");

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchFileInspector.Inspect(path));

        Assert.Equal(MatchFileProblem.OtherVersion, refused.Problem);
    }

    /// <summary>A file of version 13 is refused for writing.</summary>
    [Fact]
    public void VersionThirteenIsRefusedForWriting()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "PRAGMA user_version=13");

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(MatchFileProblem.OtherVersion, refused.Problem);
    }

    /// <summary>A file of version 13 is refused by the inspector.</summary>
    [Fact]
    public void VersionThirteenIsRefusedByTheInspector()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "PRAGMA user_version=13");

        MatchStorageException refused = Assert.Throws<MatchStorageException>(() => MatchFileInspector.Inspect(path));

        Assert.Equal(MatchFileProblem.OtherVersion, refused.Problem);
    }

    /// <summary>A file of version 7 keeps its version after a refused write.</summary>
    [Fact]
    public void ARefusedVersionSevenFileIsNotChanged()
    {
        string path = FormatEightSample.Create(_folder.Path);
        Run(path, "PRAGMA user_version=7");
        string before = HashOf(path);
        Assert.Throws<MatchStorageException>(() => MatchFile.OpenWrite(path));

        Assert.Equal(before, HashOf(path));
    }

    /// <summary>The frame that the sample holds restores under this version.</summary>
    [Fact]
    public void TheFrameOfTheSampleRestoresWithTheStandInMarkOff()
    {
        string path = FormatEightSample.Create(_folder.Path);
        using MatchRecordReader reader = MatchRecordReader.Open(path);

        MatchState state = reader.FrameAt(Assert.Single(reader.Steps), _map);

        Assert.DoesNotContain(state.Seats, seat => seat.IsStandIn);
        Assert.Empty(state.ServiceRecords);
    }

    /// <summary>The frame of the sample holds the two seats of the sample.</summary>
    [Fact]
    public void TheFrameOfTheSampleHoldsTheSeatsOfTheSample()
    {
        string path = FormatEightSample.Create(_folder.Path);
        using MatchRecordReader reader = MatchRecordReader.Open(path);

        MatchState state = reader.FrameAt(Assert.Single(reader.Steps), _map);

        Assert.Equal(2, state.Seats.Length);
    }
}
