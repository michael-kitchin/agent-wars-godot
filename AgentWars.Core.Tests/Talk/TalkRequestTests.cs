using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests one talk request.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of the talk request and of the commander pool's talk that do not need a battle or the database, and adds the time limit under a clock moved by hand and the check that the log holds no message and no key.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class TalkRequestTests : IDisposable
{
    /// <summary>The key of the test model, which no log line may hold.</summary>
    private const string Key = "sk-test-key-for-the-talk-request";

    /// <summary>The model the talks go to.</summary>
    private static readonly SeatModel Model = new(new ApiKey(Key), "test/model", null, ProviderSort.Throughput);

    /// <summary>Collects the lines that the talks log.</summary>
    private readonly CapturingSink _sink = new();

    /// <summary>Starts capturing the log.</summary>
    /// <remarks>
    /// <para>Purpose: A case can then check what was logged.</para>
    /// <para>When to use: Before every case.</para>
    /// <para>Expected outcome: The logger writes every level to the sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TalkRequestTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Stops capturing the log.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the logger as it was for the next test.</para>
    /// <para>When to use: After every case.</para>
    /// <para>Expected outcome: The logger has no sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Reads the prompt of the second seat of a match of AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The cases share one prompt source.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The prompt, the map and the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">Changes the state before the prompt is read, or null.</param>
    private static (GameMap Map, MatchState State, TalkPromptRead Prompt) Prompt(Func<MatchState, MatchState>? change = null)
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        state = change is null ? state : change(state);
        return (map, state, TalkPromptReader.Read(map, state, state.Seats[0].Id));
    }

    /// <summary>Makes a model that answers with fixed text.</summary>
    /// <remarks>
    /// <para>Purpose: Records the request and answers it.</para>
    /// <para>When to use: In the cases that need an answer.</para>
    /// <para>Expected outcome: The scripted calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">What the model returns for each request.</param>
    /// <param name="structured">Whether the model supports structured output.</param>
    private static ScriptedModelCalls Calls(Func<ChatResult> answer, bool structured = false) =>
        new(new ModelFacts(RequestProfile.Baseline with { StructuredOutputs = structured }, false, false), (_, _) => answer());

    /// <summary>Plays a talk with the real clock.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases that do not move the clock.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">The prompt.</param>
    /// <param name="calls">The model.</param>
    private static Task<TalkResult> RunAsync(TalkPromptRead prompt, IModelCalls calls) => TalkRequest.RunAsync(prompt, Model, calls, TimeProvider.System, TestContext.Current.CancellationToken);

    /// <summary>A valid reply speaks, an unreadable reply is silent, and a refusal is a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the reference about the three kinds of answer.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Spoke with the message, unparsed with no second call, and failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AValidReplySpeaksAnUnreadableReplyIsSilentAndARefusalFails()
    {
        TalkPromptRead prompt = Prompt().Prompt;
        string code = prompt.SideCodes[0];
        ScriptedModelCalls good = Calls(() => ChatResult.Success(new ChatCompletion { Content = $"{{\"messages\":[{{\"to\":\"{code}\",\"text\":\"Peace.\"}}],\"stances\":[]}}", HasMessage = true }));
        ScriptedModelCalls unreadable = Calls(() => ChatResult.Success(new ChatCompletion { Content = "Nothing to say { today.", HasMessage = true }));
        ScriptedModelCalls empty = Calls(() => ChatResult.Success(new ChatCompletion { Content = null, HasMessage = true }));
        ScriptedModelCalls refused = Calls(() => ChatResult.Failure("HTTP 401"));

        TalkResult spoke = await RunAsync(prompt, good);
        TalkResult unparsed = await RunAsync(prompt, unreadable);
        TalkResult nothing = await RunAsync(prompt, empty);
        TalkResult failed = await RunAsync(prompt, refused);

        Assert.Equal("Peace.", spoke.Reply!.Messages[0].Text);
        Assert.Equal(TalkSilence.Unparsed, unparsed.Silence);
        Assert.Single(unreadable.Requests);
        Assert.Equal(TalkSilence.Unparsed, nothing.Silence);
        Assert.Equal(TalkSilence.Failed, failed.Silence);
    }

    /// <summary>The body has two messages, no tools, and the schema only for a model that supports it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case about the talk body and the agreements text and schema on the world map.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A system and a user message, no tools, and a response format with the agreements field only when the model supports it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheBodyHasTwoMessagesNoToolsAndTheSchemaOnlyWhenSupported()
    {
        TalkPromptRead prompt = Prompt().Prompt;
        ScriptedModelCalls plain = Calls(() => ChatResult.Failure("x"));
        ScriptedModelCalls structured = Calls(() => ChatResult.Failure("x"), true);

        await RunAsync(prompt, plain);
        await RunAsync(prompt, structured);

        ChatRequest request = plain.Requests[0];
        Assert.Equal(["system", "user"], request.Messages.Select(message => message["role"]!.GetValue<string>()));
        Assert.Null(request.Tools);
        Assert.Null(request.ToolChoice);
        Assert.Null(request.ResponseFormat);
        Assert.NotNull(structured.Requests[0].ResponseFormat!["json_schema"]!["schema"]!["properties"]!["agreements"]);
        Assert.Contains("Agreements:", request.Messages[0]["content"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    /// <summary>With every kind off there is no agreement text, field or section.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case about a match with no kind offered.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The system text has no agreements block, the situation has no agreements section, and the schema has no agreements field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WithEveryKindOffThereIsNoAgreementTextFieldOrSection()
    {
        TalkPromptRead prompt = Prompt(state => DiplomacyMatches.With(state, new DiplomacySettings { Agreements = new AgreementOptions(AgreementAllowance.Off, AgreementAllowance.Off, AgreementAllowance.Off, AgreementAllowance.Off, AgreementAllowance.Off) })).Prompt;
        ScriptedModelCalls calls = Calls(() => ChatResult.Failure("x"), true);

        await RunAsync(prompt, calls);

        ChatRequest request = calls.Requests[0];
        Assert.DoesNotContain("Agreements:", request.Messages[0]["content"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.DoesNotContain("## Your agreements", request.Messages[1]["content"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Null(request.ResponseFormat!["json_schema"]!["schema"]!["properties"]!["agreements"]);
    }

    /// <summary>A match with no other active seat makes no call.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the reference about a seat with no one to write to.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Silent with no recipients, and no request was sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatWithNoOneToWriteToMakesNoCall()
    {
        TalkPromptRead prompt = Prompt(state => DiplomacyMatches.With(state, new DiplomacySettings { AiMessages = false })).Prompt;
        ScriptedModelCalls calls = Calls(() => ChatResult.Failure("x"));

        TalkResult result = await RunAsync(prompt, calls);

        Assert.Equal(TalkSilence.NoRecipients, result.Silence);
        Assert.Empty(calls.Requests);
    }

    /// <summary>A call that runs past the limit is a time out, and a stop is a cancel.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the reference about the deadline and the stop, under a clock moved by hand.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Sixty seconds on the manual clock end the call as timed out. A token that is cancelled ends another as cancelled, and one that is cancelled before the call sends nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACallPastTheLimitTimesOutAndAStopCancels()
    {
        TalkPromptRead prompt = Prompt().Prompt;
        var clock = new ManualTimeProvider();
        var started = new TaskCompletionSource();
        var hanging = new HangingCalls(started);
        Task<TalkResult> late = TalkRequest.RunAsync(prompt, Model, hanging, clock, TestContext.Current.CancellationToken);
        await started.Task;

        clock.Advance(TimeSpan.FromSeconds(59));
        Assert.False(late.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(1));
        TalkResult timedOut = await late;

        using var stop = new CancellationTokenSource();
        var secondStarted = new TaskCompletionSource();
        Task<TalkResult> stopped = TalkRequest.RunAsync(prompt, Model, new HangingCalls(secondStarted), clock, stop.Token);
        await secondStarted.Task;
        await stop.CancelAsync();
        TalkResult cancelled = await stopped;
        using var already = new CancellationTokenSource();
        await already.CancelAsync();
        ScriptedModelCalls untouched = Calls(() => ChatResult.Failure("x"));
        TalkResult before = await TalkRequest.RunAsync(prompt, Model, untouched, clock, already.Token);

        Assert.Equal(TalkSilence.TimedOut, timedOut.Silence);
        Assert.Equal(TalkSilence.Cancelled, cancelled.Silence);
        Assert.Equal(TalkSilence.Cancelled, before.Silence);
        Assert.Empty(untouched.Requests);
    }

    /// <summary>An exception from the transport becomes a failure whose text does not reach the log.</summary>
    /// <remarks>
    /// <para>Purpose: A transport error can hold a piece of the reply, so the log may name only its type. One info line per talk holds no message and no key.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Failed, with an error that names the type, no line that holds the secret text or the key, and one summary line for each talk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnExceptionBecomesAFailureAndNoLogLineHoldsAMessageOrAKey()
    {
        TalkPromptRead prompt = Prompt().Prompt;
        TalkResult thrown = await RunAsync(prompt, new ThrowingCalls("the reply said: SECRET-MESSAGE-TEXT"));
        string code = prompt.SideCodes[0];
        await RunAsync(prompt, Calls(() => ChatResult.Success(new ChatCompletion { Content = $"{{\"messages\":[{{\"to\":\"{code}\",\"text\":\"SECRET-MESSAGE-TEXT\"}}],\"stances\":[]}}", HasMessage = true })));

        Assert.Equal(TalkSilence.Failed, thrown.Silence);
        Assert.Contains(_sink.Lines, line => line.Contains("failed", StringComparison.Ordinal) && line.Contains(nameof(InvalidOperationException), StringComparison.Ordinal));
        Assert.DoesNotContain(_sink.Lines, line => line.Contains("SECRET-MESSAGE-TEXT", StringComparison.Ordinal) || line.Contains(Key, StringComparison.Ordinal));
        Assert.Equal(2, _sink.Lines.Count(line => line.Contains("dollars in", StringComparison.Ordinal)));
    }

    /// <summary>A commander with messages off abstains and sends nothing, and one that is already stopped cancels.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of the reference's talk runner that do not need a database: the stop before the call, and the commander that does not talk.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Abstained with no request, cancelled for a token that is already cancelled, and spoke for a normal call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACommanderWithMessagesOffAbstainsAndAStoppedOneCancels()
    {
        (GameMap map, MatchState state, TalkPromptRead prompt) = Prompt();
        string code = prompt.SideCodes[0];
        ScriptedModelCalls calls = Calls(() => ChatResult.Success(new ChatCompletion { Content = $"{{\"messages\":[{{\"to\":\"{code}\",\"text\":\"Peace.\"}}],\"stances\":[]}}", HasMessage = true }));
        var silent = new ModelCommander(calls, Model, new ConsultSettings { Messages = false });
        var talking = new ModelCommander(calls, Model, new ConsultSettings());
        using var stop = new CancellationTokenSource();
        await stop.CancelAsync();

        TalkResult abstained = await silent.TalkAsync(map, state, prompt.Seat, TestContext.Current.CancellationToken);
        int sent = calls.Requests.Count;
        TalkResult cancelled = await talking.TalkAsync(map, state, prompt.Seat, stop.Token);
        TalkResult spoke = await talking.TalkAsync(map, state, prompt.Seat, TestContext.Current.CancellationToken);

        Assert.Equal(TalkSilence.Abstained, abstained.Silence);
        Assert.Equal(0, sent);
        Assert.Equal(TalkSilence.Cancelled, cancelled.Silence);
        Assert.Equal("Peace.", spoke.Reply!.Messages[0].Text);
    }

    /// <summary>One message and several messages are told apart in the log wording of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case about the sent messages line, whose three forms the reference's log shows. The port logs the counts of a talk in one line instead.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The line of a talk with one message names one message and no drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheLogLineNamesTheCountsOfTheTalk()
    {
        TalkPromptRead prompt = Prompt().Prompt;
        string code = prompt.SideCodes[0];

        await RunAsync(prompt, Calls(() => ChatResult.Success(new ChatCompletion { Content = $"{{\"messages\":[{{\"to\":\"{code}\",\"text\":\"Peace.\"}}],\"stances\":[]}}", HasMessage = true })));

        Assert.Contains(_sink.Lines, line => line.Contains("spoke with 1 messages, 0 stances, 0 agreements and 0 dropped", StringComparison.Ordinal));
    }

    /// <summary>A model call that never answers until it is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case reach the time limit or a stop.</para>
    /// <para>When to use: In the time limit case.</para>
    /// <para>Expected outcome: Signals that it started, then waits for the token.</para>
    /// <para>Exceptions: An operation canceled exception when the token is cancelled.</para>
    /// </remarks>
    /// <param name="started">Completed when the call begins.</param>
    private sealed class HangingCalls(TaskCompletionSource started) : IModelCalls
    {
        /// <summary>Waits until the token is cancelled.</summary>
        /// <remarks>
        /// <para>Purpose: Plays a call that does not finish.</para>
        /// <para>When to use: By the talk under test.</para>
        /// <para>Expected outcome: Throws when the token is cancelled.</para>
        /// <para>Exceptions: An operation canceled exception when the token is cancelled.</para>
        /// </remarks>
        /// <param name="model">Unused.</param>
        /// <param name="request">Unused.</param>
        /// <param name="cancellationToken">Ends the wait.</param>
        public async Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
        {
            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return ChatResult.Failure("never");
        }

        /// <summary>Gives the facts of a plain model.</summary>
        /// <remarks>
        /// <para>Purpose: Satisfies the interface.</para>
        /// <para>When to use: By the talk under test.</para>
        /// <para>Expected outcome: The baseline profile.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="model">Unused.</param>
        public ModelFacts FactsOf(SeatModel model) => new(RequestProfile.Baseline, false, false);
    }

    /// <summary>A model call that throws an exception with the text of a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case check that the text of a transport exception stays out of the log.</para>
    /// <para>When to use: In the exception case.</para>
    /// <para>Expected outcome: Throws an invalid operation exception with the given text.</para>
    /// <para>Exceptions: An invalid operation exception.</para>
    /// </remarks>
    /// <param name="text">The text of the exception.</param>
    private sealed class ThrowingCalls(string text) : IModelCalls
    {
        /// <summary>Throws.</summary>
        /// <remarks>
        /// <para>Purpose: Plays a transport that failed with a piece of the reply in its text.</para>
        /// <para>When to use: By the talk under test.</para>
        /// <para>Expected outcome: Throws.</para>
        /// <para>Exceptions: An invalid operation exception.</para>
        /// </remarks>
        /// <param name="model">Unused.</param>
        /// <param name="request">Unused.</param>
        /// <param name="cancellationToken">Unused.</param>
        public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException(text);

        /// <summary>Gives the facts of a plain model.</summary>
        /// <remarks>
        /// <para>Purpose: Satisfies the interface.</para>
        /// <para>When to use: By the talk under test.</para>
        /// <para>Expected outcome: The baseline profile.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="model">Unused.</param>
        public ModelFacts FactsOf(SeatModel model) => new(RequestProfile.Baseline, false, false);
    }

    /// <summary>Keeps the lines the logger writes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case read the log.</para>
    /// <para>When to use: In the log cases.</para>
    /// <para>Expected outcome: Every line written while it is the sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class CapturingSink : ILogSink
    {
        /// <summary>The lines in the order written.</summary>
        private readonly ConcurrentQueue<string> _lines = new();

        /// <summary>Gives the lines written so far.</summary>
        /// <remarks>
        /// <para>Purpose: Lets a case read the log.</para>
        /// <para>When to use: After a talk.</para>
        /// <para>Expected outcome: A copy of the lines.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public IReadOnlyList<string> Lines => [.. _lines];

        /// <summary>Keeps one line.</summary>
        /// <remarks>
        /// <para>Purpose: Receives the logger's output.</para>
        /// <para>When to use: By the logger.</para>
        /// <para>Expected outcome: The line is kept.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => _lines.Enqueue(line);
    }
}
