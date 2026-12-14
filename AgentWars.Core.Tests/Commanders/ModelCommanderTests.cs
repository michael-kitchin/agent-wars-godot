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
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    private static readonly ModelFacts Baseline = new(RequestProfile.Baseline, false, false);

    private static (GameMap Map, MatchState State, SeatId Seat) Opening()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return (map, start, start.Seats[0].Id);
    }

    private static ConsultRequest Request(GameMap map, MatchState state, SeatId seat)
    {
        ConsultOpened opened = ConsultOpening.Open(map, state, seat, null, ConsultMode.Events, new ConsultSettings());
        return new ConsultRequest(opened.Workspace!, opened.Decision);
    }

    private static ChatResult Text(string content) => ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true });

    private static ModelCommander CommanderOf(Func<int, ChatRequest, ChatResult> reply) => new(new ScriptedModelCalls(Baseline, reply), Model, new ConsultSettings());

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

    [Fact]
    public async Task APoolReturnsThePlanSoFarWithNoOrdersWhenTheCommanderThrows()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);

        ModelPlan plan = await CommanderPool.ConsultModelAsync(new Throwing(), request, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Null(plan.Orders);
        Assert.Equal(seat, plan.Planning.Seat);
    }

    [Fact]
    public async Task ACanceledCallerGetsACancellation()
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultRequest request = Request(map, state, seat);
        using var source = new CancellationTokenSource();

        Task<ModelPlan> consulting = CommanderPool.ConsultModelAsync(new NeverFinishing(), request, TimeSpan.FromSeconds(30), source.Token);
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => consulting);
    }

    [Fact]
    public void TheModelDeadlineIsTheReferencesSum()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(675_000), CommanderPool.ModelDeadline);
    }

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

    private sealed class NeverFinishing : IModelCommander
    {
        public Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken) => new TaskCompletionSource<ModelPlan>().Task;
    }

    private sealed class Throwing : IModelCommander
    {
        public Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException("fault");
    }
}
