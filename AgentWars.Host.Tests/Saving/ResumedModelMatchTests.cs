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
    /// <summary>Gives every seat credits, so that a led seat can hire.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with an empty treasury cannot raise a mercenary, and the replies of <see cref="ModelReplies"/> only hire when the prompt shows credits.</para>
    /// <para>When to use: As the opening change of a run, before any other.</para>
    /// <para>Expected outcome: 1,000 credits for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opening">The opening state.</param>
    private static AgentWars.Core.State.MatchState Funded(AgentWars.Core.State.MatchState opening) =>
        opening with { Seats = [.. opening.Seats.Select(seat => seat with { Credits = 1000 })] };

    /// <summary>A human and two led seats play three turns with messages on, and the match is loaded from every stored state.</summary>
    /// <remarks>
    /// <para>Purpose: The core of the model-led load: the talk round and the consultations of every turn are asked again from the log only where the file does not hold them. The led seats move, give standing orders, queue, hire, write memory, set callbacks, call a tool, answer unreadably once and fail once, and offer and accept an agreement.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first run did every one of those things, and no loaded run differs or asks for anything that is not logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelLedMatchResumesWithItsLoggedReplies()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(ModelReplies.Answer(request)));
        HashSet<int> led = [2, 3];
        var script = new RunScript(maps.Map, "HAA", 3) { Prepare = Funded, Models = new ModelPlay(calls, led, ConsultMode.EveryTurn, true) };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        Assert.Empty(ModelRunFacts.Missing(run, led));
        IReadOnlyList<string> problems = await run.ResumeAllAsync(run.StoredStates(), TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>A match that consults its seats only when something happens is loaded from every stored state where its facts are kept.</summary>
    /// <remarks>
    /// <para>Purpose: In this mode what decides a consultation is part of the state, so a load must keep it: a seat that was not consulted on a turn must not be asked after the load, and one that was due must be. The replies give every unit a standing order, and one seat moves by hand, so a seat that marched is not idle and the mode can skip it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first run skipped at least one led seat on a turn after the first and consulted at least one other. No load, also not on a turn where a seat was skipped, differs or asks for a request that is not logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEventsOnlyMatchResumesWithItsLoggedReplies()
    {
        (ResumedRun recorded, HashSet<int> led) = await EventsRunAsync();
        using ResumedRun run = recorded;

        Assert.Empty(ModelRunFacts.Missing(run, led, faults: false, talks: false, builds: false, moves: false));
        IReadOnlyList<(int Seat, int Turn, bool Asked)> turns = ModelRunFacts.Consultations(run, led, 4);
        Assert.Contains(turns, turn => !turn.Asked);
        Assert.Contains(turns, turn => turn.Asked);

        // The facts of the last turn are in the file, so a load on a turn where a seat was skipped skips it too, and every stored state loads with the questions that the log holds.
        IReadOnlyList<string> problems = await run.ResumeAllAsync(run.StoredStates(), TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Plays the match that consults its seats only for events.</summary>
    /// <remarks>
    /// <para>Purpose: The tests of this mode share one run.</para>
    /// <para>When to use: By the events-only tests.</para>
    /// <para>Expected outcome: The run, and its led seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task<(ResumedRun Run, HashSet<int> Led)> EventsRunAsync()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(ModelReplies.Answer(request, ModelReplies.WorldPlay.StandingOrders, faults: false, builds: false, marcher: "a1")));
        HashSet<int> led = [2, 3];
        var script = new RunScript(maps.Map, "HAA", 4) { Prepare = Funded, Models = new ModelPlay(calls, led, ConsultMode.Events, false, ["planning", "memory", "production"]), Battles = new PlayerOptions(false, Passive: true) };
        return (await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken), led);
    }

    /// <summary>A file that a loaded run wrote loads again on the same turn, where a seat was skipped.</summary>
    /// <remarks>
    /// <para>Purpose: The loaded session writes the facts again, so a second load still skips the same seat.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first run skipped a seat, and neither load differs from it or asks for a request that is not logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoLoadsInARowSkipTheSameSeat()
    {
        (ResumedRun run, HashSet<int> led) = await EventsRunAsync();
        using ResumedRun owned = run;
        HashSet<int> skippedTurns = [.. ModelRunFacts.Consultations(run, led, 4).Where(turn => !turn.Asked).Select(turn => turn.Turn)];
        int first = run.StoredStates().First(point => skippedTurns.Contains(run.Operations[point].State.TurnNumber) && run.Operations[point].State.ConsultBasis is not null);
        int turn = run.Operations[first].State.TurnNumber;

        ResumeOutcome outcome = await run.ResumeTwiceAsync(first, state => state.TurnNumber == turn && state.ConsultBasis is not null, TestContext.Current.CancellationToken);

        Assert.True(outcome.Differences.Count == 0, string.Join("\n", outcome.Differences));
    }

    /// <summary>The state where a run stopped at its turn limit loads and plays on.</summary>
    /// <remarks>
    /// <para>Purpose: A run that the console's turn limit stopped keeps the open state of the next turn, with the facts of the turn that ended.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The last write holds the facts of both led seats for the open turn. Its load is not compared, because the first run never played that turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARunStoppedByItsTurnLimitKeepsTheFacts()
    {
        (ResumedRun run, _) = await EventsRunAsync();
        using ResumedRun owned = run;
        int last = run.Operations.Count - 1;

        Assert.Equal(run.Script.TurnLimit + 1, run.Operations[last].State.TurnNumber);
        Assert.Equal(run.Script.TurnLimit + 1, run.Operations[last].State.ConsultBasis?.Turn);
        Assert.Equal([2, 3], run.Operations[last].State.ConsultBasis!.Seats.Select(entry => entry.Seat.Number));
    }

    /// <summary>A human writes a message draft while the led seats plan, and the match is loaded from every stored state.</summary>
    /// <remarks>
    /// <para>Purpose: The file keeps the draft, so a load lets the led seats plan from a state that holds it, while the first run asked before it was written. An AI prompt could therefore differ from the logged one by design, so only the final state is compared here, and the exchanges are not.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The draft was written, and no loaded run ends in a state other than the first run's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADraftWrittenDuringPlanningResumes()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(ModelReplies.Answer(request)));
        var script = new RunScript(maps.Map, "HAA", 3)
        {
            Prepare = Funded,
            Models = new ModelPlay(calls, new HashSet<int> { 2, 3 }, ConsultMode.EveryTurn, true),
            Battles = new PlayerOptions(false, null, "Marker word of a draft.", new SeatId(2)),
        };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        Assert.Contains(run.Operations, operation => operation.State.Diplomacy.Drafts.Any(draft => draft.Text.Contains("Marker word", StringComparison.Ordinal)));
        List<string> differences = [];
        foreach (int point in run.StoredStates())
        {
            ResumeOutcome outcome = await run.ResumeAsync(point, TestContext.Current.CancellationToken);
            differences.AddRange(outcome.Differences.Where(difference => difference.StartsWith("State:", StringComparison.Ordinal)).Select(difference => $"After write {point.ToString(System.Globalization.CultureInfo.InvariantCulture)}: {difference}"));
        }

        Assert.True(differences.Count == 0, string.Join("\n", differences));
    }

    /// <summary>A human writes a draft only after both led seats have their orders in, and the match is loaded from every stored state.</summary>
    /// <remarks>
    /// <para>Purpose: Forces the order that a slow player makes by chance: what the led seats consulted and drew reaches the file in a write that holds the planning copy of the turn, before the human's first edit. A load from there asks the talks and the consultations of that turn again.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every load asks for the same requests as the first run, in every run and not only by chance, and ends like it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADraftWrittenAfterTheLedSeatsPlannedResumes()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(ModelReplies.Answer(request)));
        var script = new RunScript(maps.Map, "HAA", 3)
        {
            Prepare = Funded,
            Models = new ModelPlay(calls, new HashSet<int> { 2, 3 }, ConsultMode.EveryTurn, true),
            Battles = new PlayerOptions(false, null, "Marker word of a draft.", new SeatId(2), AfterTheAi: true),
        };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        Assert.Contains(run.Operations, operation => operation.State.Diplomacy.Drafts.Any(draft => draft.Text.Contains("Marker word", StringComparison.Ordinal)));
        List<string> differences = [];
        foreach (int point in run.StoredStates())
        {
            ResumeOutcome outcome = await run.ResumeAsync(point, TestContext.Current.CancellationToken);
            differences.AddRange(outcome.Differences.Select(difference => $"After write {point.ToString(System.Globalization.CultureInfo.InvariantCulture)}: {difference}"));
        }

        Assert.True(differences.Count == 0, string.Join("\n", differences));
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
    /// <para>Purpose: The consultations of the turn and of each beat are asked again from the log only for the open turn or beat: a load at a later beat must not ask for the turn again. The led seats move and fire in the battle, call a tool, answer unreadably once and fail once.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first run logged exchanges of a battle. Every fourth stored state is loaded, the first one of the battle and the last included, to keep the test short. Every one of them asks the same questions as the first run, also at a beat where the first run left a party alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelLedBattleResumesWithItsLoggedReplies()
    {
        (ResumedRun run, IReadOnlyList<int> whole, IReadOnlyList<(int Point, int Seat)> skipped) = await BattleRunAsync(ConsultMode.EveryTurn, ModelReplies.WorldPlay.Idle);
        using ResumedRun owned = run;
        Assert.NotEmpty(skipped);

        IReadOnlyList<string> problems = await run.ResumeAllAsync(whole, TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>The same battle match, with a turn that opens with it, is loaded from its stored states when the seats are consulted only for events.</summary>
    /// <remarks>
    /// <para>Purpose: The turn opens with a battle, so the file keeps the plans and the facts together, and the turn after the battle is asked from the facts.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No loaded run differs from the first run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABattleOpeningTheTurnResumesWhenSeatsAreConsultedForEvents()
    {
        (ResumedRun run, IReadOnlyList<int> whole, _) = await BattleRunAsync(ConsultMode.Events, ModelReplies.WorldPlay.StandingOrders);
        using ResumedRun owned = run;

        IReadOnlyList<string> problems = await run.ResumeAllAsync(whole, TestContext.Current.CancellationToken);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Plays the battle match and lists its load points and the beats where the first run left a party alone.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the test's own checks beside the run.</para>
    /// <para>When to use: By the battle test.</para>
    /// <para>Expected outcome: The run, the points to load, and the points where a party was skipped, with the party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task<(ResumedRun Run, IReadOnlyList<int> Whole, IReadOnlyList<(int Point, int Seat)> Skipped)> BattleRunAsync(ConsultMode mode, ModelReplies.WorldPlay world)
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(ModelReplies.Answer(request, world)));
        HashSet<int> led = [1, 2];
        var script = new RunScript(maps.Map, "AAA", 2)
        {
            Prepare = opening => Sessions.Battles.BattleScenes.Contested(maps.Map, Funded(opening), new BattleSettings(AiOnlyBattles.Balanced, 20, HumanBattles.Off), 1, 2),
            Models = new ModelPlay(calls, led, mode, true),
        };
        ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);

        Assert.Contains(run.Operations, operation => operation.Step?.Records.Any(record => record.Payload is ConsultationExchangeFacts { Place.Battle: not null }) == true);
        Assert.Empty(ModelRunFacts.Missing(run, led, world: false));
        IReadOnlyList<int> stored = run.StoredStates();
        int[] points = [.. stored.Where((point, index) => index % 4 == 0 || run.Operations[point].State.Battle is { Beat: 1 }), stored[^1]];
        List<int> whole = [];
        List<(int Point, int Seat)> skipped = [];
        foreach (int point in points)
        {
            if (run.Operations[point].State.Battle is not { } open)
            {
                whole.Add(point);
                continue;
            }

            HashSet<int> asked = [.. run.Operations.Where(operation => operation.Step is not null).SelectMany(operation => operation.Step!.Records)
                .Where(record => record is { Seat: not null, Payload: ConsultationExchangeFacts { Place.Battle: not null } facts } && facts.Place.Battle == open.Id && facts.Place.Beat == open.Beat)
                .Select(record => record.Seat!.Value.Number)];
            int[] left = [.. led.Where(seat => !asked.Contains(seat))];
            if (left.Length == 0)
            {
                whole.Add(point);
            }
            else
            {
                skipped.AddRange(left.Select(seat => (point, seat)));
                whole.Add(point);
            }
        }

        return (run, whole, skipped);
    }

}
