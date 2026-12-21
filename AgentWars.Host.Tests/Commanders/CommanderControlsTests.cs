using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks Start, Stop and the change of a commander during a match.</summary>
/// <remarks>
/// <para>Purpose: The controls post commands that the session loop applies. These tests show what each does to the seats that models lead, to the built-in commander and to the turn.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: A session of one human and three AI seats whose calls the test holds, so each moment of a turn can be reached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderControlsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts a session of one human and three AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every test here.</para>
    /// <para>When to use: As the first line of a test.</para>
    /// <para>Expected outcome: A harness whose calls the gates hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates.</param>
    /// <param name="setup">Changes to the setup.</param>
    private ModelSessionHarness Start(HeldModelCalls gates, ModelSessionSetup? setup = null) => gates.Start(maps.Map, "HAAA", setup);

    /// <summary>Makes a setup that can plan.</summary>
    /// <remarks>
    /// <para>Purpose: The key and the model are made up, and nothing calls a real service.</para>
    /// <para>When to use: When a test gives a seat a model.</para>
    /// <para>Expected outcome: A setup with a key and a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model name.</param>
    /// <param name="key">The last part of the made-up key.</param>
    /// <param name="effort">The reasoning effort.</param>
    /// <param name="sort">The provider sort.</param>
    private static CommanderSetup Setup(string model = "alpha", string key = "one", string? effort = null, ProviderSort sort = ProviderSort.Throughput) =>
        new(new ApiKey("test-key-" + key), "test/" + model, effort, sort);

    /// <summary>The setup of a seat that has no model.</summary>
    /// <remarks>
    /// <para>Purpose: Taking a model and a key away.</para>
    /// <para>When to use: When a test takes a seat's model away.</para>
    /// <para>Expected outcome: A setup that cannot plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static CommanderSetup Nothing() => new(null, null, null, ProviderSort.Throughput);

    /// <summary>Counts the orders calls that a seat has made.</summary>
    /// <remarks>
    /// <para>Purpose: A restart shows as one more call.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The number of orders calls of the seat so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates.</param>
    /// <param name="seat">The seat number.</param>
    private static int CallsOf(HeldModelCalls gates, int seat) => gates.Held.TryGetValue(seat, out List<TaskCompletionSource<ChatResult>>? list) ? list.Count : 0;

    /// <summary>Reads the turn that a seat last consulted its model.</summary>
    /// <remarks>
    /// <para>Purpose: A plan that was applied leaves its turn in the seat's memory.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: 0 for a seat whose model plan was never applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="seat">The seat number.</param>
    private static int Consulted(ModelSessionHarness harness, int seat) => harness.Match.State.Seats[seat - 1].Memory.LastConsultationTurn;

    /// <summary>Waits until every given seat has made a call.</summary>
    /// <remarks>
    /// <para>Purpose: The commands are sent once the seats plan.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Each seat has made at least the given number of calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="gates">The gates.</param>
    /// <param name="calls">The number of calls to wait for.</param>
    /// <param name="seats">The seat numbers.</param>
    private static Task WaitForCallsAsync(ModelSessionHarness harness, HeldModelCalls gates, int calls, params int[] seats) => harness.WaitUntilAsync(() => seats.All(seat => CallsOf(gates, seat) >= calls));

    /// <summary>Sends the human's Ready and waits for the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: The turn resolves when every seat has committed.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The view of the given turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="human">The human's client.</param>
    /// <param name="turn">The turn that Ready is for.</param>
    private static async Task ReadyAndWaitAsync(TestClient human, int turn)
    {
        await human.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
        await human.WaitForViewAsync(update => update.View.TurnNumber == turn + 1);
    }

    /// <summary>With planning off, a seat that a model leads plays its standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: The first row of the table: planning off.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No call is made, and the turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task PlanningOffPlaysTheStandingOrdersOfALedSeat()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { PlanningOn = false });
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        await ReadyAndWaitAsync(human, 1);

        Assert.Empty(gates.Started);
        Assert.False(harness.Session.Commanders.PlanningOn);
        Assert.Equal(0, Consulted(harness, 2) + Consulted(harness, 3) + Consulted(harness, 4));
    }

    /// <summary>A seat without a model is played by the built-in commander, on or off.</summary>
    /// <remarks>
    /// <para>Purpose: The second row of the table.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn resolves with seat 4 never calling a model, with planning on and off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABuiltInSeatPlansWhetherOrNotPlanningIsOn()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { LedSeats = new HashSet<int> { 2 } });
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2);

        harness.Session.Commanders.Stop();
        await ReadyAndWaitAsync(human, 1);
        harness.Session.Commanders.Start();
        await WaitForCallsAsync(harness, gates, 2, 2);
        gates.Release(2);
        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 2);

        Assert.False(gates.Started.ContainsKey(3) || gates.Started.ContainsKey(4));
    }

    /// <summary>A change of the tool groups leaves the running consultations alone.</summary>
    /// <remarks>
    /// <para>Purpose: The groups count from each seat's next consultation.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No call is cancelled, and the three seats still finish their turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ChangingToolGroupsDoesNotCancelARunningConsultation()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.ChangeTools(["planning"], false);
        await Task.Delay(300, TestContext.Current.CancellationToken);

        Assert.Empty(gates.Cancelled);
        Assert.True(harness.Session.Commanders.PlanningOn);
    }

    /// <summary>Stop cancels the calls of all three seats while they wait.</summary>
    /// <remarks>
    /// <para>Purpose: Stop cancels every running model consultation.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The three tokens end and the turn resolves on standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StopEndsEveryRunningConsultation()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.Stop();
        await harness.WaitUntilAsync(() => gates.Cancelled.Count == 3);
        await ReadyAndWaitAsync(human, 1);

        Assert.False(harness.Session.Commanders.PlanningOn);
        Assert.Equal(0, Consulted(harness, 2) + Consulted(harness, 3) + Consulted(harness, 4));
    }

    /// <summary>Start takes the standing orders back and the seats consult again.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that got standing orders from Stop in this turn plans again.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each seat makes a second call, and its plan, not the standing orders, is applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StopAndThenStartInOneTurnConsultsAgain()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        // The human readies only after Start has reopened the seats. A Ready that reached the loop before Stop would let Stop's standing orders end the turn.
        harness.Session.Commanders.Stop();
        harness.Session.Commanders.Start();
        await WaitForCallsAsync(harness, gates, 2, 2, 3, 4);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        Assert.Equal(1, harness.Match.State.TurnNumber);
        foreach (int seat in new[] { 2, 3, 4 })
        {
            gates.Release(seat);
        }

        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.True(harness.Session.Commanders.PlanningOn);
        Assert.Equal([1, 1, 1], new[] { Consulted(harness, 2), Consulted(harness, 3), Consulted(harness, 4) });
    }

    /// <summary>Start in a later turn plans that turn.</summary>
    /// <remarks>
    /// <para>Purpose: If the turn has been resolved meanwhile, Start plans the new one.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seats consult in turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StartAfterTheTurnWentOnPlansTheNewTurn()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);
        harness.Session.Commanders.Stop();
        await ReadyAndWaitAsync(human, 1);
        Assert.Equal(1, CallsOf(gates, 2));

        harness.Session.Commanders.Start();
        await WaitForCallsAsync(harness, gates, 2, 2, 3, 4);
        gates.Release(2);
        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 2);

        Assert.Equal(2, harness.Match.State.TurnNumber);
    }

    /// <summary>Start does nothing when no AI side has a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: Planning can be on only while an active AI side has a model and a key.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Planning stays off and no call is made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StartIsIgnoredWhenNoSeatCanPlan()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { LedSeats = new HashSet<int>(), PlanningOn = false });
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        harness.Session.Commanders.Start();
        await ReadyAndWaitAsync(human, 1);

        Assert.False(harness.Session.Commanders.PlanningOn);
        Assert.Empty(gates.Started);
    }

    /// <summary>A new model cancels the seat call and makes a new one.</summary>
    /// <remarks>
    /// <para>Purpose: A change of model cancels that seat consultation and starts it again when planning is on.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first token ends, a second call starts, and only that seat is touched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ChangingTheModelRestartsTheConsultation()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.Change(new SeatId(2), Setup());
        await WaitForCallsAsync(harness, gates, 2, 2);
        // A cancellation may run its callbacks on another thread, after the new call has started.
        await harness.WaitUntilAsync(() => gates.Cancelled.ContainsKey(2));

        Assert.False(gates.Cancelled.ContainsKey(3) || gates.Cancelled.ContainsKey(4));
        Assert.Equal(1, CallsOf(gates, 3));
    }

    /// <summary>Model, effort and provider each restart a seat, and the same setup or a new key alone restarts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: This is the rule of the reference: a change of model, effort or provider ends the seat's calls, and a supplied key is only stored.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The call count of seat 2 goes up by one for each such change and by none for a repeat or a new key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EachKindOfChangeRestartsAndASameSetupDoesNot()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);
        CommanderControls controls = harness.Session.Commanders;
        int expected = 1;
        foreach (CommanderSetup next in new[] { Setup(), Setup(), Setup("beta"), Setup("beta", "two"), Setup("beta", "two", "high"), Setup("beta", "two", "high", ProviderSort.Price) })
        {
            controls.Change(new SeatId(2), next);
            if ((next == Setup() && expected == 2) || next == Setup("beta", "two"))
            {
                await Task.Delay(200, TestContext.Current.CancellationToken);
            }
            else
            {
                expected++;
                await WaitForCallsAsync(harness, gates, expected, 2);
            }
        }

        Assert.Equal(5, CallsOf(gates, 2));
    }

    /// <summary>A doctrine or a nickname changes the state and no call.</summary>
    /// <remarks>
    /// <para>Purpose: A change of nickname or doctrine does not cancel the consultation.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seat keeps its call and has the new nickname and doctrine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ADoctrineAndANicknameRestartNothing()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.Describe(new SeatId(2), new SeatDoctrine(DoctrineChoice.Cautious, Doctrine.Cautious), "Ace");
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Nickname == "Ace");

        Assert.Equal(new SeatDoctrine(DoctrineChoice.Cautious, Doctrine.Cautious), harness.Match.State.Seats[1].Doctrine);
        Assert.Equal(1, CallsOf(gates, 2));
        Assert.Empty(gates.Cancelled);
    }

    /// <summary>Without a key and a model the seat is played by the built-in commander at once.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose model or key is taken away goes to the built-in commander.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The call is cancelled, the turn resolves without it, and the next turn makes no call for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TakingTheModelAwayWhileTheSeatPlansHandsItToTheBuiltInCommander()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.Change(new SeatId(2), Nothing());
        await harness.WaitUntilAsync(() => gates.Cancelled.ContainsKey(2));
        gates.Release(3);
        gates.Release(4);
        await ReadyAndWaitAsync(human, 1);
        await WaitForCallsAsync(harness, gates, 2, 3, 4);

        Assert.Equal(1, CallsOf(gates, 2));
        Assert.Equal(0, Consulted(harness, 2));
    }

    /// <summary>A model taken away after Stop is gone when Start comes.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that lost its model is not consulted by Start.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Start consults the other seats and not this one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TakingTheModelAwayAfterStopKeepsItBuiltIn()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.Stop();
        harness.Session.Commanders.Change(new SeatId(2), Nothing());
        harness.Session.Commanders.Start();
        await WaitForCallsAsync(harness, gates, 2, 3, 4);
        await Task.Delay(200, TestContext.Current.CancellationToken);

        Assert.Equal(1, CallsOf(gates, 2));
    }

    /// <summary>A plan that was committed runs once, and the change counts from the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: Once its commander own plan is committed, that plan stays.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The plan of the turn is applied, and the seat is built-in in the next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ChangesAfterThePlanWasCommittedCountFromTheNextTurn()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);
        foreach (int seat in new[] { 2, 3, 4 })
        {
            gates.Release(seat);
        }

        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 1 && Consulted(harness, 3) == 1 && Consulted(harness, 4) == 1);
        harness.Session.Commanders.Change(new SeatId(2), Nothing());
        await Task.Delay(200, TestContext.Current.CancellationToken);
        await ReadyAndWaitAsync(human, 1);
        await WaitForCallsAsync(harness, gates, 2, 3, 4);
        await Task.Delay(200, TestContext.Current.CancellationToken);

        Assert.Equal(1, Consulted(harness, 2));
        Assert.Equal(1, CallsOf(gates, 2));
    }

    /// <summary>A model given to a built-in seat after its plan leads it from the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule in the other direction.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Seat 4 makes no call in turn 1 and one in turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AGivenModelLeadsABuiltInSeatFromTheNextTurn()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { LedSeats = new HashSet<int> { 2, 3 } });
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3);
        // The built-in commander's plan settles on the loop, and a change that came before it would count in this turn already.
        await harness.WaitUntilAsync(() => human.Received.OfType<SeatViewUpdate>().Any(update => SessionTestHarness.PhaseOf(update, 4) == SeatPhase.Ready));

        harness.Session.Commanders.Change(new SeatId(4), Setup());
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.Equal(0, CallsOf(gates, 4));
        gates.Release(2);
        gates.Release(3);
        await ReadyAndWaitAsync(human, 1);
        await WaitForCallsAsync(harness, gates, 1, 4);

        Assert.Equal(1, CallsOf(gates, 4));
    }

    /// <summary>Planning turns itself off when no active side has a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: Planning can be on only while an active AI side has a model and a key.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Planning is off after the only led seat loses its model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheLastSeatToLoseItsKeyTurnsPlanningOff()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { LedSeats = new HashSet<int> { 2 } });
        await WaitForCallsAsync(harness, gates, 1, 2);
        Assert.True(harness.Session.Commanders.PlanningOn);
        Assert.True(harness.Session.Commanders.AnySideHasModel);

        harness.Session.Commanders.Change(new SeatId(2), Nothing());
        // A cancellation may run its callbacks on another thread, so the call's end is waited for beside the switch.
        await harness.WaitUntilAsync(() => !harness.Session.Commanders.PlanningOn && gates.Cancelled.ContainsKey(2));

        Assert.False(harness.Session.Commanders.AnySideHasModel);
    }

    /// <summary>In Events mode a seat that Stop and Start reopened is consulted from its first decision.</summary>
    /// <remarks>
    /// <para>Purpose: A second evaluation would write to the state again and could decide against the call.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seat makes a second call and its plan is applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AConsultationBeginsAgainFromTheDecisionOfTheTurn()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { Mode = AgentWars.Core.Consultations.ConsultMode.Events });
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);

        harness.Session.Commanders.Stop();
        harness.Session.Commanders.Start();
        await WaitForCallsAsync(harness, gates, 2, 2, 3, 4);
        foreach (int seat in new[] { 2, 3, 4 })
        {
            gates.Release(seat);
        }

        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 1 && Consulted(harness, 3) == 1 && Consulted(harness, 4) == 1);
        await ReadyAndWaitAsync(human, 1);
    }

    /// <summary>A change of a seat that is out is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out can not change.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No call is made for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatIsOutCannotChange()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { Prepare = opening => KnockoutConsequences.Apply(opening.WithSeat(new SeatId(4), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(4)) });
        await WaitForCallsAsync(harness, gates, 1, 2, 3);

        harness.Session.Commanders.Change(new SeatId(4), Setup());
        await Task.Delay(200, TestContext.Current.CancellationToken);

        Assert.Equal(0, CallsOf(gates, 4));
    }

    /// <summary>A turn waits for a seat that Start reopened, though the human is Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Start must not let a Ready human resolve the turn on standing orders.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn stays at 1 until the seat answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReopenedSeatHoldsTheTurnForAReadyHuman()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, new ModelSessionSetup { PlanningOn = false });
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        harness.Session.Commanders.Start();
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await WaitForCallsAsync(harness, gates, 1, 2, 3, 4);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(1, harness.Match.State.TurnNumber);
        foreach (int seat in new[] { 2, 3, 4 })
        {
            gates.Release(seat);
        }

        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(1, Consulted(harness, 2));
    }

    /// <summary>The controls never throw for a match that has ended.</summary>
    /// <remarks>
    /// <para>Purpose: A client may press a button just as the match ends.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every call returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CallsAfterTheMatchEndedDoNotThrow()
    {
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates);
        await WaitForCallsAsync(harness, gates, 1, 2);
        await harness.StopAsync();
        Task finished = await Task.WhenAny(harness.Running, Task.Delay(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken));
        Assert.Same(harness.Running, finished);

        CommanderControls controls = harness.Session.Commanders;
        controls.Stop();
        controls.Start();
        controls.Cancel(new SeatId(2));
        controls.Change(new SeatId(2), Setup());
        controls.Describe(new SeatId(2), null, "Ace");
        Assert.NotNull(controls);
    }
}
