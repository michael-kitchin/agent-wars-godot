using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that the first tables store what they should and refuse what they should.</summary>
/// <remarks>
/// <para>Purpose: Proves a state's map, seats, units and economy come back from a file, and that wrong files are refused.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoredStateRoundTripTests
{
    /// <summary>A second, smaller state leaves no rows of the first.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a write replaces everything.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The file holds the two seat state only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SecondSmallerStateLeavesNothingOfTheFirst()
    {
        GameMap map = StoredStates.Map("global");
        MatchState large = StoredStates.KnockedOut();
        MatchState small = StoredStates.Start("global", StoredStates.Settings(false), 7, new(SeatKind.Human), new(SeatKind.Ai));
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, large);
            MatchTables.Replace(file, map, small);
        }

        MatchState read = MatchStateReader.Read(path, map);
        Assert.Null(StateWalker.FirstDifference(small, read));
        Assert.Equal(2, read.Seats.Length);
        Assert.Empty(read.Production);
    }

    /// <summary>A hex held by nobody has no row, and a hex held by the neutral owner has one.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the two stay apart.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The neutral hex is neutral and the absent one is absent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralControlAndAbsentControlStayApart()
    {
        GameMap map = StoredStates.Map("global");
        MatchState state = StoredStates.KnockedOut();
        MatchState read = StoredStates.RoundTrip(map, state);
        HexCell neutral = state.Control.First(pair => pair.Value.Seat is null).Key;
        Assert.True(read.Control.TryGetValue(neutral, out Owner owner) && owner.Seat is null);
        Assert.Equal(state.Control.Count, read.Control.Count);
    }

    /// <summary>A file with another application ID or version is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the checks before any table is read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A storage exception that names the problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherApplicationIdOrVersionIsRefused()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        string other = Path.Combine(folder.Path, "other.sqlite");
        Pragma(other, "PRAGMA application_id = 5; CREATE TABLE t (a)");
        Assert.Contains("not an Agent Wars", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(other, map)).Message, StringComparison.Ordinal);

        string versioned = Path.Combine(folder.Path, "versioned.sqlite");
        Pragma(versioned, $"PRAGMA application_id = {MatchFileSettings.ApplicationId}; PRAGMA user_version = {MatchFileSettings.FormatVersion - 1}");
        Assert.Contains($"version {MatchFileSettings.FormatVersion - 1}", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(versioned, map)).Message, StringComparison.Ordinal);

        string notDatabase = Path.Combine(folder.Path, "text.sqlite");
        File.WriteAllText(notDatabase, "this is not a database, and it is long enough to be read as one by SQLite " + new string('x', 200));
        Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(notDatabase, map));
        Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(Path.Combine(folder.Path, "missing.sqlite"), map));
    }

    /// <summary>Damage and cargo are stored in the reference's columns.</summary>
    /// <remarks>
    /// <para>Purpose: A round trip alone would pass with swapped columns or a wrong count.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One row for each unit aboard, the rubble flag on each damaged cell with the features it kept, and no damaged cell among those that can be fortified.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DamageAndCargoAreInTheReferenceColumns()
    {
        GameMap map = StoredStates.Map("global");
        MatchState state = StoredStates.Busy();
        using var folder = new TemporaryFolder();
        using MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System);
        MatchTables.Initialize(file, map);
        MatchTables.Replace(file, map, state);
        var reader = new RowReader(file.Connection);

        string[] aboard = [.. state.Units.Where(unit => unit.Carrier is not null).Select(unit => $"{unit.Id} on {unit.Carrier}").Order(StringComparer.Ordinal)];
        Assert.Equal(2, aboard.Length);
        Assert.Equal(aboard, reader.Query("SELECT land_unit_id, naval_unit_id FROM unit_transport_assignments", row => $"{row.GetString(0)} on {row.GetString(1)}").Order(StringComparer.Ordinal));

        Assert.Equal(
            state.Rubble.Select(pair => $"{pair.Key} {(pair.Value.IsUrban ? 1 : 0)}{(pair.Value.IsAirport ? 1 : 0)}{(pair.Value.IsSeaport ? 1 : 0)}").Order(StringComparer.Ordinal),
            reader.Query("SELECT h3_index, is_urban, is_airport, is_seaport FROM res_t_feature_overrides WHERE is_rubble = 1", row => $"{row.GetString(0)} {row.GetInt32(1)}{row.GetInt32(2)}{row.GetInt32(3)}").Order(StringComparer.Ordinal));

        long open = reader.Query("SELECT COUNT(*) FROM res_t_feature_overrides WHERE is_urban = 1 AND is_rubble = 0 AND is_fortified = 0 AND parent_h3_index IN (SELECT h3_index FROM res_s_infrastructure)", row => row.GetInt64(0))[0];
        Assert.Equal(open, reader.Query("SELECT SUM(fortifiable_count) FROM res_s_infrastructure", row => row.GetInt64(0))[0]);
    }

    /// <summary>A unit aboard a carrier that is not in the file is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A lost row must not silently put the unit on the ground.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A storage exception that names the carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingCarrierIsRefused()
    {
        GameMap map = StoredStates.Map("global");
        MatchState state = StoredStates.Busy();
        UnitId carrier = state.Units.First(unit => unit.Carrier is not null).Carrier!.Value;
        MatchState broken = state with { Units = [.. state.Units.Where(unit => unit.Id != carrier)] };
        Assert.Contains(carrier.ToString(), Assert.Throws<MatchStorageException>(() => StoredStates.RoundTrip(map, broken)).Message, StringComparison.Ordinal);
    }

    /// <summary>A file of another map or without the opening state is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the map check and the missing-state check.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A storage exception that names the problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherMapOrNoOpeningStateIsRefused()
    {
        GameMap global = StoredStates.Map("global");
        GameMap caribbean = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            Assert.True(File.Exists(path));
            MatchTables.Initialize(file, caribbean);
        }

        Assert.Contains("opening state", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, caribbean)).Message, StringComparison.Ordinal);
        string written;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            written = file.FilePath;
            MatchTables.Initialize(file, caribbean);
            MatchTables.Replace(file, caribbean, StoredStates.TwoSeats());
        }

        Assert.Contains("caribbean", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(written, global)).Message, StringComparison.Ordinal);
    }

    /// <summary>A file that a crash left in the middle of a write still gives the turn before it.</summary>
    /// <remarks>
    /// <para>Purpose: SQLite must undo the unfinished write from the journal beside the file, which a read-only connection cannot do.</para>
    /// <para>When to use: After a change to how a file is opened for reading.</para>
    /// <para>Expected outcome: Turn 1, from a copy of the file and its journal that was taken during the write of turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FileLeftInTheMiddleOfAWriteGivesTheTurnBeforeIt()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState first = StoredStates.TwoSeats() with { TurnNumber = 1 };
        using var folder = new TemporaryFolder();
        string crashed = Path.Combine(folder.Path, "crashed.sqlite");
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, first);
            file.InTransaction(transaction =>
            {
                var writer = new RowWriter(file.Connection, transaction);
                // A tiny cache makes SQLite write the journal and the changed pages before the commit.
                writer.Execute("PRAGMA cache_size = 1");
                writer.Execute("UPDATE turn_state SET turn_number = 2");
                writer.Execute("UPDATE hexes SET map_role = NULL");
                CopyOpenFile(file.FilePath, crashed);
                CopyOpenFile(file.FilePath + "-journal", crashed + "-journal");
            });
        }

        Assert.Null(StateWalker.FirstDifference(first, MatchStateReader.Read(crashed, map)));
    }

    /// <summary>Copies a file that SQLite holds open.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the state that a crash would leave on the disk.</para>
    /// <para>When to use: During a transaction.</para>
    /// <para>Expected outcome: The target holds the bytes written so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void CopyOpenFile(string source, string target)
    {
        using var from = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var to = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
        from.CopyTo(to);
    }

    /// <summary>Creates a database file with the given statements.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a file that another program could have written.</para>
    /// <para>When to use: Before a read that must be refused.</para>
    /// <para>Expected outcome: The file holds what the statements set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void Pragma(string path, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
