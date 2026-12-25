using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that the file holds the turn's opening state while the AI sides plan, with every change of a person.</summary>
/// <remarks>
/// <para>Purpose: Proves the planning base: a person's accepted changes reach the file, the AI sides' own planning does not, a refused change leaves the base as it was, and a session made from the file consults every AI seat afresh.</para>
/// <para>When to use: Run it after a change to the keeper or to the requests that change the state.</para>
/// <para>Expected outcome: Each test passes. Each waits for a condition and never for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlanningBaseTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A model's reply that gives no orders.</summary>
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    /// <summary>The human seat.</summary>
    private static readonly SeatId Human = new(1);

    /// <summary>The AI seat.</summary>
    private static readonly SeatId Ai = new(2);

    /// <summary>A hex of the human seat that can build infantry.</summary>
    private HexCell _hex;

    /// <summary>Finds the hex to build on and leaves the state as it is.</summary>
    private MatchState Prepare(MatchState state)
    {
        _hex = state.Control.Where(pair => pair.Value == Owner.Of(Human) && BuildRules.AvailableItems(maps.Map, state, pair.Key).Contains(QueueItem.Infantry)).Select(pair => pair.Key).Order().First();
        return state;
    }

    /// <summary>Makes a model that answers only after the gate opens.</summary>
    private static FakeModelCalls Held(TaskCompletionSource gate, Action? asked = null) => new(async (_, request, token) =>
    {
        if (HeldModelCalls.IsTalk(request))
        {
            return FakeModelCalls.Text("""{"messages":[],"stances":[]}""");
        }

        asked?.Invoke();
        await gate.Task.WaitAsync(token);
        return FakeModelCalls.Text(Orders);
    });

    /// <summary>A build, a message, an option and a new name reach the file while the AI plan is held, and its own planning does not.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the base takes each kind of change and that the live state's half-made plan stays out.</para>
    /// <para>When to use: Run it after a change to the keeper or to the requests.</para>
    /// <para>Expected outcome: The stored state holds the build, the message draft, the option and the name. The AI seat's attack mix there is still the one of the turn's opening, also after the plan is let go.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ChangesOfAPersonReachTheFileAndTheAiPlanDoesNot()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int asked = 0;
        var setup = new ModelSessionSetup { TurnLimit = 3, WaitsForObserver = false, HostSeat = 1, Prepare = Prepare, News = new CommanderNews() };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", Held(gate, () => Interlocked.Increment(ref asked)), setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => Volatile.Read(ref asked) > 0);
        CommanderMemory opening = harness.Store.States[0].Seats[1].Memory;

        await client.SendAsync(new EditRequest(1, new SetQueueEdit(_hex, [new QueueEntry(QueueItem.Infantry, 3)])));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Production.TryGetValue(_hex, out HexProduction? plan) && plan.Queue.Length == 1);
        await client.SendAsync(new StageMessageRequest(1, Ai, "A word for the commander."));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Diplomacy.Drafts.Any(draft => draft.Text == "A word for the commander."));
        await client.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default));
        await harness.WaitUntilAsync(() => !harness.Store.States[^1].Settings.Diplomacy.AiMessages);
        harness.Session.Commanders.Describe(Ai, null, "Renamed");
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Seats[1].Nickname == "Renamed");
        gate.SetResult();
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Memory != opening);
        await client.SendAsync(new EditRequest(1, new SetQueueEdit(_hex, [new QueueEntry(QueueItem.Infantry, 4)])));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Production[_hex].Queue[0].Count == 4);

        Assert.Equal(opening, harness.Store.States[^1].Seats[1].Memory);
        Assert.NotEqual(opening, harness.Match.State.Seats[1].Memory);
        Assert.All(harness.Store.States, state => Assert.Equal(1, state.TurnNumber));
    }

    /// <summary>A batch of build edits reaches the file while the AI plan is held.</summary>
    /// <remarks>
    /// <para>Purpose: A batch must reach the planning copy as a single edit does.</para>
    /// <para>When to use: Run it after a change to the keeper or to the requests.</para>
    /// <para>Expected outcome: The stored state holds the build and the AI seat's memory of the turn's opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABatchReachesTheFileAndTheAiPlanDoesNot()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int asked = 0;
        var setup = new ModelSessionSetup { TurnLimit = 3, WaitsForObserver = false, HostSeat = 1, Prepare = Prepare };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", Held(gate, () => Interlocked.Increment(ref asked)), setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => Volatile.Read(ref asked) > 0);
        CommanderMemory opening = harness.Store.States[0].Seats[1].Memory;

        await client.SendAsync(new EditBatchRequest(1, [new SetQueueEdit(_hex, [new QueueEntry(QueueItem.Infantry, 3)])]));
        await harness.WaitUntilAsync(() => harness.Store.States[^1].Production.TryGetValue(_hex, out HexProduction? plan) && plan.Queue.Length == 1);

        Assert.Equal(opening, harness.Store.States[^1].Seats[1].Memory);
        gate.SetResult();
    }

    /// <summary>A change that the base refuses leaves the base as it was, and the live match keeps it.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the refusal path of the keeper.</para>
    /// <para>When to use: Run it after a change to the keeper.</para>
    /// <para>Expected outcome: A refused change gives false and is not written, an accepted one is written, and a dropped base writes the live state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusedChangeLeavesTheBaseAsItWas()
    {
        var random = new SeededRandomSources();
        SeatList seats = SessionTestHarness.SeatsFor("HA");
        var match = new HostedMatch(maps.Map, seats, 1, random);
        MatchState opening = match.State;
        var roster = new CommanderRoster(null, null, null, ConsultMode.Events, true);
        var store = new RecordingMatchStore();
        var keeper = new SessionKeeper(match, roster, new BattleConsultations(match, roster, _ => Task.CompletedTask, TimeSpan.FromSeconds(1), TimeProvider.System), store);
        keeper.BeginPlanning();
        match.Describe(Ai, null, "Live only");

        bool refused = keeper.Changed("test", _ => null);
        keeper.KeepIfChanged();
        bool accepted = keeper.Changed("test", state => state.WithSeat(Human, seat => seat with { Nickname = "Based" }));
        keeper.KeepIfChanged();
        keeper.DropBase();
        keeper.Keep();

        Assert.False(refused);
        Assert.True(accepted);
        Assert.Equal(3, store.States.Count);
        Assert.NotEqual("Live only", store.States[0].Seats[1].Nickname);
        Assert.Equal(opening.Seats[0].Nickname, store.States[0].Seats[0].Nickname);
        Assert.Equal("Based", store.States[1].Seats[0].Nickname);
        Assert.NotEqual("Live only", store.States[1].Seats[1].Nickname);
        Assert.Equal("Live only", store.States[2].Seats[1].Nickname);
        Assert.Equal(opening.Seats[0].Nickname, store.States[2].Seats[0].Nickname);
    }

    /// <summary>A new session from the stored state consults every AI seat for the turn, and the build is there.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a load plans the AI sides afresh and keeps what the person had already changed.</para>
    /// <para>When to use: Run it after a change to the keeper or to the session's start.</para>
    /// <para>Expected outcome: The model is asked for the AI seat, and the new session's state holds the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASessionFromTheFileConsultsEveryAiSeatAndKeepsTheBuild()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int asked = 0;
        MatchState saved;
        await using (var first = new ModelSessionHarness(maps.Map, "HA", Held(gate, () => Interlocked.Increment(ref asked)), new ModelSessionSetup { TurnLimit = 3, WaitsForObserver = false, HostSeat = 1, Prepare = Prepare }))
        {
            TestClient client = await first.ConnectSeatedClientAsync(1);
            await first.WaitUntilAsync(() => Volatile.Read(ref asked) > 0);
            await client.SendAsync(new EditRequest(1, new SetQueueEdit(_hex, [new QueueEntry(QueueItem.Infantry, 3)])));
            await first.WaitUntilAsync(() => first.Store.States[^1].Production.TryGetValue(_hex, out HexProduction? plan) && plan.Queue.Length == 1);
            saved = first.Store.States[^1];
        }

        int again = 0;
        var open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var second = new ModelSessionHarness(maps.Map, "HA", Held(open, () => Interlocked.Increment(ref again)), new ModelSessionSetup { TurnLimit = 3, WaitsForObserver = false, HostSeat = 1, Prepare = _ => saved });

        await second.WaitUntilAsync(() => Volatile.Read(ref again) > 0);

        Assert.Equal(1, saved.TurnNumber);
        Assert.Single(second.Match.State.Production[_hex].Queue);
        open.SetResult();
    }
}
