using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests the commander facts that a recording gives to the replay's standings.</summary>
/// <remarks>
/// <para>Purpose: The fields are read one by one, so a missing or wrongly typed one never refuses the recording. Model IDs here are made up.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedCommandersTests
{
    /// <summary>The map that the snapshots use.</summary>
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    /// <summary>Makes a commander object.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A commander as the Electron game writes it, with a key flag that must never be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Dictionary<string, object?> Commander() => new()
    {
        ["modelId"] = "made-up/model-y",
        ["reasoningEffort"] = "high",
        ["providerSort"] = "price",
        ["doctrineChoice"] = "random",
        ["hasApiKey"] = true,
        ["doctrine"] = "cautious",
    };

    /// <summary>Opens a two-turn recording whose last snapshot is changed by the caller.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the file and opens it.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The open recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The scratch folder.</param>
    /// <param name="change">The change to the last snapshot.</param>
    private static MatchRecording Record(TemporaryFolder folder, Action<Dictionary<string, object?>, List<Dictionary<string, object?>>>? change)
    {
        var builder = new RecordingBuilder();
        for (int turn = 1; turn <= 2; turn++)
        {
            Dictionary<string, object?> snapshot = SnapshotFactory.Create(Map, turn);
            if (turn == 2)
            {
                change?.Invoke(snapshot, [.. ((List<object>)snapshot["seats"]!).Cast<Dictionary<string, object?>>()]);
            }

            builder.AddSnapshot(turn, snapshot);
        }

        return MatchRecording.Open(builder.Write(folder.Path, Guid.NewGuid().ToString("N")), CancellationToken.None);
    }

    /// <summary>A finished recording with full fields gives its commanders and the drawn doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: The main case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Cost, count, time, model and effort, and the doctrine in the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedRecordingGivesItsCommandersAndTheDrawnDoctrine()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder, (snapshot, seats) =>
        {
            snapshot["gameOver"] = true;
            snapshot["winner"] = "opponent";
            snapshot["gameEndReason"] = "last_side_standing";
            seats[1]["commander"] = Commander();
            seats[1]["costUsd"] = 1.25;
            seats[1]["consultationCount"] = 7;
            seats[1]["thinkTimeMs"] = 125_000;
        });

        RecordedCommander commander = Assert.Single(recording.Commanders);
        Assert.Equal(new RecordedCommander(new SeatId(2), "made-up/model-y", "high", 1.25, 7, TimeSpan.FromSeconds(125)), commander);
        MatchView last = recording.ReadTurn(1, Map).View;
        Assert.Equal(new SeatDoctrine(DoctrineChoice.Random, Doctrine.Cautious), last.Seats.Single(seat => seat.Id == new SeatId(2)).RevealedDoctrine);
        Assert.Null(last.Seats.Single(seat => seat.Id == new SeatId(1)).RevealedDoctrine);
        Assert.NotNull(last.CityCounts);
    }

    /// <summary>A recording without the fields opens and shows nothing extra.</summary>
    /// <remarks>
    /// <para>Purpose: Old recordings must stay openable.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No commanders and no revealed doctrine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordingWithoutTheFieldsOpensWithNoCommanders()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder, (snapshot, _) => snapshot["gameOver"] = true);

        Assert.Empty(recording.Commanders);
        Assert.All(recording.ReadTurn(1, Map).View.Seats, seat => Assert.Null(seat.RevealedDoctrine));
    }

    /// <summary>Wrong kinds and out-of-range numbers count as zero or missing, and the recording still opens.</summary>
    /// <remarks>
    /// <para>Purpose: A typed read would refuse the whole file on any of these.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Zero numbers and a null model, with the commander kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadValuesCountAsZeroOrMissing()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder, (_, seats) =>
        {
            Dictionary<string, object?> bad = Commander();
            bad["modelId"] = 42;
            bad["reasoningEffort"] = "  ";
            seats[1]["commander"] = bad;
            seats[1]["costUsd"] = "3";
            seats[1]["consultationCount"] = 3.5;
            seats[1]["thinkTimeMs"] = 1e300;
            seats[2]["commander"] = Commander();
            seats[2]["costUsd"] = -4;
            seats[2]["consultationCount"] = 3_000_000_000L;
            seats[2]["thinkTimeMs"] = -5;
        });

        Assert.Equal(new RecordedCommander(new SeatId(2), null, null, 0, 0, TimeSpan.Zero), recording.Commanders[0]);
        Assert.Equal(new RecordedCommander(new SeatId(3), "made-up/model-y", "high", 0, 0, TimeSpan.Zero), recording.Commanders[1]);
    }

    /// <summary>A commander that is not an object counts as none.</summary>
    /// <remarks>
    /// <para>Purpose: The seat then has no commander line.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No commanders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACommanderThatIsAStringCountsAsNone()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = Record(folder, (_, seats) => seats[1]["commander"] = "text");

        Assert.Empty(recording.Commanders);
    }

    /// <summary>An unknown doctrine text gives no doctrine, and a running recording reveals none.</summary>
    /// <remarks>
    /// <para>Purpose: A bad text leaves the doctrine out, and the draw is secret until the end.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownDoctrineAndARunningMatchRevealNothing()
    {
        using var folder = new TemporaryFolder();
        MatchRecording unknown = Record(folder, (snapshot, seats) =>
        {
            snapshot["gameOver"] = true;
            Dictionary<string, object?> commander = Commander();
            commander["doctrine"] = "reckless";
            seats[1]["commander"] = commander;
        });
        MatchRecording running = Record(folder, (_, seats) => seats[1]["commander"] = Commander());

        Assert.Null(unknown.ReadTurn(1, Map).View.Seats[1].RevealedDoctrine);
        Assert.Null(running.ReadTurn(1, Map).View.Seats[1].RevealedDoctrine);
    }
}
