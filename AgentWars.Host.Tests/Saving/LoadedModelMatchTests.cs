using AgentWars.Core.Battles;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Commanders;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Loads matches whose AI seat has a stored model, against a model server on this machine.</summary>
/// <remarks>
/// <para>Purpose: Proves planning is off after a load, so a stored model with a made-up key is called only after Start, in a turn and in an open battle.</para>
/// <para>When to use: Run it after a change to the load or to the consultations.</para>
/// <para>Expected outcome: No chat request before Start, also when the player readies first, and a request after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class LoadedModelMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A made-up key for these tests only.</summary>
    private const string Key = "made-up-key-for-a-load-4477";

    private const string OrdersReply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold the line.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>Settings that offer every battle with a human.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>Says whether a request asked a model for a reply.</summary>
    private static bool IsChat(CapturedRequest request) => request.Path.EndsWith("chat/completions", StringComparison.Ordinal);

    /// <summary>Lets a stored model lead the second seat.</summary>
    private static MatchState WithModel(MatchState state) =>
        state.WithSeat(new SeatId(2), seat => seat with { Commander = new SeatCommander("scripted/one", null, ProviderSort.Throughput), Doctrine = new SeatDoctrine(DoctrineChoice.Balanced, Doctrine.Balanced) });

    /// <summary>Starts a model server on this machine with enough replies for a short match.</summary>
    private static ScriptedModelServer Server()
    {
        var server = new ScriptedModelServer();
        for (int index = 0; index < 40; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, OrdersReply));
        }

        return server;
    }

    /// <summary>Writes a state to a file and loads it as the client does.</summary>
    private async Task<LocalMatch> LoadAsync(MatchState state, TemporaryFolder folder, ModelShelf shelf)
    {
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(state);
        await database.DisposeAsync();
        string file = Directory.GetFiles(folder.Path, "*.sqlite").Single();
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(file, folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        return await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => new ApiKey(Key), shelf, false), TestContext.Current.CancellationToken);
    }

    /// <summary>Makes a state with an open battle that a stored model fights.</summary>
    private MatchState OpenBattle()
    {
        HostedMatch scene = BattleScenes.Match(maps.Map, "HA", Every, 1, 2);
        BattleStartResult started = BattleSession.Start(maps.Map, scene.State, BattleScenes.Hex(maps.Map), new SeededRandomSources());
        return WithModel(started.State ?? throw new InvalidOperationException(started.Refusal));
    }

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

    /// <summary>Reads updates until one fits.</summary>
    private static async Task<T> NextAsync<T>(SeatClient client, Func<T, bool> condition)
        where T : ClientUpdate
    {
        T? found = null;
        await WaitUntilAsync(() =>
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                if (update is T typed && condition(typed))
                {
                    found = typed;
                    return true;
                }
            }

            return false;
        });
        return found!;
    }

    /// <summary>A stored model is not called until Start, also when the player readies a turn first.</summary>
    /// <remarks>
    /// <para>Purpose: A remembered key must not start a model call by itself after a load.</para>
    /// <para>When to use: Run it after a change to the load.</para>
    /// <para>Expected outcome: The turn resolves with no chat request, planning is off with a model waiting, and after Start a request arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStoredModelIsNotCalledUntilPlanningStarts()
    {
        using var folder = new TemporaryFolder();
        await using ScriptedModelServer server = Server();
        using var shelf = new ModelShelf(server.Address);
        MatchState state = WithModel(new HostedMatch(maps.Map, SeatList.Create([SeatKind.Human, SeatKind.Ai]), 1, new SeededRandomSources()).State);
        await using LocalMatch match = await LoadAsync(state, folder, shelf);
        await using var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));

        ViewArrived first = await NextAsync<ViewArrived>(client, _ => true);
        await client.ReadyAsync(first.View.TurnNumber, OrderSet.Empty);
        await NextAsync<ViewArrived>(client, shown => shown.View.TurnNumber == first.View.TurnNumber + 1);

        Assert.DoesNotContain(server.Requests, IsChat);
        Assert.False(match.Commanders.PlanningOn);
        Assert.True(match.Commanders.AnySideHasModel);

        match.Commanders.Start();
        await WaitUntilAsync(() => server.Requests.Any(IsChat));
        Assert.Contains(server.Requests, IsChat);
    }

    /// <summary>An open battle with a model-led party calls no model until Start.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's consultations follow the same switch as the turn's.</para>
    /// <para>When to use: Run it after a change to the battle consultations.</para>
    /// <para>Expected outcome: No chat request while the player readies the open beat, and none holds the beat's tactical text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnOpenBattleCallsNoModelUntilPlanningStarts()
    {
        using var folder = new TemporaryFolder();
        await using ScriptedModelServer server = Server();
        using var shelf = new ModelShelf(server.Address);
        await using LocalMatch match = await LoadAsync(OpenBattle(), folder, shelf);
        await using var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));
        BattleArrived open = await NextAsync<BattleArrived>(client, update => update.View is not null);

        await client.ReadyBeatAsync(open.View!.Beat);
        await NextAsync<BattleArrived>(client, update => update.Notice is not null || update.View?.Beat > open.View.Beat);

        Assert.DoesNotContain(server.Requests, IsChat);
        Assert.False(match.Commanders.PlanningOn);
    }

    /// <summary>After Start the model is called for the beat that is open.</summary>
    /// <remarks>
    /// <para>Purpose: Starting planning in a loaded battle asks the model-led party for its orders.</para>
    /// <para>When to use: Run it after a change to the battle consultations.</para>
    /// <para>Expected outcome: A chat request that holds the tactical beat text arrives after Start, with no request before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AfterStartTheModelIsCalledForTheOpenBeat()
    {
        using var folder = new TemporaryFolder();
        await using ScriptedModelServer server = Server();
        using var shelf = new ModelShelf(server.Address);
        await using LocalMatch match = await LoadAsync(OpenBattle(), folder, shelf);
        await using var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));
        await NextAsync<BattleArrived>(client, update => update.View is not null);
        Assert.DoesNotContain(server.Requests, IsChat);

        match.Commanders.Start();
        await WaitUntilAsync(() => server.Requests.Any(request => IsChat(request) && request.Body.Contains("tactical beat:", StringComparison.Ordinal)));

        Assert.Contains(server.Requests, request => IsChat(request) && request.Body.Contains("tactical beat:", StringComparison.Ordinal));
    }
}
