using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks the status, the cost and the activity of the commanders.</summary>
/// <remarks>
/// <para>Purpose: The Command tab needs each AI side state, its cost, its tool uses, and the lines of the activity log. They reach the client through one news queue.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The queue keeps order and drops the oldest when it is full. The states follow a seat through its turn, costs do not mix, and no item holds a key or text of a reply.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderStatusTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The AI seats of the sessions here.</summary>
/// <remarks>
/// <para>Purpose: Shared by the tests that look at every AI seat.</para>
/// <para>When to use: By the tests.</para>
/// <para>Expected outcome: Seats 2 to 4.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
private static readonly int[] AiSeats = [2, 3, 4];

/// <summary>Reads everything that waits in a news queue.</summary>
    /// <remarks>
    /// <para>Purpose: The tests look at what a client would have read.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The items in order. The queue is empty afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="news">The queue.</param>
    private static List<CommanderNewsItem> Drain(CommanderNews news)
    {
        List<CommanderNewsItem> items = [];
        while (news.TryRead(out CommanderNewsItem? item))
        {
            items.Add(item!);
        }

        return items;
    }

    /// <summary>Finds the newest status of a seat in a list of items.</summary>
    /// <remarks>
    /// <para>Purpose: The client shows the last status it read for each seat.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The newest status, or null when none was posted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The items read so far.</param>
    /// <param name="seat">The seat number.</param>
    private static CommanderStatus? Latest(IEnumerable<CommanderNewsItem> items, int seat) =>
        items.Where(item => item.Kind == CommanderNewsKind.Status && item.Seat == new SeatId(seat)).Select(item => item.Status).LastOrDefault();

    /// <summary>Starts a session of one human and three AI seats that report to a queue.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of the session tests here.</para>
    /// <para>When to use: As the first line of a session test.</para>
    /// <para>Expected outcome: A harness whose calls the gates hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates.</param>
    /// <param name="news">The queue.</param>
    /// <param name="setup">Changes to the setup.</param>
    private ModelSessionHarness Start(HeldModelCalls gates, CommanderNews news, ModelSessionSetup? setup = null) => gates.Start(maps.Map, "HAAA", (setup ?? new ModelSessionSetup()) with { News = news });

    /// <summary>Waits until a seat has made a number of calls.</summary>
    /// <remarks>
    /// <para>Purpose: The commands are sent once the seats plan.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Every given seat has made the calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="gates">The gates.</param>
    /// <param name="seats">The seat numbers.</param>
    private static Task WaitForCallsAsync(ModelSessionHarness harness, HeldModelCalls gates, params int[] seats) =>
        harness.WaitUntilAsync(() => seats.All(seat => gates.Held.TryGetValue(seat, out List<TaskCompletionSource<ChatResult>>? list) && list.Count >= 1));

    /// <summary>Reads the turn that a seat last consulted its model.</summary>
    /// <remarks>
    /// <para>Purpose: A plan that was applied leaves its turn in the seat memory.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: 0 for a seat whose model plan was never applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The harness.</param>
    /// <param name="seat">The seat number.</param>
    private static int Consulted(ModelSessionHarness harness, int seat) => harness.Match.State.Seats[seat - 1].Memory.LastConsultationTurn;

    /// <summary>The queue gives items back in order.</summary>
    /// <remarks>
    /// <para>Purpose: The client replays what happened.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Three lines come back in order and then the queue is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NewsComesOutInTheOrderItWasPosted()
    {
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);

        board.Line(null, "one", false);
        board.Line(new SeatId(2), "two", true);
        board.Stopped("three");

        List<CommanderNewsItem> items = Drain(news);
        Assert.Equal(["one", "two", "three"], items.Select(item => item.Text));
        Assert.Equal([CommanderNewsKind.Line, CommanderNewsKind.Line, CommanderNewsKind.Stopped], items.Select(item => item.Kind));
        Assert.True(items[1].IsError);
        Assert.False(news.TryRead(out _));
        await Task.CompletedTask;
    }

    /// <summary>A client that does not read keeps at most 10,000 items.</summary>
    /// <remarks>
    /// <para>Purpose: Memory must stay bounded, and the log must say that it lost lines.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The oldest five are dropped, one line says so, and the newest 10,000 follow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFullQueueDropsTheOldestAndSaysSo()
    {
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);

        for (int index = 1; index <= CommanderNews.Limit + 5; index++)
        {
            board.Line(null, $"line {index}", false);
        }

        List<CommanderNewsItem> items = Drain(news);
        Assert.Equal(CommanderNews.Limit + 1, items.Count);
        Assert.Equal("5 older entries of the activity log were dropped because they were not read.", items[0].Text);
        Assert.Equal("line 6", items[1].Text);
        Assert.Equal($"line {CommanderNews.Limit + 5}", items[^1].Text);
        await Task.CompletedTask;
    }

    /// <summary>Tool counts follow the present round.</summary>
    /// <remarks>
    /// <para>Purpose: They go to zero when the first commander of a round starts, as in the reference.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Two planning uses and one other count, then nothing after the round begins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ToolUsesAreCountedByGroupAndResetWhenARoundBegins()
    {
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);
        var watcher = new SeatWatcher(new SeatId(2), board);

        watcher.ToolUsed("planning");
        watcher.ToolUsed("planning");
        watcher.ToolUsed("economy");
        CommanderStatus? counted = Latest(Drain(news), 2);
        board.BeginRound();
        CommanderStatus? reset = Latest(Drain(news), 2);

        Assert.Equal(2, counted!.ToolCounts["planning"]);
        Assert.Equal(1, counted.ToolCounts["economy"]);
        Assert.Empty(reset!.ToolCounts);
        await Task.CompletedTask;
    }

    /// <summary>Each seat adds up its own costs, and a call without a cost adds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The cost readout is for one commander.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Seat 2 has 0.30 and seat 3 has 0.10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task CostsOfTwoSeatsDoNotMix()
    {
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);
        var two = new SeatWatcher(new SeatId(2), board);
        var three = new SeatWatcher(new SeatId(3), board);

        two.CallFinished(0.25);
        three.CallFinished(0.10);
        two.CallFinished(0.05);
        two.CallFinished(null);

        List<CommanderNewsItem> items = Drain(news);
        Assert.Equal(0.30, Latest(items, 2)!.CostUsd, 6);
        Assert.Equal(0.10, Latest(items, 3)!.CostUsd, 6);
        await Task.CompletedTask;
    }

    /// <summary>Setting the same state twice posts one status.</summary>
    /// <remarks>
    /// <para>Purpose: The client is not woken for nothing.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One status item for two identical sets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStatusThatDidNotChangePostsNothing()
    {
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);

        board.Set(new SeatId(2), CommanderState.BuiltIn, false);
        board.Set(new SeatId(2), CommanderState.BuiltIn, false);

        Assert.Single(Drain(news));
        await Task.CompletedTask;
    }

    /// <summary>The line about a model without tools is written once for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes it the first time that the model is consulted.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One line for seat 2 and one for seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheNoToolsLineIsShownOnceForASeat()
    {
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);

        foreach (int seat in new[] { 2, 2, 3, 2 })
        {
            new SeatWatcher(new SeatId(seat), board).LineWritten(AgentWars.Core.Consultations.Consultation.NoToolsText, false);
        }

        Assert.Equal(2, Drain(news).Count);
        await Task.CompletedTask;
    }

    /// <summary>A seat is planning with a start time, and ready with its cost after it answers.</summary>
    /// <remarks>
    /// <para>Purpose: The Command tab shows the state, the clock and the cost.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Planning at first, Ready after the release, and the cost of one call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheStatusFollowsASeatThroughItsPlanAndKeepsItsCost()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls { Cost = 0.25 };
        await using ModelSessionHarness harness = Start(gates, news);
        await WaitForCallsAsync(harness, gates, 2, 3, 4);
        List<CommanderNewsItem> items = Drain(news);
        CommanderStatus planning = Latest(items, 2)!;
        Assert.Equal(CommanderState.Planning, planning.State);
        Assert.True(planning.ModelLed);
        Assert.NotNull(planning.PlanningSince);

        gates.Release(2);
        await harness.WaitUntilAsync(() => Consulted(harness, 2) == 1);
        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return Latest(items, 2) is { State: CommanderState.Ready, CostUsd: > 0.2 };
        });

        Assert.Equal(0.25, Latest(items, 2)!.CostUsd, 6);
        Assert.Equal(0.0, Latest(items, 3)!.CostUsd, 6);
        Assert.Equal(CommanderState.Planning, Latest(items, 3)!.State);
    }

    /// <summary>A seat without a model is BuiltIn and a seat that is out is Out.</summary>
    /// <remarks>
    /// <para>Purpose: Every AI side has one of the six states.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Seat 2 is planning and names its model, seat 3 is BuiltIn with no model and seat 4 is Out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABuiltInSeatAndASeatThatIsOutAreShownAsSuch()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, news, new ModelSessionSetup
        {
            LedSeats = new HashSet<int> { 2 },
            Prepare = opening => KnockoutConsequences.Apply(opening.WithSeat(new SeatId(4), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(4)),
        });
        await WaitForCallsAsync(harness, gates, 2);

        List<CommanderNewsItem> items = Drain(news);
        Assert.Equal(CommanderState.Planning, Latest(items, 2)!.State);
        Assert.Equal(CommanderState.BuiltIn, Latest(items, 3)!.State);
        Assert.False(Latest(items, 3)!.ModelLed);
        Assert.False(string.IsNullOrEmpty(Latest(items, 2)!.Model));
        Assert.Null(Latest(items, 3)!.Model);
        Assert.Equal(CommanderState.Out, Latest(items, 4)!.State);
    }

    /// <summary>A led seat shows StandingOrders while planning is off.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says that the standing orders play.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: All three seats have that state and make no call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WithPlanningOffASeatShowsStandingOrders()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, news, new ModelSessionSetup { PlanningOn = false });
        List<CommanderNewsItem> items = [];
        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return AiSeats.All(seat => Latest(items, seat) is { State: CommanderState.StandingOrders });
        });

        Assert.Empty(gates.Started);
    }

    /// <summary>A model that does not answer in the deadline is TimedOut with the turn and the wait.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says in which turn the commander ran out of time and for how long it waited.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The state is TimedOut, with turn 1 and a wait of at least the deadline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ATimeOutShowsTheTurnAndTheWait()
    {
        var clock = new ManualTimeProvider();
        var news = new CommanderNews();
        var gates = new HeldModelCalls { HonorToken = false };
        await using ModelSessionHarness harness = Start(gates, news, new ModelSessionSetup { Time = clock, LedSeats = new HashSet<int> { 2 } });
        await WaitForCallsAsync(harness, gates, 2);
        await harness.WaitUntilAsync(() => clock.WaitingTimers > 0);

        clock.Advance(AgentWars.Core.Commanders.CommanderPool.ModelDeadline);
        List<CommanderNewsItem> items = [];
        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return Latest(items, 2) is { State: CommanderState.TimedOut };
        });

        CommanderStatus status = Latest(items, 2)!;
        Assert.Equal(1, status.TimedOutTurn);
        Assert.True(status.Waited >= AgentWars.Core.Commanders.CommanderPool.ModelDeadline);
    }

    /// <summary>The first Stop writes the reference sentence and a second one writes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A stop that aborted nothing does not add a line.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One Stopped item for two Stops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StopWritesItsSentenceOnlyWhenItEndedACall()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, news);
        await WaitForCallsAsync(harness, gates, 2, 3, 4);

        harness.Session.Commanders.Stop();
        await harness.WaitUntilAsync(() => !harness.Session.Commanders.PlanningOn);
        harness.Session.Commanders.Stop();
        await Task.Delay(300, TestContext.Current.CancellationToken);

        CommanderNewsItem stopped = Assert.Single(Drain(news), item => item.Kind == CommanderNewsKind.Stopped);
        Assert.Equal("Opponent planning stopped: Stop was turned off.", stopped.Text);
    }

    /// <summary>A change that ended a call says that the model changed.</summary>
    /// <remarks>
    /// <para>Purpose: The same sentence serves a change of effort, provider or key.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One Stopped item with the reference sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AChangeWritesTheModelChangedSentence()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, news);
        await WaitForCallsAsync(harness, gates, 2, 3, 4);

        harness.Session.Commanders.Change(new SeatId(2), new CommanderSetup(new ApiKey("test-key-other"), "test/other", null, ProviderSort.Throughput));
        List<CommanderNewsItem> items = [];
        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return items.Any(item => item.Kind == CommanderNewsKind.Stopped);
        });

        Assert.Equal("Opponent planning stopped: the model changed.", items.Single(item => item.Kind == CommanderNewsKind.Stopped).Text);
    }

    /// <summary>Cancelling one commander writes the short sentence.</summary>
    /// <remarks>
    /// <para>Purpose: It is the reference line for a stop with no other cause.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One Stopped item that reads Opponent planning stopped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelOfOneCommanderWritesTheShortSentence()
    {
        var news = new CommanderNews();
        var gates = new HeldModelCalls();
        await using ModelSessionHarness harness = Start(gates, news);
        await WaitForCallsAsync(harness, gates, 2, 3, 4);

        await harness.Session.CancelCommanderAsync(new SeatId(3));
        List<CommanderNewsItem> items = [];
        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return items.Any(item => item.Kind == CommanderNewsKind.Stopped);
        });

        Assert.Equal("Opponent planning stopped.", items.Single(item => item.Kind == CommanderNewsKind.Stopped).Text);
        Assert.Equal(CommanderState.StandingOrders, Latest(items, 3)!.State);
    }

    /// <summary>A provider error that repeats the key is redacted before it reaches the queue.</summary>
    /// <remarks>
    /// <para>Purpose: No key may reach a log line, a status or a screen.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The error line is there and the key text is in no item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnErrorThatRepeatsTheKeyReachesNoItem()
    {
        var news = new CommanderNews();
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(ChatResult.Failure("API error: the key test-key-not-real was refused", 401)));
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { News = news });
        List<CommanderNewsItem> items = [];

        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return items.Any(item => item.Kind == CommanderNewsKind.Line && item.IsError);
        });

        Assert.All(items, item => Assert.DoesNotContain("test-key-not-real", item.Text ?? string.Empty, StringComparison.Ordinal));
    }

    /// <summary>The text of a reply is in no item.</summary>
    /// <remarks>
    /// <para>Purpose: A line may hold a count or a fixed sentence, never what a commander wrote.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A reply with a marker leaves the marker out of every item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoItemHoldsTheTextOfAReply()
    {
        var news = new CommanderNews();
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text("MARKER-REPLY-TEXT { not orders")));
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { News = news });
        List<CommanderNewsItem> items = [];

        await harness.WaitUntilAsync(() =>
        {
            items.AddRange(Drain(news));
            return items.Any(item => item.Kind == CommanderNewsKind.Line && item.IsError);
        });

        Assert.All(items, item => Assert.DoesNotContain("MARKER-REPLY-TEXT", item.Text ?? string.Empty, StringComparison.Ordinal));
    }
}
