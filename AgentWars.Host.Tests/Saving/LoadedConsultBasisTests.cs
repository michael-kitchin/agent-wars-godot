using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Loads a match of model-led seats with planning off, starts it, and reads what the file holds.</summary>
/// <remarks>
/// <para>Purpose: Proves that what decides whom a load asks survives the time that planning is off.</para>
/// <para>When to use: Run it after a change to the load or to the consultations.</para>
/// <para>Expected outcome: The file written after Start holds the same facts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class LoadedConsultBasisTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A made-up key for these tests only.</summary>
    private const string Key = "made-up-key-for-a-load-5521";

    private const string OrdersReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold the line.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>Says whether a request asked a model for a reply.</summary>
    private static bool IsChat(CapturedRequest request) => request.Path.EndsWith("chat/completions", StringComparison.Ordinal);

    /// <summary>Waits for a condition. The limit only stops a test that would hang.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(5);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The condition never held.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Plays a match that consults its seats only for events, and picks a stored state of a turn where a seat was skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a state whose file holds the facts that skip a seat.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async Task<MatchState> SkippedTurnAsync()
    {
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(ModelReplies.Answer(request, ModelReplies.WorldPlay.StandingOrders, faults: false, builds: false, marcher: "a1")));
        HashSet<int> led = [2, 3];
        var script = new RunScript(maps.Map, "HAA", 4)
        {
            Prepare = opening => opening with { Seats = [.. opening.Seats.Select(seat => seat with { Credits = 1000 })] },
            Models = new ModelPlay(calls, led, ConsultMode.Events, false, ["planning", "memory", "production"]),
            Battles = new PlayerOptions(false, Passive: true),
        };
        using ResumedRun run = await ResumedRun.RecordAsync(script, TestContext.Current.CancellationToken);
        IReadOnlyList<(int Seat, int Turn, bool Asked)> turns = ModelRunFacts.Consultations(run, led, 4);
        foreach (int point in run.StoredStates())
        {
            MatchState state = run.Operations[point].State;
            (int Seat, int Turn, bool Asked)[] onTurn = [.. turns.Where(row => row.Turn == state.TurnNumber)];
            if (state.ConsultBasis is not null && onTurn.Any(row => !row.Asked) && onTurn.Any(row => row.Asked))
            {
                return state;
            }
        }

        throw new InvalidOperationException("The first run left no stored state of a turn where one seat was skipped and another asked.");
    }

    /// <summary>Loads the state as the client does, starts planning, waits for every AI seat to answer, and reads what the file holds afterwards.</summary>
    /// <param name="state">The state to write.</param>
    private async Task<ConsultBasis?> BasisAfterStartAsync(MatchState state)
    {
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        for (int index = 0; index < 40; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, OrdersReply));
        }

        using var shelf = new ModelShelf(server.Address);
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(state with { Seats = [.. state.Seats.Select(seat => seat.Kind == SeatKind.Ai ? seat with { Commander = new SeatCommander("scripted/one", null, ProviderSort.Throughput) } : seat)] });
        await database.DisposeAsync();
        string file = Directory.GetFiles(folder.Path, "*.sqlite").Single();
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(file, folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        LocalMatch match = await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => new ApiKey(Key), shelf, false), TestContext.Current.CancellationToken);
        var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));
        await WaitForAnswersAsync(client);
        Assert.DoesNotContain(server.Requests, IsChat);

        match.Commanders.Start();
        await WaitUntilAsync(() => server.Requests.Any(IsChat));
        await WaitForAnswersAsync(client);

        // The match ends before the seat is given up, as in the client, so the open turn stays open.
        await match.LeaveAsync(client);

        OpenedMatch again = await SavedMatch.OpenAsync(new MatchLoadRequest(file, folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        await again.Database.DisposeAsync();
        return again.State.ConsultBasis;
    }

    /// <summary>Waits until no AI seat is planning any more.</summary>
    /// <remarks>
    /// <para>Purpose: A view from before Start also shows no seat planning. The host refuses a Ready for turn 0 in its turn, so the newest view that has come by then is from after everything that the host had already done.</para>
    /// <para>When to use: After the claim, and again once the host has handled Start.</para>
    /// <para>Expected outcome: Every AI seat has its orders for the turn.</para>
    /// <para>Exceptions: A failed assertion when that never comes.</para>
    /// </remarks>
    /// <param name="client">The human's client.</param>
    private static async Task WaitForAnswersAsync(SeatClient client)
    {
        await client.ReadyAsync(0, OrderSet.Empty);
        bool refused = false;
        ViewArrived? newest = null;
        await WaitUntilAsync(() =>
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                refused |= update is RequestRefused;
                newest = update as ViewArrived ?? newest;
            }

            return refused && newest is not null && newest.Seats.Where(seat => seat.Kind == SeatKind.Ai).All(seat => seat.Phase != SeatPhase.Planning);
        });
    }

    /// <summary>The file of a loaded match still holds the facts after planning was off and was started.</summary>
    /// <remarks>
    /// <para>Purpose: A load keeps planning off until Start, and a save in between must not lose what decides whom to ask. The comparisons of <see cref="ResumedModelMatchTests"/> prove that the facts give the same questions, and this test that they survive a load that starts with planning off.</para>
    /// <para>When to use: Run it after a change to the load or to the keeper.</para>
    /// <para>Expected outcome: The file written after Start holds the same open turn and the same facts for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheFactsSurviveAnOffAndOnPlanningAfterALoad()
    {
        MatchState state = await SkippedTurnAsync();

        ConsultBasis? kept = await BasisAfterStartAsync(state);

        Assert.NotNull(kept);
        Assert.Equal(state.ConsultBasis!.Turn, kept.Turn);
        Assert.Equal(state.ConsultBasis.Seats.Select(entry => (entry.Seat, entry.Marched, entry.Observed, entry.Combatants.Length)), kept.Seats.Select(entry => (entry.Seat, entry.Marched, entry.Observed, entry.Combatants.Length)));
    }
}
