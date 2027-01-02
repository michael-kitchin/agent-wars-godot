using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Timelines;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests that a battle that cannot be read is left out and refuses nothing.</summary>
/// <remarks>
/// <para>Purpose: A recording must open with all its turns whatever its battle rows hold.</para>
/// <para>When to use: Run it after a change to how battles are read.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedBattleFailureTests
{
    /// <summary>The map of the made-up recordings.</summary>
    /// <remarks>
    /// <para>Purpose: The reader checks every battle against its map.</para>
    /// <para>When to use: By every test.</para>
    /// <para>Expected outcome: The map, loaded once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    /// <summary>The hex of the battles.</summary>
    /// <remarks>
    /// <para>Purpose: A battle needs a hex that the map has.</para>
    /// <para>When to use: By every test.</para>
    /// <para>Expected outcome: A home hex of the first home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Hex = Map.Homes[0].Hexes[0];

    /// <summary>Gives the ways in which a battle is damaged.</summary>
    /// <remarks>
    /// <para>Purpose: One case for each kind of fault.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: The names of the faults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Faults => ["gap", "late", "reason", "damaged", "cell", "owner", "unit", "twice"];

    /// <summary>A damaged battle is left out, and the turns and a sound battle stay.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that half a battle is never shown.</para>
    /// <para>When to use: Run it after a change to the checks.</para>
    /// <para>Expected outcome: The turn and the two beats of the sound battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fault">The fault.</param>
    [Theory]
    [MemberData(nameof(Faults))]
    public void ADamagedBattleIsLeftOutAlone(string fault)
    {
        using var folder = new TemporaryFolder();
        var bad = new BattleFactory(Map, Hex, 1, "tb-bad-1");
        var sound = new BattleFactory(Map, Map.Homes[1].Hexes[0], 1, "tb-sound-2");
        var builder = new RecordingBuilder().AddSnapshot(1, SnapshotFactory.Create(Map, 1));
        void Change(Action<Dictionary<string, object?>> change) => bad.Frame(builder, 1, bad.Snapshot(1, change));
        switch (fault)
        {
            case "gap":
                bad.Frame(bad.Frame(builder, 1), 3);
                break;
            case "late":
                bad.Frame(builder, 3);
                break;
            case "reason":
                Change(session => session["aiOnlyEndReason"] = "weather");
                break;
            case "damaged":
                builder.AddBeatRow("view_snapshot", 1, (bad.Id, 1), [1, 2, 3]);
                break;
            case "cell":
                Change(session => session["tacticalChildH3Indexes"] = new List<string> { Map.Homes[2].Hexes[0].ToString() });
                break;
            case "twice":
                Change(session => ((Dictionary<string, string>)session["tacticalTerrainKindByH3"]!)[bad.Cell(0).ToUpperInvariant()] = "plains");
                break;
            case "owner":
                Change(session => session["leadPartyId"] = "stranger");
                break;
            default:
                Change(session => ((Dictionary<string, object?>)((List<object>)session["subUnits"]!)[0])["id"] = "h1-i1:01");
                break;
        }

        sound.Frame(sound.Frame(builder, 1), 2);

        MatchRecording recording = MatchRecording.Open(builder.Write(folder.Path), CancellationToken.None).WithBattles(Map, TestContext.Current.CancellationToken);

        Assert.Equal([new TimelineStep(1, null, 0), new(1, sound.Id, 1), new(1, sound.Id, 2)], recording.Steps);
    }

    /// <summary>Battle rows that do not fit what is left of the byte budget are left out.</summary>
    /// <remarks>
    /// <para>Purpose: The battles never take more memory than the recording is allowed, and never refuse it.</para>
    /// <para>When to use: Run it after a change to how the rows are read.</para>
    /// <para>Expected outcome: The turns stay and there is no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleOverTheBudgetIsLeftOut()
    {
        using var folder = new TemporaryFolder();
        var battle = new BattleFactory(Map, Hex, 1, "tb-big-1");
        var builder = new RecordingBuilder().AddSnapshot(1, SnapshotFactory.Create(Map, 1));
        string path = battle.Frame(builder, 1).Write(folder.Path);
        var turns = new PackedRecording([new PackedTurn(1, new PackedRow(1, []), new PackedRow(1, []), [])]);
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();

        PackedRecording small = RecordedBattleRows.Read(connection, turns, 10, CancellationToken.None);
        PackedRecording enough = RecordedBattleRows.Read(connection, turns, 1_000_000, CancellationToken.None);

        Assert.Empty(small.Battles);
        Assert.Same(turns.Turns[0].First, small.Turns[0].First);
        Assert.Single(enough.Battles);
    }
}
