using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Clocks;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the agreements, stances and postures that every human client receives.</summary>
/// <remarks>
/// <para>Purpose: Checks that every human client has each record, that a change is sent alone, that a late or renewed connection ends with the same store as one that was there from the start, and that parts stay small.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RelationsFeedTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes a history of postures.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the feed records to send without playing turns.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: One posture of seat 3 for each turn from 1 to the count, and one agreement with a version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">How many postures.</param>
    private static RelationsHistory History(int turns) => new RelationsHistory
    {
        Agreements = [new AgreementEntry(1, new SeatId(3), new SeatId(4), AgreementKind.NonAggression, 1)],
        Versions = [new AgreementVersion(1, 1, AgreementStatus.Active, 7, new AgreementIntention(AgreementIntent.Keep, "Quiet.")) { Terms = "No strikes." }],
        Postures = [.. Enumerable.Range(1, turns).Select(turn => new PostureEntry(new SeatId(3), turn, Posture.Overland, true, false))],
    }.Sorted();

    /// <summary>Seeds a match with a history.</summary>
    /// <remarks>
    /// <para>Purpose: The prepare step of the harness.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A state whose history is the one given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="history">The history.</param>
    private static Func<MatchState, MatchState> Seeded(RelationsHistory history) => state => state with { Relations = history };

    /// <summary>Waits until the host has answered everything sent so far.</summary>
    /// <remarks>
    /// <para>Purpose: A rejected claim sends no view, so every message before it has arrived.</para>
    /// <para>When to use: Before reading what a client received.</para>
    /// <para>Expected outcome: The client has everything the host sent before the barrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Lists the relation updates a client has had.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what the relations feed sent.</para>
    /// <para>When to use: After a barrier.</para>
    /// <para>Expected outcome: The updates in the order sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static RelationsUpdate[] Updates(TestClient client) => [.. client.Received.OfType<RelationsUpdate>()];

    /// <summary>Builds a client's store from its updates, as a client does.</summary>
    /// <remarks>
    /// <para>Purpose: Compares what two clients end with.</para>
    /// <para>When to use: After a barrier.</para>
    /// <para>Expected outcome: The history that the updates make, a restart emptying it first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static RelationsHistory Store(TestClient client) =>
        Updates(client).Aggregate(RelationsHistory.Empty, (store, update) => (update.IsRestart ? RelationsHistory.Empty : store).Merge(update.Records()));

    /// <summary>The first flush sends the whole history.</summary>
    /// <remarks>
    /// <para>Purpose: Every human reads every record, whether its player is in, out or only watches.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both humans have the same records in one restart part, and a bystander has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryHumanGetsTheWholeHistoryOnceAndAClientWithNoRoleGetsNothing()
    {
        RelationsHistory history = History(3);
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, prepare: Seeded(history));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient bystander = await harness.ConnectClientAsync();
        await BarrierAsync(first);
        await BarrierAsync(second);
        await BarrierAsync(bystander);

        RelationsUpdate one = Assert.Single(Updates(first));
        Assert.True(one.IsRestart);
        Assert.Equal(history.Postures, one.Postures);
        Assert.Equal(history.Versions, one.Versions);
        Assert.Equal(one.Postures, Assert.Single(Updates(second)).Postures);
        Assert.Empty(Updates(bystander));
    }

    /// <summary>A record is added while a client is connected.</summary>
    /// <remarks>
    /// <para>Purpose: A client gets only what is new, and nothing when nothing changed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One update with the new posture and no restart. A flush with no change sends nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OnlyWhatChangedIsSentAfterwards()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, prepare: Seeded(History(2)));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(first);
        harness.Match.ChangeOptions(state => state with { Relations = state.Relations.Put(new PostureEntry(new SeatId(3), 3, Posture.Maritime, true, true)) });

        TestClient joiner = await harness.ConnectSeatedClientAsync(2);
        await joiner.WaitForViewAsync(_ => true);
        await BarrierAsync(joiner);
        await BarrierAsync(first);
        await BarrierAsync(first);

        RelationsUpdate[] one = Updates(first);
        Assert.Equal([true, false], one.Select(update => update.IsRestart));
        Assert.Equal([3], one[1].Postures.Select(entry => entry.TurnNumber));
        Assert.Empty(one[1].Versions);
        Assert.Equal(Store(first).Postures, Store(joiner).Postures);
    }

    /// <summary>A client that was there from the start, one that comes late and one that leaves and returns.</summary>
    /// <remarks>
    /// <para>Purpose: The same history, whenever a client connects.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: All three stores hold the same records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALateOrRenewedConnectionEndsWithTheSameStore()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, prepare: Seeded(History(2)));
        TestClient early = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(early);

        // The test changes the state from its own thread, so it waits until the session has taken every commander's plan.
        // The views may have arrived before the barrier read them, so the wait looks at everything that was received and not only at what is still unread.
        await ClockTestKit.ReceivedAsync<SeatViewUpdate>(early, update => SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready && SessionTestHarness.PhaseOf(update, 4) == SeatPhase.Ready);
        harness.Match.ChangeOptions(state => state with { Relations = state.Relations.Put(new PostureEntry(new SeatId(3), 3, Posture.Blitz, true, false)).Put(new AgreementAttack(1, 3, 2)) });
        TestClient late = await harness.ConnectSeatedClientAsync(2);
        await late.WaitForViewAsync(_ => true);
        await early.DisposeAsync();
        TestClient again = await harness.ConnectSeatedClientAsync(1);
        await again.WaitForViewAsync(_ => true);
        await BarrierAsync(late);
        await BarrierAsync(again);

        Assert.Equal(Store(late).Postures, Store(again).Postures);
        Assert.Equal(Store(late).Attacks, Store(again).Attacks);
        Assert.Equal(3, Store(again).Postures.Length);
        Assert.True(Updates(again)[0].IsRestart);
    }

    /// <summary>A history of 450 records.</summary>
    /// <remarks>
    /// <para>Purpose: A socket line is limited to a megabyte.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Parts of 200, 200 and 52 records, the first a restart, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task PartsHoldAtMostTwoHundredRecords()
    {
        RelationsHistory history = History(450);
        await using var harness = new SessionTestHarness(maps.Map, "HHAA", turnLimit: 3, prepare: Seeded(history));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await BarrierAsync(client);

        RelationsUpdate[] parts = Updates(client);
        Assert.Equal([200, 200, 52], parts.Select(part => part.Records().Count));
        Assert.Equal([true, false, false], parts.Select(part => part.IsRestart));
        Assert.Equal(history.Count, Store(client).Count);
    }

    /// <summary>Players who are out or only watch.</summary>
    /// <remarks>
    /// <para>Purpose: The rule is the same for every human client.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A knocked-out human who observes and the observer of an all-AI match both have the records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanAndAnObserverGetTheHistoryToo()
    {
        RelationsHistory history = History(2);
        Func<MatchState, MatchState> fallen = state => KnockoutConsequences.Apply(state.WithSeat(new SeatId(1), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(1));
        await using (var humans = new SessionTestHarness(maps.Map, "HAAA", turnLimit: 3, waitsForObserver: true, prepare: state => Seeded(history)(fallen(state))))
        {
            TestClient out1 = await humans.ConnectSeatedClientAsync(1);
            await out1.SendAsync(new ObserveRequest(null));
            await out1.WaitForAsync<ObserverViewUpdate>(_ => true);
            await BarrierAsync(out1);
            Assert.Equal(history.Postures, Store(out1).Postures);
        }

        await using var allAi = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true, prepare: Seeded(history));
        TestClient watcher = await allAi.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await BarrierAsync(watcher);
        Assert.Equal(history.Postures, Store(watcher).Postures);
    }

    /// <summary>The wire form.</summary>
    /// <remarks>
    /// <para>Purpose: The update crosses a socket as JSON, with zones, enums and nested records.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The same records come back, with the kind named relations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUpdateRoundTripsThroughTheCodec()
    {
        RelationsHistory records = History(1) with
        {
            Versions = [new AgreementVersion(1, 1, AgreementStatus.Active, 7, new AgreementIntention(AgreementIntent.PlanToBreak, "A reason.")) { Terms = "Keep out.", Zone = [AgentWars.Core.Geometry.HexCell.Parse("8140fffffffffff")] }],
            Stances = [new StanceEntry(new SeatId(2), new SeatId(3), 1, Stance.Wary, 1) { Trust = 2, Threat = 3 }],
            Verdicts = [new AgreementVerdict(1, 1, AgreementDecision.Keep, "Useful.")],
            Attacks = [new AgreementAttack(1, 1, 2)],
        };
        var update = new RelationsUpdate(true) { Stances = records.Stances, Agreements = records.Agreements, Versions = records.Versions, Verdicts = records.Verdicts, Attacks = records.Attacks, Postures = records.Postures };

        string text = System.Text.Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update));
        var back = (RelationsUpdate)MessageCodec.Decode<HostMessage>(System.Text.Encoding.UTF8.GetBytes(text));

        Assert.Contains("\"kind\":\"relations\"", text, StringComparison.Ordinal);
        Assert.Equal(update.Stances, back.Stances);
        Assert.Equal(update.Verdicts, back.Verdicts);
        Assert.Equal(update.Postures, back.Postures);
        Assert.True(update.Versions[0].HasSameState(back.Versions[0]));
    }
}
