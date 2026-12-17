using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Commanders;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that a human starts a battle from a contested hex during planning.</summary>
/// <remarks>
/// <para>Purpose: The planning entry honors the battle options and the one battle each human fights in a turn, refuses what does not fit with its reason, and has the AI seats plan again when the battle ends.</para>
/// <para>When to use: Run by the test runner, with the in-process and the socket topology, and against a model server on this machine.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class PlanningBattleTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The topologies each case runs over.</summary>
    public static TheoryData<string> Topologies => ["inProcess", "socket"];

    /// <summary>The reply of a model that gives no orders.</summary>
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    /// <summary>Every battle is allowed.</summary>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>A human may fight only an AI seat or Neutral.</summary>
    private static readonly BattleSettings AgainstAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>No battle with a human is allowed.</summary>
    private static readonly BattleSettings Off = new(AiOnlyBattles.None, null, HumanBattles.Off);

    /// <summary>Makes the transport of a case.</summary>
    /// <param name="name">The topology's name.</param>
    private static ITestTopology TopologyOf(string name) => name == "socket" ? new SocketTopology() : new InProcessTopology();

    /// <summary>Makes a session whose seats stand on the contested hex.</summary>
    /// <param name="topology">The topology's name.</param>
    /// <param name="seats">The seat code.</param>
    /// <param name="settings">The battle options.</param>
    /// <param name="fighters">The seats that have a unit on the hex.</param>
    private SessionTestHarness Harness(string topology, string seats, BattleSettings settings, params int[] fighters) =>
        new(maps.Map, seats, turnLimit: 3, topology: TopologyOf(topology), prepare: opening => BattleScenes.Contested(maps.Map, opening, settings, fighters));

    /// <summary>Tells whether a request is a battle beat's consultation.</summary>
    /// <param name="request">The request.</param>
    private static bool IsBattle(ChatRequest request) =>
        request.Messages.Any(message => message["content"]?.GetValue<string>().Contains("tactical beat:", StringComparison.Ordinal) == true);

    /// <summary>A human on a contested hex starts a battle at once, with the planning turn still open.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AHumanStartsABattleOnAContestedHex(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        BattleUpdate update = await client.WaitForAsync<BattleUpdate>(battle => battle.View is not null);

        Assert.NotNull(update.View);
        Assert.NotNull(harness.Match.State.Battle);
        Assert.Contains(new SeatId(1), harness.Match.State.FoughtThisTurn);
        Assert.Equal(1, harness.Match.State.TurnNumber);
    }

    /// <summary>The match file holds the battle from the moment a human starts it.</summary>
    [Fact]
    public async Task TheMatchFileHoldsTheBattleFromItsStart()
    {
        await using SessionTestHarness harness = Harness("inProcess", "HA", Every, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForAsync<BattleUpdate>(battle => battle.View is not null);

        await harness.WaitUntilAsync(() => harness.Store.States.Any(state => state.Battle is not null));
    }

    /// <summary>A hex with Neutral is fought when battles with AI are allowed.</summary>
    [Theory]
    [InlineData("HA", 2)]
    [InlineData("HA", 0)]
    public async Task HumanAgainstAiAllowsAnAiSeatAndNeutral(string seats, int other)
    {
        await using SessionTestHarness harness = Harness("inProcess", seats, AgainstAi, 1, other);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForAsync<BattleUpdate>(battle => battle.View is not null);

        Assert.NotNull(harness.Match.State.Battle);
    }

    /// <summary>The options refuse an entry with the reason and the text.</summary>
    [Theory]
    [InlineData("inProcess", "off", PlanningEntry.Off)]
    [InlineData("socket", "off", PlanningEntry.Off)]
    [InlineData("inProcess", "human", PlanningEntry.NotOffered)]
    [InlineData("socket", "human", PlanningEntry.NotOffered)]
    public async Task TheOptionsRefuseAnEntry(string topology, string kind, string text)
    {
        BattleSettings settings = kind == "off" ? Off : AgainstAi;
        await using SessionTestHarness harness = Harness(topology, kind == "off" ? "HA" : "HH", settings, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        RequestRejected rejected = await client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NoBattleOffer, rejected.Reason);
        Assert.Equal(text, rejected.Detail);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A hex that the seat does not contest is refused.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AHexThatIsNotContestedIsRefused(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.OtherHex(maps.Map)));
        RequestRejected rejected = await client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NoBattleOffer, rejected.Reason);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A seat that is Ready withdraws its Ready first.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AReadySeatMayNotStartABattle(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HH", Every, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        RequestRejected rejected = await client.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.SeatReady, rejected.Reason);
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A second human may not start a battle while one runs, and the others wait.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AnotherHumanWaitsWhileABattleRuns(string topology)
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAH", turnLimit: 3, topology: TopologyOf(topology), prepare: opening =>
            BattleScenes.ContestedOn(BattleScenes.Contested(maps.Map, opening, Every, 1, 2), BattleScenes.OtherHex(maps.Map), 3, 0));
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        await first.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await third.WaitForViewAsync(view => view.Seats.Any(seat => seat.Phase == SeatPhase.Waiting));

        await third.SendAsync(new StartBattleRequest(BattleScenes.OtherHex(maps.Map)));
        RequestRejected rejected = await third.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.BattleInProgress, rejected.Reason);
        Assert.Equal(BattleSession.AlreadyRunning, rejected.Detail);
    }

    /// <summary>A human who left a battle fights no second one that turn, and may fight again in the next.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task OneBattleForEachHumanInATurn(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        HexCell hex = BattleScenes.Hex(maps.Map);
        await client.SendAsync(new StartBattleRequest(hex));
        await client.WaitForAsync<BattleUpdate>(battle => battle.View is not null);
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        await client.SendAsync(new StartBattleRequest(hex));
        RequestRejected again = await client.WaitForAsync<RequestRejected>(_ => true);
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, null));
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);

        Assert.Equal(RejectionReason.NoBattleOffer, again.Reason);
        Assert.Equal(PlanningEntry.AlreadyFought, again.Detail);
        Assert.NotEmpty(offer.Offered);
        Assert.Empty(harness.Match.State.FoughtThisTurn);
    }

    /// <summary>An AI seat that had committed is withdrawn, and a model's consultation in flight is cancelled and runs again after the battle.</summary>
    [Fact]
    public async Task AModelLedSeatPlansAgainAfterTheBattle()
    {
        int strategic = 0;
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (IsBattle(request) || Interlocked.Increment(ref strategic) > 1)
            {
                return FakeModelCalls.Text(Orders);
            }

            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            catch (OperationCanceledException)
            {
                cancelled.TrySetResult();
                throw;
            }

            return ChatResult.Failure("unreachable", 500);
        });
        var setup = new ModelSessionSetup
        {
            TurnLimit = 2,
            WaitsForObserver = false,
            LedSeats = new HashSet<int> { 2 },
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2),
        };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", calls, setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => Volatile.Read(ref strategic) >= 1);

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await cancelled.Task.WaitAsync(harness.Token);
        await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Phase == SeatPhase.InBattle));
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        await harness.WaitUntilAsync(() => Volatile.Read(ref strategic) >= 2);
        SeatViewUpdate ready = await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(2) && seat.Phase == SeatPhase.Ready));
        Assert.NotNull(ready);
    }

    /// <summary>A scripted seat plans again at once when the battle ends.</summary>
    [Theory]
    [MemberData(nameof(Topologies))]
    public async Task AScriptedSeatPlansAgainAfterTheBattle(string topology)
    {
        await using SessionTestHarness harness = Harness(topology, "HA", Every, 1, 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(2) && seat.Phase == SeatPhase.Ready));

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Phase == SeatPhase.InBattle));
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);

        await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(2) && seat.Phase == SeatPhase.Ready));
        Assert.Null(harness.Match.State.Battle);
    }

    /// <summary>A scripted answer made before a battle is dropped when it arrives after the battle.</summary>
    [Fact]
    public async Task AScriptedAnswerFromBeforeTheBattleIsNotAdoptedAfterIt()
    {
        var commander = new HeldFirstAnswerCommander();
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, commander: commander, prepare: opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await commander.FirstStarted.Task.WaitAsync(harness.Token);
        ImmutableArray<HexCell> before = [.. harness.Match.State.Units.Where(unit => unit.Owner == Owner.Of(new SeatId(2)) && unit.Cell != BattleScenes.Hex(maps.Map)).Select(unit => unit.Cell)];

        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));
        await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Phase == SeatPhase.InBattle));
        await client.SendAsync(new ExitBattleRequest());
        await harness.WaitUntilAsync(() => harness.Match.State.Battle is null);
        await commander.SecondStarted.Task.WaitAsync(harness.Token);
        commander.ReleaseFirst();
        await commander.FirstReturned.Task.WaitAsync(harness.Token);

        // The human's Ready comes after the late answer in the session's queue, so the answer has been handled when it shows.
        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForViewAsync(view => view.Seats.Any(seat => seat.Seat == new SeatId(1) && seat.Phase == SeatPhase.Ready));
        commander.ReleaseSecond();
        await client.WaitForAsync<BattleOfferUpdate>(_ => true);
        await client.SendAsync(new BattleChoiceRequest(1, null));
        await harness.WaitUntilAsync(() => harness.Match.State.TurnNumber == 2);

        ImmutableArray<HexCell> after = [.. harness.Match.State.Units.Where(unit => unit.Owner == Owner.Of(new SeatId(2)) && unit.Cell != BattleScenes.Hex(maps.Map)).Select(unit => unit.Cell)];
        Assert.Equal(before, after);
    }

    /// <summary>A commander whose first answer, a plan with a move, and whose second answer, an empty plan, are each held until a test lets them go.</summary>
    private sealed class HeldFirstAnswerCommander : ICommander
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseSecond = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _calls;

        /// <summary>Completes when the first call has begun.</summary>
        public TaskCompletionSource FirstStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes when the first call is about to return.</summary>
        public TaskCompletionSource FirstReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes when the second call has begun.</summary>
        public TaskCompletionSource SecondStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Lets the second call return.</summary>
        public void ReleaseSecond() => _releaseSecond.TrySetResult();

        /// <summary>Lets the first call return.</summary>
        public void ReleaseFirst() => _release.TrySetResult();

        /// <inheritdoc/>
        public async Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _calls) > 1)
            {
                SecondStarted.TrySetResult();
                await _releaseSecond.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                return CommanderPlan.Empty;
            }

            FirstStarted.TrySetResult();
            await _release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            CommanderPlan plan = ScriptedPlay.Plan(view, map);
            FirstReturned.TrySetResult();
            return plan;
        }
    }
}
