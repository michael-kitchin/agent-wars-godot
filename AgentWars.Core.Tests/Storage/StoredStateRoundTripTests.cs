using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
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
    /// <summary>The parts that the later tables store.</summary>
    private static readonly HashSet<string> NotYetStored =
    [
        "MatchSeat.HireOrders", "MatchSeat.NextHireNumber", "MatchSeat.Intel", "MatchSeat.LastTurn",
        "MatchState.StandingOrders", "MatchState.Infrastructure", "MatchState.FortifiedCells",
    ];

    /// <summary>Every sample comes back with the parts these tables store.</summary>
    /// <remarks><para>Purpose: The round trip.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: No leaf differs.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public void EverySampleComesBack()
    {
        foreach ((string name, GameMap map, MatchState state) in StoredStates.All())
        {
            MatchState read = StoredStates.RoundTrip(map, state);
            Assert.True(StateWalker.Walk(state, NotYetStored).Count > 100, $"{name}: the walk found too little to compare.");
            Assert.True(StateWalker.FirstDifference(state, read, NotYetStored) is null, $"{name}: {StateWalker.FirstDifference(state, read, NotYetStored)}");
        }
    }

    /// <summary>A second, smaller state leaves no rows of the first.</summary>
    /// <remarks><para>Purpose: Proves a write replaces everything.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: The file holds the two seat state only.</para><para>Exceptions: None.</para></remarks>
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
        Assert.Null(StateWalker.FirstDifference(small, read, NotYetStored));
        Assert.Equal(2, read.Seats.Length);
        Assert.Empty(read.Production);
    }

    /// <summary>A hex held by nobody has no row, and a hex held by the neutral owner has one.</summary>
    /// <remarks><para>Purpose: Proves the two stay apart.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: The neutral hex is neutral and the absent one is absent.</para><para>Exceptions: None.</para></remarks>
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
    /// <remarks><para>Purpose: Proves the checks before any table is read.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: A storage exception that names the problem.</para><para>Exceptions: None.</para></remarks>
    [Fact]
    public void OtherApplicationIdOrVersionIsRefused()
    {
        GameMap map = StoredStates.Map("caribbean");
        using var folder = new TemporaryFolder();
        string other = Path.Combine(folder.Path, "other.sqlite");
        Pragma(other, "PRAGMA application_id = 5; CREATE TABLE t (a)");
        Assert.Contains("not an Agent Wars", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(other, map)).Message, StringComparison.Ordinal);

        string versioned = Path.Combine(folder.Path, "versioned.sqlite");
        Pragma(versioned, $"PRAGMA application_id = {MatchFileSettings.ApplicationId}; PRAGMA user_version = 2");
        Assert.Contains("version 2", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(versioned, map)).Message, StringComparison.Ordinal);

        string notDatabase = Path.Combine(folder.Path, "text.sqlite");
        File.WriteAllText(notDatabase, "this is not a database, and it is long enough to be read as one by SQLite " + new string('x', 200));
        Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(notDatabase, map));
        Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(Path.Combine(folder.Path, "missing.sqlite"), map));
    }

    /// <summary>A file of another map or without the opening state is refused.</summary>
    /// <remarks><para>Purpose: Proves the map check and the missing-state check.</para><para>When to use: Runs with the core tests.</para><para>Expected outcome: A storage exception that names the problem.</para><para>Exceptions: None.</para></remarks>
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

    /// <summary>Creates a database file with the given statements.</summary>
    private static void Pragma(string path, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
