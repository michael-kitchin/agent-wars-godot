using AgentWars.Core.Battles;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Recording;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Loads a match that models lead from every saved moment, and answers it from the replies that the first run logged.</summary>
/// <remarks>
/// <para>Purpose: Proves that a loaded match asks its commanders exactly the questions that the uninterrupted match asked from that moment on, and ends in the same state.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: A replying call that never meets a request that is not in the log, and no logged exchange left over.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class ResumedModelMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The orders that a seat gives when its consultation asks for them.</summary>
    /// <remarks>
    /// <para>Purpose: A reply that holds a memory, so that the next consultation's prompt differs from this one.</para>
    /// <para>When to use: By <see cref="Reply"/>.</para>
    /// <para>Expected outcome: A valid reply with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>Answers a request by what it asks for, and not by when it comes.</summary>
    /// <remarks>
    /// <para>Purpose: Calls of different seats arrive in any order, so a counter would give a different reply to the same request in a loaded run.</para>
    /// <para>When to use: As the reply of the first run's <see cref="FakeModelCalls"/>.</para>
    /// <para>Expected outcome: A talk reply for a talk request, and orders for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static ChatResult Reply(ChatRequest request)
    {
        if (string.Equals(request.Label, "requestTalk", StringComparison.Ordinal))
        {
            return FakeModelCalls.Text("""{"messages":[],"stances":[]}""");
        }

        // The same prompt always gets the same answer, so a loaded run is answered as the first run was. One in five orders requests fails, and one in five is unreadable and asks for a repair.
        int bucket = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(ReplayedModelCalls.Text(request)))[0] % 5;
        return bucket switch
        {
            0 => ChatResult.Failure("The provider is busy.", 503),
            1 when !string.Equals(request.Label, "requestOrders repair", StringComparison.Ordinal) => FakeModelCalls.Text("This is not the reply that was asked for."),
            _ => FakeModelCalls.Text(Orders),
        };
    }

    /// <summary>A human and two led seats play three turns with messages on, and the match is loaded from every stored state.</summary>
    /// <remarks>
    /// <para>Purpose: The core of the model-led load: the talk round and the consultations of every turn are asked again from the log only where the file does not hold them.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first run logged exchanges, and no loaded run differs or asks for anything that is not logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelLedMatchResumesWithItsLoggedReplies()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(Reply(request)));
        var script = new RunScript(maps.Map, "HAA", 3) { Models = new ModelPlay(calls, new HashSet<int> { 2, 3 }, ConsultMode.EveryTurn, true) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        List<ConsultationExchangeFacts> logged = [.. run.Operations.Where(operation => operation.Step is not null).SelectMany(operation => operation.Step!.Records).Where(record => record.Payload is ConsultationExchangeFacts).Select(record => (ConsultationExchangeFacts)record.Payload)];
        Assert.NotEmpty(logged);
        Assert.Contains(logged, facts => facts.HttpStatus == 503);
        Assert.Contains(logged, facts => facts.Request.Contains("requestOrders repair", StringComparison.Ordinal));
        IReadOnlyList<string> problems = await run.ResumeAllAsync(run.StoredStates(), TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>A match that consults its seats only when something happens is loaded from every stored state.</summary>
    /// <remarks>
    /// <para>Purpose: In this mode what decides a consultation is part of the state, so a load must keep it: a seat that was not consulted on a turn must not be asked after the load, and one that was due must be.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No loaded run differs or asks for a request that is not logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEventsOnlyMatchResumesWithItsLoggedReplies()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(Reply(request)));
        var script = new RunScript(maps.Map, "HAA", 4) { Models = new ModelPlay(calls, new HashSet<int> { 2, 3 }, ConsultMode.Events, false) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        // Known gap: the replies hold no orders, so every led seat is idle and the mode consults it on every turn. A turn that is skipped is not played here, and the doc names it under the open items of criterion 4.
        Assert.Contains(run.Operations, operation => operation.Step?.Records.Any(record => record.Payload is ConsultationExchangeFacts) == true);
        IReadOnlyList<string> problems = await run.ResumeAllAsync(run.StoredStates(), TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>The replaying calls report a request that is not the logged one, and a logged exchange that nobody asked for.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the check of the loaded runs can fail: a replay that accepts anything would pass them all.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One letter changed in a request is reported with its seat, label, line and both texts, a request that is not in the log fails, and a missing request is reported at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AChangedRequestIsReported()
    {
        ChatRequest Make(string text) => new() { Label = "requestOrders final", Messages = [new System.Text.Json.Nodes.JsonObject { ["role"] = "user", ["content"] = text }] };
        var place = new ConsultPlace(3, null, 0);
        ConsultationExchangeFacts Logged(string text) => new(place, ReplayedModelCalls.Text(Make(text)), System.Text.Json.JsonSerializer.Serialize(new ChatCompletion { Content = "Hold.", HasMessage = true }, AgentWars.Core.Views.ViewJson.Options), null, 0);
        var model = new SeatModel(new ApiKey("test-key-not-real"), ModelPlay.ModelOf(new SeatId(2)), null, ProviderSort.Throughput);

        var calls = new ReplayedModelCalls([(new SeatId(2), Logged("Plan the turn.")), (new SeatId(3), Logged("Plan the other turn."))]);
        ChatResult changed = await calls.SendAsync(model, Make("Plan the turn!"), TestContext.Current.CancellationToken);
        ChatResult same = await calls.SendAsync(model, Make("Plan the turn."), TestContext.Current.CancellationToken);

        Assert.Equal("Hold.", same.Completion?.Content);
        Assert.Null(changed.Completion);
        Assert.Equal(2, calls.Problems.Count);
        Assert.Contains("Seat 2 asked for a requestOrders final that differs from", calls.Problems[0], StringComparison.Ordinal);
        Assert.Contains("Plan the turn.", calls.Problems[0], StringComparison.Ordinal);
        Assert.Contains("Plan the turn!", calls.Problems[0], StringComparison.Ordinal);
        Assert.Contains("Seat 3 was never asked for the logged requestOrders final of turn 3", calls.Problems[1], StringComparison.Ordinal);
    }

    /// <summary>Two led seats fight a battle, and the match is loaded from states before, inside and after it.</summary>
    /// <remarks>
    /// <para>Purpose: The consultations of the turn and of each beat are asked again from the log only for the open turn or beat: a load at a later beat must not ask for the turn again.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first run logged exchanges of a battle, and no loaded run differs or asks for a request that is not logged. Every fourth stored state is loaded, the first and the last of the battle included, to keep the test short.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelLedBattleResumesWithItsLoggedReplies()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(Reply(request)));
        var script = new RunScript(maps.Map, "AAA", 2)
        {
            Prepare = opening => Sessions.Battles.BattleScenes.Contested(maps.Map, opening, new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Off), 1, 2),
            Models = new ModelPlay(calls, new HashSet<int> { 1, 2 }, ConsultMode.EveryTurn, true),
        };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        Assert.Contains(run.Operations, operation => operation.Step?.Records.Any(record => record.Payload is ConsultationExchangeFacts { Place.Battle: not null }) == true);
        IReadOnlyList<int> stored = run.StoredStates();
        int[] points = [.. stored.Where((point, index) => index % 4 == 0 || run.Operations[point].State.Battle is { Beat: 1 }), stored[^1]];
        IReadOnlyList<string> problems = await run.ResumeAllAsync(points, TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
}
