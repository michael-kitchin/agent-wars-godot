using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Covers the model-led commander and the pool's second method.</summary>
/// <remarks>
/// <para>Purpose: Proves that a consultation's orders and changes reach the host as a plan, that a failure or a deadline keeps what a tool changed and gives no orders, and that a canceled caller gets a cancellation.</para>
/// <para>When to use: Run with the Core tests. No case waits on a real clock longer than a few milliseconds.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ModelCommanderTests
{
    /// <summary>A final reply with a strategy and no orders.</summary>
    /// <remarks>
    /// <para>Purpose: The reply that most tests give when the model should simply finish.</para>
    /// <para>When to use: As the text of a scripted reply.</para>
    /// <para>Expected outcome: The JSON text of an answer that holds the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>The model of the seat in every test.</summary>
    /// <remarks>
    /// <para>Purpose: A seat model that needs no real key or service.</para>
    /// <para>When to use: As the model of the commander.</para>
    /// <para>Expected outcome: The model test/model with a fake key, no effort and the throughput provider sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    /// <summary>The facts of a model that supports tools and tool choice.</summary>
    /// <remarks>
    /// <para>Purpose: What the scripted service says about the model.</para>
    /// <para>When to use: As the facts of the scripted model service.</para>
    /// <para>Expected outcome: The baseline request profile, with no joined opening message and no earlier refusal of structured output.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ModelFacts Baseline = new(RequestProfile.Baseline, false, false);

    /// <summary>Starts the Europe match and picks its first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same position to consult in.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The map, the state at the opening and the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, SeatId Seat) Opening()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return (map, start, start.Seats[0].Id);
    }

    /// <summary>Opens a consultation of a seat and wraps it as the request that the commander takes.</summary>
    /// <remarks>
    /// <para>Purpose: The host gives a commander the workspace and the decision that opening made.</para>
    /// <para>When to use: In the tests, before they ask the commander for a plan.</para>
    /// <para>Expected outcome: A request that holds the workspace and the decision of the opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat that is consulted.</param>
    private static ConsultRequest Request(GameMap map, MatchState state, SeatId seat)
    {
        ConsultOpened opened = ConsultOpening.Open(map, state, seat, null, ConsultMode.Events, new ConsultSettings());
        return new ConsultRequest(opened.Workspace!, opened.Decision);
    }

    /// <summary>Makes a successful reply that holds text and no tool call.</summary>
    /// <remarks>
    /// <para>Purpose: The usual way to script a final answer.</para>
    /// <para>When to use: In the reply functions of the tests.</para>
    /// <para>Expected outcome: A successful result with that content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The text of the reply.</param>
    private static ChatResult Text(string content) => ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true });

    /// <summary>Makes a model commander that gets its replies from a function.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test free of the wiring of the scripted service.</para>
    /// <para>When to use: In the tests of the commander.</para>
    /// <para>Expected outcome: A commander with the baseline scripted service, the test model and default settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">Makes the reply from the zero-based number of the call and the request.</param>
    private static ModelCommander CommanderOf(Func<int, ChatRequest, ChatResult> reply) => new(new ScriptedModelCalls(Baseline, reply), Model, new ConsultSettings());

    /// <summary>A consultation that finishes gives its orders and the changes that it made for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the plan that reaches the host after a good consultation.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan holds orders, the consultation turn is stored in its memory and it is the plan of the consulted seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinishedConsultationGivesItsOrdersAndTheSeatsChanges()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);

        ModelPlan plan = await CommanderOf((_, _) => Text(Orders)).PlanAsync(request, TestContext.Current.CancellationToken);

        Assert.NotNull(plan.Orders);
        Assert.Equal(state.TurnNumber, plan.Planning.Memory.LastConsultationTurn);
        Assert.Equal(seat, plan.Planning.Seat);
    }

    /// <summary>A consultation that fails after a tool changed the state gives no orders but keeps the change.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that work done by tools is not lost when a later call fails.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan has no orders, and the production of the home hex holds the two units that the build queue tool queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedConsultationGivesNoOrdersButKeepsWhatAToolChanged()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);
        HexCell home = state.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key).First(cell => !BuildRules.AvailableItems(map, state, cell).IsEmpty);
        string code = request.Workspace.View.Codes.Code(home);
        string arguments = $$"""{"hex":"{{code}}","unitType":"{{BuildRules.ItemName(BuildRules.AvailableItems(map, state, home)[0])}}","count":2}""";
        ModelCommander commander = CommanderOf((index, _) => index == 0
            ? ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall("c1", "set_build_queue", arguments)], HasMessage = true })
            : ChatResult.Failure("the model is down", 500));

        ModelPlan plan = await commander.PlanAsync(request, TestContext.Current.CancellationToken);

        Assert.Null(plan.Orders);
        Assert.Equal(2, plan.Planning.Production[home].Queue.Sum(entry => entry.Count));
    }

    /// <summary>A model that uses all its rounds gives an empty set of orders and a tool limit note.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that running out of rounds is not a failure.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan holds an empty set of orders and its memory says the tool limit was exceeded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARunOutBudgetGivesAnEmptySetOfOrders()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);
        ModelCommander commander = CommanderOf((index, _) => ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall($"c{index}", "check_distance", """{"from":"CJ","to":"CK"}""")], HasMessage = true }));

        ModelPlan plan = await commander.PlanAsync(request, TestContext.Current.CancellationToken);

        Assert.NotNull(plan.Orders);
        Assert.True(plan.Planning.Memory.ToolLimitExceeded);
    }

    /// <summary>When a commander does not finish by the deadline, the pool returns the plan so far with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the deadline of a model consultation.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan has no orders and holds the credits that a tool set during the consultation. The workspace refuses further changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APoolReturnsThePlanSoFarWithNoOrdersAtTheDeadline()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);
        request.Workspace.TryApply(current => current.WithSeat(seat, own => own with { Credits = 77 }));

        ModelPlan plan = await CommanderPool.ConsultModelAsync(new NeverFinishing(), request, TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

        Assert.Null(plan.Orders);
        Assert.Equal(77, plan.Planning.Credits);
        Assert.False(request.Workspace.TryApply(current => current));
    }

    /// <summary>When a commander throws, the pool returns the plan so far with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a fault in one commander does not stop the turn.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The plan has no orders and belongs to the consulted seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APoolReturnsThePlanSoFarWithNoOrdersWhenTheCommanderThrows()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);

        ModelPlan plan = await CommanderPool.ConsultModelAsync(new Throwing(), request, TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);

        Assert.Null(plan.Orders);
        Assert.Equal(seat, plan.Planning.Seat);
    }

    /// <summary>A canceled caller gets an operation canceled exception from the pool.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the pool honors the caller's cancellation and does not make a plan out of it.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The consultation task ends with an OperationCanceledException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACanceledCallerGetsACancellation()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);
        using var source = new CancellationTokenSource();

        Task<ModelPlan> consulting = CommanderPool.ConsultModelAsync(new NeverFinishing(), request, TimeSpan.FromMinutes(2), source.Token);
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consulting);
    }

    /// <summary>The deadline of a model consultation is 675,000 milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the sum of the reference's own limits.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The deadline equals 675,000 milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheModelDeadlineIsTheReferencesSum()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(675_000), CommanderPool.ModelDeadline);
    }

    /// <summary>A seat that the events do not call for is not opened, and only the evaluation's changes remain.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a skipped seat costs no workspace and keeps its memory.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The opening has no workspace and its decision does not consult, and the planning's last consultation turn is still 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatIsNotConsultedKeepsOnlyWhatTheEvaluationChanged()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        MatchState later = state with { TurnNumber = 3 };
        later = later.WithSeat(seat, own => own with { Memory = own.Memory with { LastConsultationTurn = 2 } });
        later = AllOrdered(later, seat);
        TurnFacts facts = new(
            later.Seats.ToImmutableDictionary(row => row.Id, _ => ImmutableArray<AgentWars.Core.Units.UnitId>.Empty),
            [],
            later.Seats.ToImmutableDictionary(row => row.Id, _ => ImmutableArray<AgentWars.Core.Units.UnitId>.Empty),
            [],
            ImmutableDictionary<SeatId, bool>.Empty.Add(seat, true),
            ImmutableDictionary<SeatId, bool>.Empty.Add(seat, false));

        ConsultOpened opened = ConsultOpening.Open(map, later, seat, facts, ConsultMode.Events, new ConsultSettings());
        await Task.CompletedTask;

        Assert.Null(opened.Workspace);
        Assert.False(opened.Decision.Consult);
        Assert.Equal(2, opened.Planning.Memory.LastConsultationTurn);
    }

    /// <summary>Gives every unit of a seat that has no standing order one to defend where it stands.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose units all hold orders is not idle, so the idle gate stays shut.</para>
    /// <para>When to use: By the test of a seat that is not consulted.</para>
    /// <para>Expected outcome: The state with one Defend order added for each unit of the seat that had none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to change.</param>
    /// <param name="seat">The seat whose units get orders.</param>
    private static MatchState AllOrdered(MatchState state, SeatId seat) => state with
    {
        StandingOrders = state.StandingOrders.AddRange(state.Units.Where(unit => unit.Owner == Owner.Of(seat) && !state.StandingOrders.ContainsKey(unit.Id)).Select(unit => new KeyValuePair<AgentWars.Core.Units.UnitId, AgentWars.Core.Orders.StandingOrder>(unit.Id, new AgentWars.Core.Orders.StandingOrder
        {
            Unit = unit.Id,
            Owner = unit.Owner,
            Type = AgentWars.Core.Orders.StandingOrderType.Defend,
            Status = AgentWars.Core.Orders.StandingOrderStatus.Holding,
            Origin = unit.Cell,
            CreatedTurn = 1,
            Target = unit.Cell,
            TargetUnit = null,
            MaxDistance = null,
            AvoidsEnemies = false,
            Waypoints = [],
            WaypointIndex = 0,
            TurnEnds = [],
            TurnsRemaining = 0,
            NextMove = null,
        }))),
    };

    /// <summary>A reply that is cut off in the middle leaves nothing of itself behind.</summary>
    /// <remarks>
    /// <para>Purpose: A reply is applied in many steps, and the seat must never take half of one into the match. What a tool changed earlier stays.</para>
    /// <para>When to use: Run by the test runner, once for an error and once for the deadline.</para>
    /// <para>Expected outcome: No orders, the credits that a tool set, and not the mark that the reply set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="throws">True when the commander throws, and false when the deadline comes.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AReplyThatIsCutOffLeavesNothingBehind(bool throws)
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);
        request.Workspace.TryApply(current => current.WithSeat(seat, own => own with { Credits = 77 }));
        request.Workspace.BeginReply();
        request.Workspace.TryApply(current => current.WithSeat(seat, own => own with { Credits = 5, Memory = own.Memory with { ToolLimitExceeded = true } }));

        ModelPlan plan = await CommanderPool.ConsultModelAsync(throws ? new Throwing() : new NeverFinishing(), request, throws ? TimeSpan.FromMinutes(2) : TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

        Assert.Null(plan.Orders);
        Assert.Equal(77, plan.Planning.Credits);
        Assert.False(plan.Planning.Memory.ToolLimitExceeded);
    }

    /// <summary>A commander whose plan never completes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the pool tests reach the deadline and the cancellation.</para>
    /// <para>When to use: As the commander of the pool tests that wait.</para>
    /// <para>Expected outcome: A commander whose task stays open for good.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class NeverFinishing : IModelCommander
    {
        /// <summary>Returns a task that never completes.</summary>
        /// <remarks>
        /// <para>Purpose: Stands in for a model that does not answer.</para>
        /// <para>When to use: By the pool.</para>
        /// <para>Expected outcome: A task that is never completed, even when the token is canceled.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="request">The request, which is not used.</param>
        /// <param name="cancellationToken">The token, which is not used.</param>
        public Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken) => new TaskCompletionSource<ModelPlan>().Task;
    }

    /// <summary>A commander that throws when asked for a plan.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the pool test show what happens to a fault.</para>
    /// <para>When to use: As the commander of the pool test of a fault.</para>
    /// <para>Expected outcome: A commander whose plan call throws an invalid operation exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Throwing : IModelCommander
    {
        /// <summary>Throws an invalid operation exception.</summary>
        /// <remarks>
        /// <para>Purpose: Stands in for a commander that fails.</para>
        /// <para>When to use: By the pool.</para>
        /// <para>Expected outcome: Never returns a plan.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">Always, with the text fault.</exception>
        /// <param name="request">The request, which is not used.</param>
        /// <param name="cancellationToken">The token, which is not used.</param>
        public Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException("fault");
    }
}
