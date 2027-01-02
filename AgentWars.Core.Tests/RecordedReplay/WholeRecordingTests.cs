using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Timelines;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.RecordedReplay;

/// <summary>Compares the user's real recordings with what the port reads, on every turn.</summary>
/// <remarks>
/// <para>Purpose: The committed extract proves the reader on every pull request. This test proves it again on the real files, when two environment variables name them. Each file is copied into a temporary folder first, and only the copy is opened. The test reads three tables of the state frames, units, territory and infrastructure, into types that declare nothing else, and no prompt, reply or message.</para>
/// <para>When to use: Run by hand with <c>AGENT_WARS_RECORDING_FOG_OFF</c> and <c>AGENT_WARS_RECORDING_FOG_ON</c> set, in the shell command that needs them. Without them it is skipped.</para>
/// <para>Expected outcome: Equal tables on every turn, and a playback on every turn after the first. A failure names turns, unit IDs and hexes, never a path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WholeRecordingTests
{
    /// <summary>The options for the frame payloads.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the Electron game's names.</para>
    /// <para>When to use: By <see cref="ExpectedTablesOf"/>.</para>
    /// <para>Expected outcome: Web defaults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Compares one real recording with its own tables.</summary>
    /// <remarks>
    /// <para>Purpose: Checks units, territory, damage, fortifications and that every turn after the first has a playback whose changes are all explained.</para>
    /// <para>When to use: Run with the variable named in the data attribute set.</para>
    /// <para>Expected outcome: No difference on any turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="variable">The name of the environment variable that holds the path.</param>
    [Theory]
    [InlineData("AGENT_WARS_RECORDING_FOG_OFF")]
    [InlineData("AGENT_WARS_RECORDING_FOG_ON")]
    public void TheRealRecordingMatchesItsOwnTables(string variable)
    {
        string? source = Environment.GetEnvironmentVariable(variable);
        Assert.SkipUnless(!string.IsNullOrEmpty(source) && File.Exists(source), "The recording is not named by its variable.");
        using var folder = new TemporaryFolder();
        string copy = Path.Combine(folder.Path, "copy.agentwars");
        File.Copy(source!, copy);

        PackedRecording rows = RecordingRows.Read(copy, CancellationToken.None);
        MatchRecording recording = MatchRecording.Open(copy, CancellationToken.None);
        GameMap map = GameMapLoader.Load(PackFolder.Root(), recording.MapId);
        recording.CheckMap(map);
        Dictionary<int, ExpectedTables> expected = ExpectedTablesOf(copy, recording.Turns[^1]);
        var problems = new List<string>();

        for (int index = 0; index < recording.Turns.Length; index++)
        {
            RecordingTurn turn = recording.ReadTurn(index, map);
            PackedTurn packed = rows.Turns[index];
            SnapshotJson snapshot = RecordingRows.Unpack<SnapshotRowJson>(index == rows.Turns.Length - 1 ? packed.Newest : packed.First).Snapshot!;
            Dictionary<string, SeatId> seats = snapshot.Seats!.ToDictionary(seat => seat.SeatId!, seat => new SeatId(seat.SeatOrder!.Value), StringComparer.Ordinal);
            ReplayComparison.CompareTurn(turn, expected[turn.TurnNumber], text => text == "neutral" ? Owner.Neutral : Owner.Of(seats[text]), map);
            if (index == 0)
            {
                Assert.Null(turn.Playback);
                continue;
            }

            Assert.True(turn.Playback is not null, $"Turn {turn.TurnNumber} has no playback.");
            ResolutionJson result = LastResult(rows.Turns[index - 1]);
            problems.AddRange(ReplayComparison.Unexplained(
                turn,
                result.RemovedUnits?.Select(row => row.Id!) ?? [],
                (result.MissileLaunches?.Select(row => row.UnitId!) ?? []).ToHashSet(StringComparer.Ordinal)));
        }

        MatchRecording whole = recording.WithBattles(map, TestContext.Current.CancellationToken);
        foreach (TimelineStep step in whole.Steps)
        {
            Assert.Equal(step.IsBeat, whole.ReadStep(step, map).Battle is not null);
        }

        TestContext.Current.TestOutputHelper?.WriteLine(
            $"{whole.Steps.Count(step => step.IsBeat)} beats of {whole.Steps.Where(step => step.IsBeat).Select(step => step.Battle).Distinct().Count()} battles in {whole.Steps.Length} steps");
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Reads the newest strategic result of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the check the removed units and launches of the result that leads into the next turn.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The parsed result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The packed turn before.</param>
    private static ResolutionJson LastResult(PackedTurn turn) =>
        turn.Results.Select(RecordingRows.Unpack<ResolutionRowJson>).Last(row => row.Kind == "strategic").Result!;

    /// <summary>Reads the three tables of the state frames.</summary>
    /// <remarks>
    /// <para>Purpose: The first frame of each turn, and for the last turn the newest, as the committed extract does.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The expected tables by turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="copy">The path of the copy.</param>
    /// <param name="lastTurn">The last recorded turn.</param>
    private static Dictionary<int, ExpectedTables> ExpectedTablesOf(string copy, int lastTurn)
    {
        var result = new Dictionary<int, ExpectedTables>();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = copy, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT turn_number, payload FROM match_records WHERE kind = 'frame' AND record_type = 'state' AND scope = 'strategic' ORDER BY record_id";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            int turn = reader.GetInt32(0);
            if (result.ContainsKey(turn) && turn != lastTurn)
            {
                continue;
            }

            using var zlib = new ZLibStream(new MemoryStream(reader.GetFieldValue<byte[]>(1)), CompressionMode.Decompress);
            FrameJson frame = JsonSerializer.Deserialize<FrameJson>(zlib, Options)!;
            result[turn] = new ExpectedTables(
                [.. frame.Tables!.Units!.Rows.Select(row => (Text(row, frame.Tables.Units, "id"), Text(row, frame.Tables.Units, "player"), Text(row, frame.Tables.Units, "h3_index")))],
                [.. frame.Tables.ResSControl!.Rows.Where(row => Text(row, frame.Tables.ResSControl, "controller_player_id").Length > 0)
                    .Select(row => (Text(row, frame.Tables.ResSControl, "h3_index"), Text(row, frame.Tables.ResSControl, "controller_player_id")))],
                [.. frame.Tables.ResSInfrastructure!.Rows.Select(row => (
                    Text(row, frame.Tables.ResSInfrastructure, "h3_index"),
                    Number(row, frame.Tables.ResSInfrastructure, "urban_hex_count"),
                    Number(row, frame.Tables.ResSInfrastructure, "airport_count"),
                    Number(row, frame.Tables.ResSInfrastructure, "seaport_count"),
                    Number(row, frame.Tables.ResSInfrastructure, "fortified_count")))]);
        }

        return result;
    }

    /// <summary>Reads a text cell by its column name.</summary>
    /// <remarks>
    /// <para>Purpose: A table is a column list and rows.</para>
    /// <para>When to use: By <see cref="ExpectedTablesOf"/>.</para>
    /// <para>Expected outcome: The text, or an empty text for null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="table">The table.</param>
    /// <param name="column">The column.</param>
    private static string Text(List<JsonElement> row, TableJson table, string column) => row[table.Columns!.IndexOf(column)].GetString() ?? string.Empty;

    /// <summary>Reads a number cell by its column name.</summary>
    /// <remarks>
    /// <para>Purpose: A table is a column list and rows.</para>
    /// <para>When to use: By <see cref="ExpectedTablesOf"/>.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="table">The table.</param>
    /// <param name="column">The column.</param>
    private static int Number(List<JsonElement> row, TableJson table, string column) => row[table.Columns!.IndexOf(column)].GetInt32();

    /// <summary>The payload of a state frame, with only the three tables.</summary>
    /// <remarks>
    /// <para>Purpose: Declares nothing else, so no other table is ever read into memory as data.</para>
    /// <para>When to use: By <see cref="ExpectedTablesOf"/>.</para>
    /// <para>Expected outcome: The tables.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Tables">The tables.</param>
    private sealed record FrameJson(TablesJson? Tables);

    /// <summary>The three tables that the check reads.</summary>
    /// <remarks>
    /// <para>Purpose: Units, territory and infrastructure.</para>
    /// <para>When to use: In <see cref="FrameJson"/>.</para>
    /// <para>Expected outcome: Tables by name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Units">The units table.</param>
    /// <param name="ResSControl">The territory table.</param>
    /// <param name="ResSInfrastructure">The infrastructure table.</param>
    private sealed record TablesJson(
        TableJson? Units,
        [property: JsonPropertyName("res_s_control")] TableJson? ResSControl,
        [property: JsonPropertyName("res_s_infrastructure")] TableJson? ResSInfrastructure);

    /// <summary>One recorded table.</summary>
    /// <remarks>
    /// <para>Purpose: A column list and rows of cells.</para>
    /// <para>When to use: In <see cref="TablesJson"/>.</para>
    /// <para>Expected outcome: The columns and the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Columns">The column names.</param>
    /// <param name="Rows">The rows.</param>
    private sealed record TableJson(List<string>? Columns, List<List<JsonElement>> Rows);
}
