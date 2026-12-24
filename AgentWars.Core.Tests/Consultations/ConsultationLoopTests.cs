using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Covers the rounds of a consultation with scripted replies.</summary>
/// <remarks>
/// <para>Purpose: Proves the round cap, the final round, the repair, the unusable-reply retries, the wall-clock budget, the disabled tools and the cancellation, as the reference's own tests do.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes. No case reaches a network.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultationLoopTests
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
    /// <para>When to use: As the model argument of the consultation.</para>
    /// <para>Expected outcome: The model test/model with a fake key, no effort and the throughput provider sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    /// <summary>The facts of a model that supports tools and tool choice.</summary>
    /// <remarks>
    /// <para>Purpose: The default that a test changes only when it studies a model that lacks something.</para>
    /// <para>When to use: As the facts of the scripted model service.</para>
    /// <para>Expected outcome: The baseline request profile, with no joined opening message and no earlier refusal of structured output.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ModelFacts Baseline = new(RequestProfile.Baseline, false, false);

    /// <summary>Starts the Europe match and picks its first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same position to consult in.</para>
    /// <para>When to use: At the start of RunAsync.</para>
    /// <para>Expected outcome: The map, the state at the opening and the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, SeatId Seat) Opening()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return (map, start, start.Seats[0].Id);
    }

    /// <summary>Prepares the workspace of a seat with the orders tools on.</summary>
    /// <remarks>
    /// <para>Purpose: The workspace holds the state that the tools change during a consultation.</para>
    /// <para>When to use: By RunAsync.</para>
    /// <para>Expected outcome: A workspace on the given state for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat that is consulted.</param>
    private static ConsultWorkspace Workspace(GameMap map, MatchState state, SeatId seat) => new(map, ConsultPreparation.Prepare(map, state, seat, true), seat);

    /// <summary>Makes a successful reply that holds text and no tool call.</summary>
    /// <remarks>
    /// <para>Purpose: The usual way to script a final answer.</para>
    /// <para>When to use: In the reply functions of the tests.</para>
    /// <para>Expected outcome: A successful result with that content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The text of the reply.</param>
    private static ChatResult Text(string content) => ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true });

    /// <summary>Makes a successful reply that asks for one tool.</summary>
    /// <remarks>
    /// <para>Purpose: Scripts a tool round.</para>
    /// <para>When to use: In the reply functions of the tests.</para>
    /// <para>Expected outcome: A successful result with one tool call of that name, arguments and id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The tool to call.</param>
    /// <param name="arguments">The arguments as JSON text.</param>
    /// <param name="id">The id of the call.</param>
    private static ChatResult Tool(string name, string arguments = "{}", string id = "call_0") =>
        ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall(id, name, arguments)], HasMessage = true });

    /// <summary>Makes a successful reply with neither text nor a tool call.</summary>
    /// <remarks>
    /// <para>Purpose: Scripts an unusable reply.</para>
    /// <para>When to use: In the tests of the retries.</para>
    /// <para>Expected outcome: A successful result whose message is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChatResult Empty() => ChatResult.Success(new ChatCompletion { HasMessage = true });

    /// <summary>Runs one consultation of the opening seat against scripted replies.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests one way to build the position, the scripted service and the consultation.</para>
    /// <para>When to use: In nearly every test.</para>
    /// <para>Expected outcome: The result of the consultation, the scripted service with the requests it saw and the workspace that the consultation used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reply">Makes the reply from the zero-based number of the call and the request.</param>
    /// <param name="settings">The consultation settings, or the defaults.</param>
    /// <param name="time">The clock, or the system clock.</param>
    /// <param name="facts">The facts of the model, or the baseline.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    private static async Task<(ConsultResult Result, ScriptedModelCalls Calls, ConsultWorkspace Workspace)> RunAsync(Func<int, ChatRequest, ChatResult> reply, ConsultSettings? settings = null, TimeProvider? time = null, ModelFacts? facts = null, CancellationToken cancellationToken = default)
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultWorkspace workspace = Workspace(map, state, seat);
        var calls = new ScriptedModelCalls(facts ?? Baseline, reply);
        ConsultResult result = await new Consultation(calls, time, new Random(1)).RunAsync(workspace, Model, settings ?? new ConsultSettings(), cancellationToken);
        return (result, calls, workspace);
    }

    /// <summary>Reads whether the seat's memory says the tool limit was exceeded.</summary>
    /// <remarks>
    /// <para>Purpose: The limit is stored in the memory so the next consultation can mention it.</para>
    /// <para>When to use: In the tests of the round cap.</para>
    /// <para>Expected outcome: True when the flag is set for the workspace's seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace after the consultation.</param>
    private static bool LimitFlag(ConsultWorkspace workspace) => workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.ToolLimitExceeded;

    /// <summary>A final answer in the first round finishes the consultation after one call.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the simplest path and the memory it leaves.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is Finished with orders, one request was made, the limit flag is off and the last consultation turn is the turn of the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinalReplyInTheFirstRoundFinishesTheConsultation()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace workspace) = await RunAsync((_, _) => Text(Orders), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.NotNull(result.Outcome);
        Assert.Single(calls.Requests);
        Assert.False(LimitFlag(workspace));
        Assert.Equal(workspace.View.State.TurnNumber, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.LastConsultationTurn);
    }

    /// <summary>After twenty tool rounds the model gets one more round in which it may not call tools.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the round cap of the reference and the message that announces the last round.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: 21 requests. The last has the tool choice none, the used-all-rounds message and still lists the tools. The limit flag is set, the planning count and the tool rounds are 20, and the final orders round is in the fallbacks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwentyToolRoundsAreFollowedByOneFinalRoundWithoutTools()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace workspace) = await RunAsync((index, _) => index < 20 ? Tool("check_distance", """{"from":"CJ","to":"CK"}""", $"call_{index}") : Text(Orders), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(21, calls.Requests.Count);
        ChatRequest last = calls.Requests[^1];
        Assert.Equal(ToolChoice.None, last.ToolChoice);
        Assert.NotNull(last.Tools);
        Assert.StartsWith("You have used all 20 tool rounds", (string?)last.Messages[^1]["content"], StringComparison.Ordinal);
        Assert.True(LimitFlag(workspace));
        Assert.Equal(20, result.ToolCounts["planning"]);
        Assert.Equal(20, result.Telemetry.ToolRounds);
        Assert.Contains(ConsultFallback.FinalOrdersRound, result.Telemetry.Fallbacks);
    }

    /// <summary>A model that asks for a tool even in the final round ends the consultation with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Guards what happens when the model never answers.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is BudgetExceeded and still a success, with no orders, after 21 requests. The limit flag is set and the last consultation turn is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AToolCallInTheFinalRoundEndsWithNoOrdersAndRemembersTheLimit()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace workspace) = await RunAsync((index, _) => Tool("check_distance", """{"from":"CJ","to":"CK"}""", $"call_{index}"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.BudgetExceeded, result.Kind);
        Assert.True(result.Success);
        Assert.Null(result.Outcome);
        Assert.Equal(21, calls.Requests.Count);
        Assert.True(LimitFlag(workspace));
        Assert.Equal(workspace.View.State.TurnNumber, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.LastConsultationTurn);
    }

    /// <summary>For a model that cannot take a tool choice, the final round offers no tools.</summary>
    /// <remarks>
    /// <para>Purpose: Without the tool choice setting, the only way to forbid tools is to leave them out.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The first twenty requests carry no tool choice. The twenty-first has no tools and no tool choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinalRoundWithoutToolChoiceSupportOffersNoTools()
    {
        ModelFacts noChoice = new(RequestProfile.Baseline with { ToolChoice = false }, false, false);
        (ConsultResult _, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) => index < 20 ? Tool("check_distance", """{"from":"CJ","to":"CK"}""", $"call_{index}") : Text(Orders), facts: noChoice, cancellationToken: TestContext.Current.CancellationToken);

        Assert.All(calls.Requests.Take(20), request => Assert.Null(request.ToolChoice));
        Assert.Null(calls.Requests[20].Tools);
        Assert.Null(calls.Requests[20].ToolChoice);
    }

    /// <summary>Two empty replies are retried, and the second retry adds a corrective message.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the retry policy for replies with neither text nor a tool call.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Three requests. The second has as many messages as the first, the third has one more that starts with the corrective text, the fallbacks list two malformed completions and the tool rounds count 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnUnusableReplyIsRetriedTwiceAndTheSecondRetryAddsACorrectiveMessage()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) => index < 2 ? Empty() : Text(Orders), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(3, calls.Requests.Count);
        Assert.Equal(calls.Requests[0].Messages.Length, calls.Requests[1].Messages.Length);
        Assert.Equal(calls.Requests[0].Messages.Length + 1, calls.Requests[2].Messages.Length);
        Assert.StartsWith("Your previous reply contained neither a tool call nor any text content", (string?)calls.Requests[2].Messages[^1]["content"], StringComparison.Ordinal);
        Assert.Equal([ConsultFallback.MalformedCompletion, ConsultFallback.MalformedCompletion], result.Telemetry.Fallbacks);
        Assert.Equal(3, result.Telemetry.ToolRounds);
    }

    /// <summary>Empty replies that never stop fail the consultation with the reference's error text.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the end of the retries.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is Failed with the exact unusable-reply error, after three requests.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnUnusableReplyThatKeepsComingFailsWithTheReferencesText()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((_, _) => Empty(), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.Equal("AI returned an unusable reply (no tool call and no content) after retries. Please try again.", result.Error);
        Assert.Equal(3, calls.Requests.Count);
    }

    /// <summary>The corrective message names what the answer should be for each kind of expected reply.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the wording of the corrective message, which the reference changes by the expected answer.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The tool-call kind asks for a well-formed tool call, the orders kind does not say exactly one of, and the combined kind asks for exactly one of a tool call or final orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCorrectiveMessageNamesTheShapeOfTheAnswer()
    {
        Assert.Contains("a single well-formed tool call", MalformedCompletion.Corrective("toolCall"), StringComparison.Ordinal);
        Assert.DoesNotContain("exactly one of", MalformedCompletion.Corrective("orders"), StringComparison.Ordinal);
        Assert.Contains("exactly one of: a single well-formed tool call, or your final orders", MalformedCompletion.Corrective("toolCallOrOrders"), StringComparison.Ordinal);
    }

    /// <summary>A final reply that is not JSON is repaired with one more call that offers no tools.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the repair round.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Two requests. The repair has no tools and the tool choice none, repeats the bad reply as the assistant message, ends with the not-parseable-JSON message, and the parse repair fallback is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnUnreadableReplyIsRepairedOnceWithoutTools()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) => Text(index == 0 ? "I will hold the line." : Orders), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(2, calls.Requests.Count);
        ChatRequest repair = calls.Requests[1];
        Assert.Null(repair.Tools);
        Assert.Equal(ToolChoice.None, repair.ToolChoice);
        Assert.Equal("assistant", (string?)repair.Messages[^2]["role"]);
        Assert.Equal("I will hold the line.", (string?)repair.Messages[^2]["content"]);
        Assert.StartsWith("Your previous response was not parseable JSON.", (string?)repair.Messages[^1]["content"], StringComparison.Ordinal);
        Assert.Contains(ConsultFallback.ParseRepair, result.Telemetry.Fallbacks);
    }

    /// <summary>A repair that is still not JSON fails the consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the repair is tried only once.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is Failed with the could-not-parse error after two requests, and no consultation turn is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnUnreadableRepairFailsTheConsultation()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace workspace) = await RunAsync((_, _) => Text("no json at all"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.Equal("Invalid response: could not parse orders", result.Error);
        Assert.Equal(2, calls.Requests.Count);
        Assert.Equal(0, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.LastConsultationTurn);
    }

    /// <summary>A failed call fails the consultation and keeps the service's reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the error of the model service reaches the caller.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is Failed, the error is the text of the failure and there are no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedCallFailsTheConsultationWithItsReason()
    {
        (ConsultResult result, ScriptedModelCalls _, ConsultWorkspace _) = await RunAsync((_, _) => ChatResult.Failure("OpenRouter said no", 500), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.Equal("OpenRouter said no", result.Error);
        Assert.Null(result.Outcome);
    }

    /// <summary>No round starts once the wall-clock budget is spent.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the ten-minute limit with a clock that the test moves by hand.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is WallClock with the wall-clock text, after a single request, and the telemetry marks the budget as exceeded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARoundIsNotStartedAfterTheWallClockBudget()
    {
        var clock = new StepClock();
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) =>
        {
            clock.Advance(TimeSpan.FromMinutes(11));
            return Tool("check_distance", """{"from":"CJ","to":"CK"}""", $"call_{index}");
        }, time: clock, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.WallClock, result.Kind);
        Assert.Equal(Consultation.WallClockText, result.Error);
        Assert.Single(calls.Requests);
        Assert.True(result.Telemetry.WallClockExceeded);
    }

    /// <summary>A call to a tool that the enabled groups do not hold gets an error answer and is not counted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a model cannot use a tool outside its groups.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The consultation finishes, the planning count stays at 0 and the tool message says that check_distance is disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AToolThatIsNotEnabledGetsAnErrorAndNoCount()
    {
        ImmutableArray<string> groups = ["memory"];
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) => index == 0 ? Tool("check_distance", """{"from":"CJ","to":"CK"}""") : Text(Orders), new ConsultSettings { EnabledGroups = groups, UsePrecomputation = false }, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(0, result.ToolCounts["planning"]);
        JsonObject answer = Assert.IsType<JsonObject>(calls.Requests[1].Messages[^1]);
        Assert.Equal("tool", (string?)answer["role"]);
        Assert.Equal("""{"status":"error","error":"Tool check_distance is disabled."}""", (string?)answer["content"]);
    }

    /// <summary>A token that is canceled before the start ends the consultation without a call.</summary>
    /// <remarks>
    /// <para>Purpose: Guards early cancellation.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is Cancelled with the text Cancelled, and no request was made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACanceledTokenEndsTheConsultationBeforeAnyCall()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((_, _) => Text(Orders), cancellationToken: source.Token);

        Assert.Equal(ConsultOutcomeKind.Cancelled, result.Kind);
        Assert.Equal("Cancelled", result.Error);
        Assert.Empty(calls.Requests);
    }

    /// <summary>A cancellation during a call ends the consultation as canceled and stores nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a canceled call is not treated as a failure.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The outcome is Cancelled and the seat's last consultation turn stays 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelDuringACallEndsTheConsultationAsCanceled()
    {
        using var source = new CancellationTokenSource();
        (ConsultResult result, ScriptedModelCalls _, ConsultWorkspace workspace) = await RunAsync((_, _) =>
        {
            source.Cancel();
            throw new OperationCanceledException(source.Token);
        }, cancellationToken: source.Token);

        Assert.Equal(ConsultOutcomeKind.Cancelled, result.Kind);
        Assert.Equal(0, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.LastConsultationTurn);
    }

    /// <summary>Each request carries the response schema and the tools, and no message holds the key.</summary>
    /// <remarks>
    /// <para>Purpose: Guards what is sent to the model and that the key stays out of the messages.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: One request with a response format, tools, the tool choice auto, and messages that do not contain the key text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheRequestsCarryTheSchemaAndNeverTheKey()
    {
        (ConsultResult _, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((_, _) => Text(Orders), cancellationToken: TestContext.Current.CancellationToken);

        ChatRequest request = Assert.Single(calls.Requests);
        Assert.NotNull(request.ResponseFormat);
        Assert.NotNull(request.Tools);
        Assert.Equal(ToolChoice.Auto, request.ToolChoice);
        Assert.DoesNotContain("test-key-not-real", request.Messages.Select(message => message.ToJsonString()).Aggregate(string.Concat), StringComparison.Ordinal);
    }

    /// <summary>A model that cannot call tools is asked with no tools and no tool choice.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the profile flag that turns tools off.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The consultation finishes and the first request has no tools and no tool choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AModelWithoutToolCallsIsAskedWithNoTools()
    {
        ModelFacts noTools = new(RequestProfile.Baseline with { ToolCalling = false }, false, false);
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((_, _) => Text(Orders), facts: noTools, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Null(calls.Requests[0].Tools);
        Assert.Null(calls.Requests[0].ToolChoice);
    }
}
