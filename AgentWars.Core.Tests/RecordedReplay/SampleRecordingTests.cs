using System.Text.Json.Nodes;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.RecordedReplay;

/// <summary>Writes the sample recordings that the screenshots of the client use.</summary>
/// <remarks>
/// <para>Purpose: The client's checks open real-looking files without any private data. This test rebuilds them from the committed extract into the folder that <c>AGENT_WARS_SAMPLE_RECORDINGS</c> names. Without the variable it is skipped, so no test run writes outside its own temporary folders.</para>
/// <para>When to use: Run by hand before starting the client on a recording, and by the client's checks.</para>
/// <para>Expected outcome: Nine files: fog-off, fog-on, finished, no-winner, damaged-turn, damaged, newer, port-match and unknown-map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SampleRecordingTests
{
    /// <summary>Writes every sample.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the folder for the screenshots. The damaged sample is the fog-off file cut in half, the newer one has a user version of 27, the port-match one carries the port's application ID, and the unknown-map one names a map that the port lacks.</para>
    /// <para>When to use: Run with the variable set.</para>
    /// <para>Expected outcome: The nine files exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WritesTheSamples()
    {
        string? target = Environment.GetEnvironmentVariable("AGENT_WARS_SAMPLE_RECORDINGS");
        Assert.SkipUnless(!string.IsNullOrEmpty(target), "AGENT_WARS_SAMPLE_RECORDINGS names no folder.");
        Directory.CreateDirectory(target!);

        ReplayExtract.Write("fog-off", target!);
        ReplayExtract.Write("fog-on", target!);
        ReplayExtract.Write("fog-off", target!, last =>
        {
            last["gameOver"] = true;
            last["winner"] = "opponent";
            last["gameEndReason"] = "last_side_standing";
        }, fileName: "finished");
        ReplayExtract.Write("fog-off", target!, last =>
        {
            last["gameOver"] = true;
            last["winner"] = string.Empty;
            last["gameEndReason"] = "mutual_elimination";
        }, fileName: "no-winner");
        ReplayExtract.Write("fog-on", target!, damagedTurn: 6, fileName: "damaged-turn");
        GameMap europe = GameMapLoader.Load(PackFolder.Root(), "western_europe");
        string battles = new BattleSample(europe).Build().Write(target!, "battles");
        Assert.Equal(7, MatchRecording.Open(battles, CancellationToken.None).WithBattles(europe, CancellationToken.None).Steps.Length);
        string damaged = ReplayExtract.Write("fog-off", target!, fileName: "damaged");
        using (var stream = new FileStream(damaged, FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(stream.Length / 2);
        }

        string newer = ReplayExtract.Write("fog-off", target!, fileName: "newer");
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = newer, Pooling = false }.ToString()))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version=27";
            command.ExecuteNonQuery();
        }

        string port = ReplayExtract.Write("fog-off", target!, fileName: "port-match");
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = port, Pooling = false }.ToString()))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "PRAGMA application_id=1096238916";
            command.ExecuteNonQuery();
        }

        ReplayExtract.Write("fog-off", target!, last => last["gameMap"] = new JsonObject { ["id"] = "nowhere" }, fileName: "unknown-map");
        RecordingProblem Refused(string name) => Assert.Throws<RecordingException>(() => MatchRecording.Open(Path.Combine(target!, name + ".agentwars"), CancellationToken.None)).Problem;
        Assert.Equal(RecordingProblem.Damaged, Refused("damaged"));
        Assert.Equal(RecordingProblem.NewerVersion, Refused("newer"));
        Assert.Equal(RecordingProblem.PortMatch, Refused("port-match"));
        Assert.Equal(RecordingProblem.MapNotInstalled, Refused("unknown-map"));
        Assert.NotEmpty(MatchRecording.Open(Path.Combine(target!, "damaged-turn.agentwars"), CancellationToken.None).Turns);
        foreach (string name in new[] { "fog-off", "fog-on", "finished", "no-winner", "damaged-turn", "damaged", "newer", "port-match", "unknown-map" })
        {
            Assert.True(File.Exists(Path.Combine(target!, name + ".agentwars")));
        }
    }
}
