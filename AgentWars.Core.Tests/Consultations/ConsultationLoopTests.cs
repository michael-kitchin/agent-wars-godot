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
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private static readonly SeatModel Model = new(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);

    private static readonly ModelFacts Baseline = new(RequestProfile.Baseline, false, false);

    private static (GameMap Map, MatchState State, SeatId Seat) Opening()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return (map, start, start.Seats[0].Id);
    }

    private static ConsultWorkspace Workspace(GameMap map, MatchState state, SeatId seat) => new(map, ConsultPreparation.Prepare(map, state, seat, true), seat);

    private static ChatResult Text(string content) => ChatResult.Success(new ChatCompletion { Content = content, HasMessage = true });

    private static ChatResult Tool(string name, string arguments = "{}", string id = "call_0") =>
        ChatResult.Success(new ChatCompletion { ToolCalls = [new ChatToolCall(id, name, arguments)], HasMessage = true });

    private static ChatResult Empty() => ChatResult.Success(new ChatCompletion { HasMessage = true });

    private static async Task<(ConsultResult Result, ScriptedModelCalls Calls, ConsultWorkspace Workspace)> RunAsync(Func<int, ChatRequest, ChatResult> reply, ConsultSettings? settings = null, TimeProvider? time = null, ModelFacts? facts = null, CancellationToken cancellationToken = default)
    {
        (GameMap map, MatchState state, SeatId seat) = Opening();
        ConsultWorkspace workspace = Workspace(map, state, seat);
        var calls = new ScriptedModelCalls(facts ?? Baseline, reply);
        ConsultResult result = await new Consultation(calls, time, new Random(1)).RunAsync(workspace, Model, settings ?? new ConsultSettings(), cancellationToken);
        return (result, calls, workspace);
    }

    private static bool LimitFlag(ConsultWorkspace workspace) => workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.ToolLimitExceeded;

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

    [Fact]
    public async Task AFinalRoundWithoutToolChoiceSupportOffersNoTools()
    {
        ModelFacts noChoice = new(RequestProfile.Baseline with { ToolChoice = false }, false, false);
        (ConsultResult _, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) => index < 20 ? Tool("check_distance", """{"from":"CJ","to":"CK"}""", $"call_{index}") : Text(Orders), facts: noChoice, cancellationToken: TestContext.Current.CancellationToken);

        Assert.All(calls.Requests.Take(20), request => Assert.Null(request.ToolChoice));
        Assert.Null(calls.Requests[20].Tools);
        Assert.Null(calls.Requests[20].ToolChoice);
    }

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

    [Fact]
    public async Task AnUnusableReplyThatKeepsComingFailsWithTheReferencesText()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((_, _) => Empty(), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.Equal("AI returned an unusable reply (no tool call and no content) after retries. Please try again.", result.Error);
        Assert.Equal(3, calls.Requests.Count);
    }

    [Fact]
    public void TheCorrectiveMessageNamesTheShapeOfTheAnswer()
    {
        Assert.Contains("a single well-formed tool call", MalformedCompletion.Corrective("toolCall"), StringComparison.Ordinal);
        Assert.DoesNotContain("exactly one of", MalformedCompletion.Corrective("orders"), StringComparison.Ordinal);
        Assert.Contains("exactly one of: a single well-formed tool call, or your final orders", MalformedCompletion.Corrective("toolCallOrOrders"), StringComparison.Ordinal);
    }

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

    [Fact]
    public async Task AnUnreadableRepairFailsTheConsultation()
    {
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace workspace) = await RunAsync((_, _) => Text("no json at all"), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.Equal("Invalid response: could not parse orders", result.Error);
        Assert.Equal(2, calls.Requests.Count);
        Assert.Equal(0, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.LastConsultationTurn);
    }

    [Fact]
    public async Task AFailedCallFailsTheConsultationWithItsReason()
    {
        (ConsultResult result, ScriptedModelCalls _, ConsultWorkspace _) = await RunAsync((_, _) => ChatResult.Failure("OpenRouter said no", 500), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Failed, result.Kind);
        Assert.Equal("OpenRouter said no", result.Error);
        Assert.Null(result.Outcome);
    }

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

    [Fact]
    public async Task AToolThatIsNotEnabledGetsAnErrorAndNoCount()
    {
        ImmutableArray<string> groups = ["memory"];
        (ConsultResult result, ScriptedModelCalls calls, ConsultWorkspace _) = await RunAsync((index, _) => index == 0 ? Tool("check_distance", """{"from":"CJ","to":"CK"}""") : Text(Orders), new ConsultSettings(groups, false), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(ConsultOutcomeKind.Finished, result.Kind);
        Assert.Equal(0, result.ToolCounts["planning"]);
        JsonObject answer = Assert.IsType<JsonObject>(calls.Requests[1].Messages[^1]);
        Assert.Equal("tool", (string?)answer["role"]);
        Assert.Equal("""{"status":"error","error":"Tool check_distance is disabled."}""", (string?)answer["content"]);
    }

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
