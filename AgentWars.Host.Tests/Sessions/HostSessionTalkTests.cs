using System.Collections.Concurrent;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the round of talks that precedes the orders of the model-led seats.</summary>
/// <remarks>
/// <para>Purpose: Proves that model-led seats talk before any of them is asked for orders, that a seat's failure costs only its own talk, that a round that never ends is cut off by the clock, that the turn waits for the consultations, and that stopping the host in the middle of a round ends cleanly.</para>
/// <para>When to use: Run with the session tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the matches are played on.</param>
public sealed class HostSessionTalkTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The reply of a seat that gives no orders.</summary>
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    /// <summary>Tells whether a request is a talk and not an orders call.</summary>
    /// <remarks>
    /// <para>Purpose: The fake service answers the two calls differently.</para>
    /// <para>When to use: In the scripts of the fake service.</para>
    /// <para>Expected outcome: True when the last message starts the diplomacy situation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static bool IsTalk(ChatRequest request) => Text(request, ^1).Contains("# Diplomacy: turn", StringComparison.Ordinal);

    /// <summary>Reads the text of one message of a request.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the scripts short.</para>
    /// <para>When to use: In the scripts of the fake service.</para>
    /// <para>Expected outcome: The content of the message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="index">Which message.</param>
    private static string Text(ChatRequest request, Index index) => request.Messages[index]["content"]!.GetValue<string>();

    /// <summary>Finds which seat a talk request belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: The system text names the side that the commander leads.</para>
    /// <para>When to use: In the scripts of the fake service.</para>
    /// <para>Expected outcome: The seat's number.</para>
    /// <para>Exceptions: An invalid operation exception when no seat is named.</para>
    /// </remarks>
    /// <param name="state">The state, for the sides' names.</param>
    /// <param name="request">The talk request.</param>
    private static int SeatOf(MatchState state, ChatRequest request) =>
        state.Seats.First(seat => seat.Kind == AgentWars.Core.Seats.SeatKind.Ai && Text(request, 0).Contains($"commander of {seat.Home.DisplayName} in", StringComparison.Ordinal)).Id.Number;

    /// <summary>Makes the reply of a seat that sends one message to the other model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases a talk that stores a message.</para>
    /// <para>When to use: In the scripts of the fake service.</para>
    /// <para>Expected outcome: A talk reply with one message and no stance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, for the codes.</param>
    /// <param name="from">The speaking seat's number.</param>
    /// <param name="to">The recipient's number.</param>
    private static ChatResult Says(MatchState state, int from, int to) =>
        FakeModelCalls.Text($$"""{"messages":[{"to":"{{state.Seats[to - 1].Code}}","text":"Greetings from {{from}}."}],"stances":[]}""");

    /// <summary>Two seats talk before either is asked for orders, and each sees the other's message.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the commander pool where a round precedes the consultations.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Both talk calls come before the first orders call, and the orders request of each seat holds what the other said.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoSeatsTalkBeforeEitherIsAskedForOrders()
    {
        MatchState? state = null;
        ConcurrentQueue<string> kinds = [];
        ConcurrentQueue<string> ordersPrompts = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (IsTalk(request))
            {
                kinds.Enqueue("talk");
                int seat = SeatOf(state!, request);
                return Task.FromResult(Says(state!, seat, seat == 2 ? 3 : 2));
            }

            kinds.Enqueue("orders");
            ordersPrompts.Enqueue(Text(request, ^1));
            return Task.FromResult(FakeModelCalls.Text(Orders));
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        state = harness.Match.State;

        await harness.WaitUntilAsync(() => ordersPrompts.Count >= 2);

        Assert.Equal(["talk", "talk", "orders", "orders"], kinds.Take(4));
        Assert.Contains(ordersPrompts, prompt => prompt.Contains("they said: \"Greetings from 2.\"", StringComparison.Ordinal));
        Assert.Contains(ordersPrompts, prompt => prompt.Contains("they said: \"Greetings from 3.\"", StringComparison.Ordinal));
    }

    /// <summary>A talk that throws, fails or cannot be read costs only that seat its talk.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of the pool about a talk that fails: the other seat's message still arrives, both seats get orders, and the match goes on.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Seat 3's message reaches seat 2, both seats are consulted on turn 1, and the human's Ready ends the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="failure">How the first seat's talk goes wrong.</param>
    [Theory]
    [InlineData("throws")]
    [InlineData("fails")]
    [InlineData("unreadable")]
    public async Task ASeatWhoseTalkGoesWrongDoesNotStopTheOthers(string failure)
    {
        MatchState? state = null;
        ConcurrentQueue<string> ordersPrompts = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (!IsTalk(request))
            {
                ordersPrompts.Enqueue(Text(request, ^1));
                return Task.FromResult(FakeModelCalls.Text(Orders));
            }

            if (SeatOf(state!, request) == 3)
            {
                return Task.FromResult(Says(state!, 3, 2));
            }

            return failure switch
            {
                "throws" => throw new InvalidOperationException("The transport broke."),
                "fails" => Task.FromResult(ChatResult.Failure("the model is down", 500)),
                _ => Task.FromResult(FakeModelCalls.Text("I have nothing to say { today")),
            };
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        state = harness.Match.State;
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Memory.LastConsultationTurn == 1 && harness.Match.State.Seats[2].Memory.LastConsultationTurn == 1);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Contains(ordersPrompts, prompt => prompt.Contains("they said: \"Greetings from 3.\"", StringComparison.Ordinal));
        Assert.DoesNotContain(ordersPrompts, prompt => prompt.Contains("Greetings from 2.", StringComparison.Ordinal));
    }

    /// <summary>A talk that never ends is cut off by the clock, and the seat still gets its orders call.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the round closing at its limit with a pending seat, under a clock moved by hand.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Nothing asks for orders before the clock reaches the limit, and afterwards both seats do, with the other seat's message in the request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ATalkThatNeverEndsIsCutOffByTheClock()
    {
        MatchState? state = null;
        var clock = new ManualTimeProvider();
        int hanging = 0;
        ConcurrentQueue<string> ordersPrompts = [];
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (!IsTalk(request))
            {
                ordersPrompts.Enqueue(Text(request, ^1));
                return FakeModelCalls.Text(Orders);
            }

            if (SeatOf(state!, request) == 3)
            {
                return Says(state!, 3, 2);
            }

            Interlocked.Increment(ref hanging);
            await Task.Delay(Timeout.Infinite, token);
            return FakeModelCalls.Text("never");
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true, Time = clock });
        state = harness.Match.State;
        await harness.WaitUntilAsync(() => Volatile.Read(ref hanging) == 1 && calls.Calls >= 2);

        Assert.Empty(ordersPrompts);
        clock.Advance(TalkRoundLimit);
        await harness.WaitUntilAsync(() => ordersPrompts.Count >= 2);

        Assert.Contains(ordersPrompts, prompt => prompt.Contains("they said: \"Greetings from 3.\"", StringComparison.Ordinal));
    }

    /// <summary>The time a round has.</summary>
    private static readonly TimeSpan TalkRoundLimit = AgentWars.Core.Talk.TalkRound.Limit;

    /// <summary>A human who is Ready before the talks end does not end the turn before the consultations settle.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a seat counts as busy from the start of the turn until its consultation settles, so a round of talks holds the turn.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The match stays on turn 1 while the talks are held, and reaches turn 2 once they are released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AReadyHumanWaitsForTheTalksAndTheConsultations()
    {
        var gate = new TaskCompletionSource();
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (!IsTalk(request))
            {
                return FakeModelCalls.Text(Orders);
            }

            await gate.Task.WaitAsync(token);
            return FakeModelCalls.Text("""{"messages":[],"stances":[]}""");
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await harness.WaitUntilAsync(() => calls.Calls >= 2);

        await Task.Delay(200, TestContext.Current.CancellationToken);
        int turnWhileHeld = harness.Match.State.TurnNumber;
        gate.SetResult();
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(1, turnWhileHeld);
    }

    /// <summary>A human's edit during the round and the talk's results are both in the state.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that a round only adds messages, and neither erases nor is erased by an edit made while it runs.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The human's standing order and the other seat's message are both present once the round has settled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEditDuringTheRoundAndTheTalkResultsAreBothKept()
    {
        MatchState? state = null;
        var gate = new TaskCompletionSource();
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (!IsTalk(request))
            {
                return FakeModelCalls.Text(Orders);
            }

            await gate.Task.WaitAsync(token);
            int seat = SeatOf(state!, request);
            return Says(state!, seat, seat == 2 ? 3 : 2);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        state = harness.Match.State;
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        AgentWars.Core.Views.MatchView opening = (await human.WaitForViewAsync(_ => true)).View;
        await harness.WaitUntilAsync(() => calls.Calls >= 2);
        AgentWars.Core.Movement.UnitMove move = TestPlans.FirstMove(opening, maps.Map);

        await human.SendAsync(new EditRequest(1, new AgentWars.Core.Edits.AssignOrderEdit(move.Unit, AgentWars.Core.Orders.StandingOrderType.March, move.To, null, null, [], null)));
        await human.WaitForViewAsync(update => update.View.Own.StandingOrders.Length == 1);
        gate.SetResult();
        await harness.WaitUntilAsync(() => harness.Match.State.Diplomacy.Messages.Length == 2);

        Assert.Single(harness.Match.State.StandingOrders, pair => pair.Value.Owner == AgentWars.Core.State.Owner.Of(new AgentWars.Core.Seats.SeatId(1)));
        Assert.Equal(2, harness.Match.State.Diplomacy.Messages.Length);
    }

    /// <summary>A line that an AI wrote to a player arrives before the turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The talk round is stored in the middle of the planning, and the player must read the line then and not only when the turn is over.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The human's client gets the line while the match is still on turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALineAnAiWroteToAPlayerArrivesBeforeTheTurnResolves()
    {
        MatchState? state = null;
        var calls = new FakeModelCalls((_, request, _) => Task.FromResult(IsTalk(request)
            ? FakeModelCalls.Text($$"""{"messages":[{"to":"{{state!.Seats[0].Code}}","text":"A word for the player."}],"stances":[]}""")
            : FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        state = harness.Match.State;
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        MessagesUpdate arrived = await human.WaitForAsync<MessagesUpdate>(update => update.Messages.Any(line => line.Text == "A word for the player."));

        Assert.Equal(1, harness.Match.State.TurnNumber);
        Assert.Equal(new SeatId(1), arrived.Messages[0].To);
    }

    /// <summary>A match with no model-led seat makes no model call, also with messages on.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that humans and scripted seats never talk through a model.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No call to the fake service across a whole turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMatchOfHumansMakesNoModelCall()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(maps.Map, "HH", calls, new ModelSessionSetup { Messages = true });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await second.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(0, calls.Calls);
    }

    /// <summary>Stopping the host during a round ends without an error.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that a stop cancels the round and awaits it with the consultations.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The session ends at once, and not by a fault.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task StoppingTheHostDuringARoundEndsWithoutAnError()
    {
        var calls = new FakeModelCalls(async (_, _, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return FakeModelCalls.Text("never");
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        await harness.WaitUntilAsync(() => calls.Calls >= 2);

        await harness.StopAsync();
        Task finished = await Task.WhenAny(harness.Running, Task.Delay(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken));

        Assert.Same(harness.Running, finished);
        Assert.False(harness.Running.IsFaulted && harness.Running.Exception!.InnerExceptions.Any(exception => exception is not OperationCanceledException));
    }

    /// <summary>A message from a player consults a seat that its policy leaves alone, and that seat gives orders without a talk.</summary>
    /// <remarks>
    /// <para>Purpose: In the events mode most turns call no model. A message must still be read on the next turn.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: At least one turn with an orders call and no talk call, and the prompt of each such call shows the message of the turn before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMessageConsultsASeatThatItsPolicyLeavesAlone()
    {
        const int Turns = 12;
        ModelSessionHarness? running = null;
        ConcurrentQueue<(int Turn, bool Talk, string Prompt)> asked = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            asked.Enqueue((running!.Match.State.TurnNumber, IsTalk(request), Text(request, ^1)));
            return Task.FromResult(FakeModelCalls.Text(IsTalk(request) ? """{"messages":[],"stances":[]}""" : Orders));
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HA", calls, new ModelSessionSetup { Messages = true, Mode = ConsultMode.Events, TurnLimit = Turns, Prepare = MarchesAlone });
        running = harness;
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        for (int turn = 1; turn < Turns; turn++)
        {
            await human.WaitForViewAsync(update => update.View.TurnNumber == turn);
            await human.SendAsync(new StageMessageRequest(turn, new SeatId(2), $"Sent on turn {turn}."));
            await human.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
        }

        await human.WaitForViewAsync(update => update.View.TurnNumber == Turns);
        (int Turn, bool Talk, string Prompt)[] ordersOnly = [.. asked.GroupBy(call => call.Turn).Where(group => !group.Any(call => call.Talk)).SelectMany(group => group)];

        Assert.NotEmpty(ordersOnly);
        Assert.All(ordersOnly, call => Assert.Contains($"Sent on turn {call.Turn - 1}.", call.Prompt, StringComparison.Ordinal));
    }

    /// <summary>Leaves the second seat with one unit that is on a long march.</summary>
    /// <remarks>
    /// <para>Purpose: The policy asks for a consultation when a unit has no order or the seat stands still, so a seat with one marching unit is left alone.</para>
    /// <para>When to use: In the case about a seat that its policy leaves alone.</para>
    /// <para>Expected outcome: One infantry unit of that seat with a march to the farthest hex within reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    private MatchState MarchesAlone(MatchState state)
    {
        var seat = new SeatId(2);
        MatchUnit unit = state.Units.First(candidate => candidate.Owner == Owner.Of(seat) && candidate.Type == UnitType.Infantry);
        HexCell target = CampaignLand.Steps(maps.Map, [unit.Cell], 40).OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).First().Key;
        EditResult assigned = SeatEdits.Apply(maps.Map, state with { Units = [.. state.Units.Where(candidate => candidate.Owner != unit.Owner), unit] }, seat, new AssignOrderEdit(unit.Id, StandingOrderType.March, target, null, null, [], null));
        Assert.Null(assigned.Refusal);
        return assigned.State;
    }

    /// <summary>A player who drops and comes back during a round of talks finds the turn as it was and plays on.</summary>
    /// <remarks>
    /// <para>Purpose: The round runs beside the loop, so a lost connection must not end it or cost its results.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The same turn and its own line after the return, and the next turn once the round is over and the player is Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayerWhoDropsAndReturnsDuringARoundPlaysOn()
    {
        MatchState? state = null;
        var gate = new TaskCompletionSource();
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (!IsTalk(request))
            {
                return FakeModelCalls.Text(Orders);
            }

            await gate.Task.WaitAsync(token);
            return Says(state!, SeatOf(state!, request), 1);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true });
        state = harness.Match.State;
        TestClient gone = await harness.ConnectSeatedClientAsync(1);
        await gone.WaitForViewAsync(_ => true);
        await harness.WaitUntilAsync(() => calls.Calls >= 2);

        await gone.DisposeAsync();
        TestClient back = await ReclaimAsync(harness);
        gate.SetResult();
        await back.WaitForAsync<MessagesUpdate>(update => update.Messages.Any(line => line.Text.StartsWith("Greetings from", StringComparison.Ordinal)));
        await back.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await back.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.Equal(2, harness.Match.State.Diplomacy.Messages.Length);
    }

    /// <summary>A scripted seat beside a seat led by a model takes no part in the talks.</summary>
    /// <remarks>
    /// <para>Purpose: Only a model talks. A scripted seat has no key, so a call for it would be a fault.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: One talk call and one orders call, both of the seat that the model leads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AScriptedSeatMakesNoModelCall()
    {
        MatchState? state = null;
        ConcurrentQueue<string> systems = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            systems.Enqueue(Text(request, 0));
            return Task.FromResult(FakeModelCalls.Text(IsTalk(request) ? """{"messages":[],"stances":[]}""" : Orders));
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true, LedSeats = new HashSet<int> { 2 } });
        state = harness.Match.State;
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[1].Memory.LastConsultationTurn == 1);

        Assert.Equal(2, systems.Count);
        Assert.DoesNotContain(systems, text => text.Contains($"commander of {state.Seats[2].Home.DisplayName} in", StringComparison.Ordinal));
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await human.WaitForViewAsync(update => update.View.TurnNumber == 2);
    }

    /// <summary>Claims the first seat again after its client left.</summary>
    /// <remarks>
    /// <para>Purpose: The host frees the seat only when it has noticed that the connection ended, so the first claims may be refused.</para>
    /// <para>When to use: After a client was disposed.</para>
    /// <para>Expected outcome: A client that holds the seat. The limit of the harness ends a wait that goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="harness">The session.</param>
    private static async Task<TestClient> ReclaimAsync(ModelSessionHarness harness)
    {
        while (true)
        {
            TestClient client = await harness.ConnectSeatedClientAsync(1);
            if (await client.WaitForAsync<HostMessage>(message => message is SeatViewUpdate or RequestRejected) is SeatViewUpdate)
            {
                return client;
            }

            await client.DisposeAsync();
        }
    }
}
