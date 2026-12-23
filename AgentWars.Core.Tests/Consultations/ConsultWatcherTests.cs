using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Checks what a watcher hears from a consultation.</summary>
/// <remarks>
/// <para>Purpose: The host shows each commander its cost, its tool uses and an activity log, all taken from what the consultation reports.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Lines hold counts and fixed sentences, costs arrive for every answered call, and no line holds a key or text of a reply.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultWatcherTests
{
    /// <summary>The reply of a model that holds the line and gives no orders.</summary>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>A made-up key that no line may ever show.</summary>
    private const string Key = "test-key-not-real";

    /// <summary>The model of the seat that the tests consult, with the made-up key.</summary>
    private static readonly SeatModel Model = new(new ApiKey(Key), "test/model", null, ProviderSort.Throughput);

    /// <summary>Runs one consultation with a watcher.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every test here.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The result, and the watcher has heard the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">The scripted answers.</param>
    /// <param name="watcher">The watcher.</param>
    /// <param name="facts">What is known of the model.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    private static async Task<ConsultResult> RunAsync(Func<int, ChatRequest, ChatResult> reply, RecordingConsultWatcher watcher, ModelFacts? facts = null, CancellationToken cancellationToken = default)
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, start, seat, true), seat);
        var calls = new ScriptedModelCalls(facts ?? new ModelFacts(RequestProfile.Baseline, false, false), reply);
        return await new Consultation(calls, null, new Random(1), watcher).RunAsync(workspace, Model, new ConsultSettings(), cancellationToken);
    }

    /// <summary>Makes an answer with a cost.</summary>
    /// <remarks>
    /// <para>Purpose: A completion that carries a usage.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A text answer that cost the given amount.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The text.</param>
    /// <param name="cost">The cost.</param>
    private static ChatResult Costing(string content, double cost) =>
        ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true, Usage = new ChatUsage(cost, 100, 20, null, null) });

    /// <summary>Makes a tool answer with a cost.</summary>
    /// <remarks>
    /// <para>Purpose: A completion that asks for a tool.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An answer that asks for the tool and cost the given amount.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The call number, for its id.</param>
    /// <param name="cost">The cost.</param>
    private static ChatResult ToolCosting(int index, double cost) =>
        ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall($"call_{index}", "check_distance", """{"from":"CJ","to":"CK"}""")], HasMessage = true, Usage = new ChatUsage(cost, 50, 10, null, null) });

    /// <summary>A finished consultation writes the planning line and reports the cost of its call.</summary>
    /// <remarks>
    /// <para>Purpose: The activity log says how long planning took and what it ordered.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One ordinary line that starts with the reference words, and one cost of 0.25.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinishedPlanWritesItsSummaryAndReportsItsCost()
    {
        var watcher = new RecordingConsultWatcher();

        ConsultResult result = await RunAsync((_, _) => Costing(Orders, 0.25), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal([0.25], watcher.Costs.ToArray());
        (string line, bool isError) = Assert.Single(watcher.Lines);
        Assert.False(isError);
        Assert.StartsWith("AI planning complete in ", line, StringComparison.Ordinal);
        Assert.Contains(" ms: 0 movement, 0 ranged, 0 air strike(s), 0 ferry, 0 missile launch(es); session tokens in/out 100/20.", line, StringComparison.Ordinal);
    }

    /// <summary>Each tool that ran is reported with its group.</summary>
    /// <remarks>
    /// <para>Purpose: The Commander tab shows the tool uses by group.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three uses of the planning group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ToolUsesAreCountedByGroup()
    {
        var watcher = new RecordingConsultWatcher();

        await RunAsync((index, _) => index < 3 ? ToolCosting(index, 0.01) : Costing(Orders, 0.02), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(["planning", "planning", "planning"], watcher.Tools.Where(group => group != "precomputation").ToArray());
        Assert.Equal(4, watcher.Costs.Count);
    }

    /// <summary>An answer with a subscription counts it as uses of the events group, and a briefing counts its assessments.</summary>
    /// <remarks>
    /// <para>Purpose: The Commander tab shows the Events and Precomputation counts, which the reference sets from the applied answer and from the briefing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One events use in the result and in the watcher, and a precomputation count that is not 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AppliedSubscriptionsAreCountedAsEventsUses()
    {
        var watcher = new RecordingConsultWatcher();
        const string reply = """{"strategy":"Hold.","propaganda":"","orders":[],"callbacks":["turns(3)"]}""";

        ConsultResult result = await RunAsync((_, _) => Costing(reply, 0.02), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(1, result.ToolCounts[Consultation.EventsGroup]);
        Assert.Equal(["events"], watcher.Tools.Where(group => group == "events").ToArray());
        Assert.True(result.ToolCounts["precomputation"] > 0);
    }

    /// <summary>The precomputation count is reported once, live, and equals the count that the result keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The Commander tab adds up what the watcher reports and the log stores what the result holds, so each must see the number once and the two must agree.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The watcher heard precomputation as many times as the result counts it, and events as often as the result counts it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheWatcherAndTheResultHoldTheSameCounts()
    {
        var watcher = new RecordingConsultWatcher();
        const string reply = """{"strategy":"Hold.","propaganda":"","orders":[],"callbacks":["turns(3)"]}""";

        ConsultResult result = await RunAsync((_, _) => Costing(reply, 0.02), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.ToolCounts["precomputation"] > 0);
        Assert.Equal(result.ToolCounts["precomputation"], watcher.Tools.Count(group => group == "precomputation"));
        Assert.Equal(result.ToolCounts["events"], watcher.Tools.Count(group => group == "events"));
    }

    /// <summary>A failed consultation keeps the precomputation count and has no events count, as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sets the precomputation count before it asks and the events count only when it applies an answer.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A failed call and a reply that cannot be read both end Failed, with the precomputation count and no events count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedConsultationKeepsPrecomputationAndHasNoEvents()
    {
        var failedCall = new RecordingConsultWatcher();
        ConsultResult byCall = await RunAsync((_, _) => ChatResult.Failure("API error", 500), failedCall, cancellationToken: TestContext.Current.CancellationToken);
        var unreadable = new RecordingConsultWatcher();
        ConsultResult byReply = await RunAsync((_, _) => Costing("this is not a plan", 0.01), unreadable, cancellationToken: TestContext.Current.CancellationToken);

        foreach (ConsultResult result in new[] { byCall, byReply })
        {
            Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
            Assert.True(result.ToolCounts["precomputation"] > 0);
            Assert.Equal(0, result.ToolCounts.GetValueOrDefault(Consultation.EventsGroup));
        }

        Assert.DoesNotContain("events", failedCall.Tools);
        Assert.DoesNotContain("events", unreadable.Tools);
    }

    /// <summary>A cancelled consultation keeps the precomputation count and has no events count, as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: The reference settles a cancelled consultation with the counts it had.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The result is Cancelled, holds the precomputation count and counts no events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledConsultationKeepsPrecomputationAndHasNoEvents()
    {
        using var cancel = new CancellationTokenSource();
        var watcher = new RecordingConsultWatcher();

        ConsultResult result = await RunAsync((index, _) =>
        {
            if (index == 1)
            {
                cancel.Cancel();
            }

            return ToolCosting(index, 0.05);
        }, watcher, cancellationToken: cancel.Token);

        Assert.Equal(ConsultOutcomeKind.Cancelled, result.Kind);
        Assert.True(result.ToolCounts["precomputation"] > 0);
        Assert.Equal(0, result.ToolCounts.GetValueOrDefault(Consultation.EventsGroup));
    }

    /// <summary>The cost of calls that were answered before a cancel is kept.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation that is cancelled later has still cost money.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first answer is reported and the consultation ends as cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledConsultationStillReportsTheCostsSoFar()
    {
        var watcher = new RecordingConsultWatcher();
        using var cancel = new CancellationTokenSource();

        ConsultResult result = await RunAsync((index, _) =>
        {
            if (index == 1)
            {
                cancel.Cancel();
            }

            return ToolCosting(index, 0.05);
        }, watcher, cancellationToken: cancel.Token);

        Assert.Equal(ConsultOutcomeKind.Cancelled, result.Kind);
        Assert.Equal(0.05, watcher.Costs.First());
        Assert.DoesNotContain(watcher.Lines, entry => entry.Line.StartsWith("AI planning complete", StringComparison.Ordinal));
    }

    /// <summary>A failure writes its reason as an error line, and the key is taken out of it.</summary>
    /// <remarks>
    /// <para>Purpose: Error lines stay in the log, and no line holds a key.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The line is an error and does not hold the key text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedCallWritesAnErrorLineWithoutTheKey()
    {
        var watcher = new RecordingConsultWatcher();

        ConsultResult result = await RunAsync((_, _) => ChatResult.Failure($"API error: the key {Key} was refused", 401), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.All(watcher.Lines, entry => Assert.DoesNotContain(Key, entry.Line, StringComparison.Ordinal));
        Assert.Contains(watcher.Lines, entry => entry.IsError && entry.Line.StartsWith("API error: the key", StringComparison.Ordinal));
    }

    /// <summary>Reaching the tool-round limit writes the reference line before the final call.</summary>
    /// <remarks>
    /// <para>Purpose: The log explains the extra call that withholds the tools.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ordinary line with the limit of 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheToolRoundLimitWritesItsLine()
    {
        var watcher = new RecordingConsultWatcher();

        await RunAsync((index, _) => index < 20 ? ToolCosting(index, 0.001) : Costing(Orders, 0.001), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains(watcher.Lines, entry => !entry.IsError && entry.Line == "Tool-round limit (20) reached; asking once for final orders with tools withheld.");
    }

    /// <summary>A model that still asks for a tool after the limit writes the error line.</summary>
    /// <remarks>
    /// <para>Purpose: The log says why there are no orders.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error line with the reference sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AToolAfterTheLimitWritesAnErrorLine()
    {
        var watcher = new RecordingConsultWatcher();

        await RunAsync((index, _) => ToolCosting(index, 0.001), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains(watcher.Lines, entry => entry.IsError && entry.Line == "Model asked for a tool after the tool-round limit; no orders this period.");
    }

    /// <summary>A model without tool support is noted once in its consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The log says that planning goes without tools.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ordinary line with the reference sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelWithoutToolsWritesItsLine()
    {
        var watcher = new RecordingConsultWatcher();
        var facts = new ModelFacts(RequestProfile.Baseline with { ToolCalling = false }, false, false);

        await RunAsync((_, _) => Costing(Orders, 0.01), watcher, facts, TestContext.Current.CancellationToken);

        Assert.Contains(watcher.Lines, entry => !entry.IsError && entry.Line == Consultation.NoToolsText);
    }

    /// <summary>The text of a reply is in no line.</summary>
    /// <remarks>
    /// <para>Purpose: A line may hold a count or a fixed sentence, never what a commander wrote.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An unreadable reply with a marker text leaves the marker out of every line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoLineHoldsTheTextOfAReply()
    {
        var watcher = new RecordingConsultWatcher();

        await RunAsync((_, _) => Costing("MARKER-REPLY-TEXT { not orders", 0.01), watcher, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotEmpty(watcher.Lines);
        Assert.All(watcher.Lines, entry => Assert.DoesNotContain("MARKER-REPLY-TEXT", entry.Line, StringComparison.Ordinal));
    }

    /// <summary>The cost of a talk call reaches the watcher through the model commander.</summary>
    /// <remarks>
    /// <para>Purpose: The Commander tab adds the cost of the talk to the seat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The cost of the talk call is heard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelCommanderReportsTheCostsOfItsTalk()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        var watcher = new RecordingConsultWatcher();
        var calls = new ScriptedModelCalls(new ModelFacts(RequestProfile.Baseline, false, false), (_, _) => Costing("""{"messages":[],"stances":[]}""", 0.07));
        var commander = new ModelCommander(calls, Model, new ConsultSettings { Messages = true }, null, watcher);

        await commander.TalkAsync(map, start, seat, TestContext.Current.CancellationToken);

        Assert.Equal([0.07], watcher.Costs.ToArray());
    }

    /// <summary>A talk that failed is noted with a fixed sentence.</summary>
    /// <remarks>
    /// <para>Purpose: A paid call that came to nothing shows in the log, without the text of any reply.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error line that names no key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedTalkWritesAnErrorLine()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        var watcher = new RecordingConsultWatcher();
        var calls = new ScriptedModelCalls(new ModelFacts(RequestProfile.Baseline, false, false), (_, _) => ChatResult.Failure($"API error: the key {Key} was refused", 401));
        var commander = new ModelCommander(calls, Model, new ConsultSettings { Messages = true }, null, watcher);

        await commander.TalkAsync(map, start, seat, TestContext.Current.CancellationToken);

        Assert.Contains(watcher.Lines, entry => entry.IsError && entry.Line.StartsWith("Talk ", StringComparison.Ordinal));
        Assert.All(watcher.Lines, entry => Assert.DoesNotContain(Key, entry.Line, StringComparison.Ordinal));
    }

    /// <summary>A talk that was cancelled is noted.</summary>
    /// <remarks>
    /// <para>Purpose: The log says that the commander was stopped.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error line that says the talk was stopped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledTalkWritesItsLine()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        var watcher = new RecordingConsultWatcher();
        var calls = new ScriptedModelCalls(new ModelFacts(RequestProfile.Baseline, false, false), (_, _) => Costing("""{"messages":[],"stances":[]}""", 0.01));
        var commander = new ModelCommander(calls, Model, new ConsultSettings { Messages = true }, null, watcher);
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();

        await commander.TalkAsync(map, start, seat, cancel.Token);

        Assert.Contains(watcher.Lines, entry => entry.Line == "Talk was stopped; no messages this turn.");
    }
}
