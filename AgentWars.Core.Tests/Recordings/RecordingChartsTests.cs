using System.Text.Json;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests what a recording gives the charts.</summary>
/// <remarks>
/// <para>Purpose: A recording's statistics, stances, postures, agreements, decisions and attacks are read as facts, in the same shape as a live match keeps them, and nothing else is read or kept. The seats are human, opponent and opponent2, which are seats 1, 2 and 3.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingChartsTests
{
    private const string Marker = "ZZ-MARKER-TEXT-ZZ";

    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "western_europe");

    private static readonly SeatId Human = new(1);

    private static readonly SeatId Opponent = new(2);

    private static readonly SeatId Opponent2 = new(3);

    private static object Side(string seat, int hexes, int? lost = 0) => new
    {
        seatId = seat,
        @out = false,
        builtUnits = new { infantry = 3, armor = 2, naval = 1, air = 0, missile = 1 },
        mercenaryUnits = new { infantry = 1, armor = 0, naval = 0, air = 0 },
        hexes,
        productionPerTurn = 4,
        storedPoints = 2,
        treasury = 50,
        upkeepPerTurn = 1,
        unitsLost = lost,
        costUsd = 0.25,
    };

    private static object Statistics(int turn, int hexes, object? postures, bool withTaken = true) => new
    {
        turnNumber = turn,
        sides = new[] { Side("human", hexes), Side("opponent", hexes + 1) },
        relationships = new[] { new { seatId = "opponent", towardSeatId = "human", stance = "wary", trust = 2, threat = 3, reportedTurn = turn - 1 } },
        hexesTaken = withTaken ? new[] { new { bySeatId = "opponent", fromSeatId = "human", hexes = 2 } } : null,
        postures,
    };

    private static object Agreement(int id, string status, int endTurn, string terms = Marker, string reason = Marker) => new
    {
        agreementId = id,
        seatId = "opponent",
        counterpartSeatId = "opponent2",
        kind = "non_aggression",
        status,
        intent = "keep",
        startTurn = 1,
        endTurn,
        zoneH3 = Array.Empty<string>(),
        againstSeatId = (string?)null,
        terms,
        reason,
    };

    private static object[] Units(int count) =>
        [.. Enumerable.Range(0, count).Select(_ => new { attribution = new { responsibleOwnerIds = AttackerIds } })];

    private static readonly string[] AttackerIds = ["opponent"];

    private static RecordingBuilder Base()
    {
        var builder = new RecordingBuilder();
        builder.AddSnapshot(1, SnapshotFactory.Create(Map, 1)).AddSnapshot(2, SnapshotFactory.Create(Map, 2));
        return builder;
    }

    private static MatchRecording Open(RecordingBuilder builder, TemporaryFolder folder) =>
        MatchRecording.Open(builder.Write(folder.Path, Guid.NewGuid().ToString("N")), CancellationToken.None);

    private static RecordingBuilder Event(RecordingBuilder builder, string type, int turn, object payload, string visibility = "public") =>
        builder.AddRow(type, "strategic", turn, visibility, RecordingBuilder.Pack(payload));

    /// <summary>Statistics and postures are read, and stances and postures are keyed one turn lower.</summary>
    /// <remarks>
    /// <para>Purpose: The charts adapter shifts the relations back, so a recording must key them as a live match does.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Turn 2 statistics, stances and postures at turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StatisticsAndPosturesAreReadWithTheKeyShift()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Event(Base(), "side_statistics", 2, Statistics(2, 10, new[] { new { seatId = "opponent", posture = "blitz", declared = true, acting = false } }));

        RecordingCharts charts = Open(builder, folder).Charts;

        Assert.Equal([Human, Opponent], charts.Statistics.Sides.Select(row => row.Seat));
        Assert.All(charts.Statistics.Sides, row => Assert.Equal(2, row.TurnNumber));
        Assert.Equal((10, 3, 1), (charts.Statistics.Sides[0].Hexes, charts.Statistics.Sides[0].BuiltUnits.Infantry, charts.Statistics.Sides[0].MercenaryUnits.Infantry));
        Assert.Equal(new HexesTaken(2, Opponent, Human, 2), Assert.Single(charts.Statistics.Taken));
        StanceEntry stance = Assert.Single(charts.Relations.Stances);
        Assert.Equal((1, Stance.Wary, 2, 3, 1), (stance.TurnNumber, stance.Stance, stance.Trust, stance.Threat, stance.ReportedTurn));
        Assert.Equal(new PostureEntry(Opponent, 1, Posture.Blitz, true, false), Assert.Single(charts.Relations.Postures));
        Assert.Empty(charts.TurnsWithoutPostures);
    }

    /// <summary>The last event of a turn wins.</summary>
    /// <remarks>
    /// <para>Purpose: A turn may record statistics again after a battle.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The second event's hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastEventOfATurnWins()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Event(Event(Base(), "side_statistics", 2, Statistics(2, 10, Array.Empty<object>())), "side_statistics", 2, Statistics(2, 20, Array.Empty<object>()));

        Assert.Equal(20, Open(builder, folder).Charts.Statistics.Sides[0].Hexes);
    }

    /// <summary>A recording with no valid postures list marks the turn "not recorded", and a bad entry is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Recordings before 3.4.0 have no postures.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The turn is in <see cref="RecordingCharts.TurnsWithoutPostures"/>, and an unknown posture is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingPosturesListMarksTheTurnNotRecordedAndABadEntryIsDropped()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Event(Base(), "side_statistics", 1, Statistics(1, 10, null));
        Event(builder, "side_statistics", 2, Statistics(2, 10, new object[] { new { seatId = "opponent", posture = "siege", declared = true, acting = true }, new { seatId = "human", posture = "overland", declared = false, acting = true } }));

        RecordingCharts charts = Open(builder, folder).Charts;

        Assert.Equal([1], charts.TurnsWithoutPostures);
        Assert.Equal(new PostureEntry(Human, 1, Posture.Overland, false, true), Assert.Single(charts.Relations.Postures));
    }

    /// <summary>Agreements, versions, decisions and attacks are rebuilt.</summary>
    /// <remarks>
    /// <para>Purpose: The agreement strip's data.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One agreement with two versions, a decision, and an attack on its counterpart.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AgreementsVersionsDecisionsAndAttacksAreRebuilt()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Base();
        Event(builder, "agreement_recorded", 1, Agreement(7, "proposed", 5));
        Event(builder, "agreement_recorded", 2, Agreement(7, "active", 6));
        Event(builder, "agreement_decision", 2, new { agreementId = 7, decision = "break", reason = Marker });
        Event(builder, "losses_attributed", 2, new { source = "strategicTurn", byOwner = new Dictionary<string, object> { ["opponent2"] = new { ranged = Units(2), melee = Units(1) } } });

        RelationsHistory relations = Open(builder, folder).Charts.Relations;

        AgreementEntry entry = Assert.Single(relations.Agreements);
        Assert.Equal((7, Opponent, Opponent2, AgreementKind.NonAggression, 1), (entry.Id, entry.Seat, entry.Counterpart, entry.Kind, entry.StartTurn));
        Assert.Equal([(1, AgreementStatus.Proposed, 5), (2, AgreementStatus.Active, 6)], relations.Versions.Select(version => (version.TurnNumber, version.Status, version.EndTurn)));
        Assert.Equal(new AgreementVerdict(7, 2, AgreementDecision.Break, string.Empty), Assert.Single(relations.Verdicts));
        Assert.Equal(new AgreementAttack(7, 2, 2), Assert.Single(relations.Attacks));
    }

    /// <summary>Terms and reasons are not kept.</summary>
    /// <remarks>
    /// <para>Purpose: A recording's agreement text is a person's own data. The marker is written into the terms, the reason and the decision's reason, and must be nowhere in the result.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The marker is not in the serialized charts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TermsAndReasonsAreNotKept()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Base();
        Event(builder, "agreement_recorded", 1, Agreement(7, "active", 6));
        Event(builder, "agreement_decision", 2, new { agreementId = 7, decision = "keep", reason = Marker });

        RecordingCharts charts = Open(builder, folder).Charts;
        string kept = JsonSerializer.Serialize(charts.Relations) + JsonSerializer.Serialize(charts.Statistics) + string.Join(',', charts.TurnsWithoutPostures);

        Assert.NotEmpty(charts.Relations.Versions);
        Assert.DoesNotContain(Marker, kept, StringComparison.Ordinal);
        Assert.DoesNotContain("SECRET-DISPLAY-TEXT", kept, StringComparison.Ordinal);
    }

    /// <summary>A recording whose chart rows are all damaged still opens.</summary>
    /// <remarks>
    /// <para>Purpose: No chart row refuses a recording.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Empty charts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordingWhoseChartRowsAreAllDamagedStillOpens()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Base();
        builder.AddRow("side_statistics", "strategic", 2, "public", new byte[] { 1, 2, 3 });
        builder.AddRow("agreement_recorded", "strategic", 2, "public", RecordingBuilder.Pack(new { agreementId = "not a number" }));
        builder.AddRow("losses_attributed", "strategic", 2, "public", RecordingBuilder.Pack("text"));

        MatchRecording recording = Open(builder, folder);

        Assert.Equal(2, recording.Turns.Length);
        Assert.Equal(0, recording.Charts.Statistics.Count + recording.Charts.Relations.Count);
    }

    /// <summary>A damaged row is skipped and the others are read.</summary>
    /// <remarks>
    /// <para>Purpose: One bad row must not empty the charts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The good turn's statistics are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADamagedRowIsSkippedAndTheOthersAreRead()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Base();
        builder.AddRow("side_statistics", "strategic", 1, "public", new byte[] { 9, 9 });
        Event(builder, "side_statistics", 2, Statistics(2, 10, Array.Empty<object>()));

        RecordingCharts charts = Open(builder, folder).Charts;

        Assert.Equal([2], charts.Statistics.Sides.Select(row => row.TurnNumber).Distinct());
    }

    /// <summary>A tactical row is left out.</summary>
    /// <remarks>
    /// <para>Purpose: Only the strategic scope is read, as the reference does.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No statistics.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATacticalRowIsLeftOut()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder builder = Base();
        builder.AddRow("side_statistics", "tactical", 2, "public", RecordingBuilder.Pack(Statistics(2, 10, Array.Empty<object>())));

        Assert.Empty(Open(builder, folder).Charts.Statistics.Sides);
    }
}
