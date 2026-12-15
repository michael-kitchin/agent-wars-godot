using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Prompts;
using AgentWars.Core.Text;

namespace AgentWars.Core.Consultations;

/// <summary>The conversation of one consultation.</summary>
/// <remarks>
/// <para>Purpose: Holds the messages and the figures of one consultation, and runs its rounds: the tool loop, the one final round and the one repair. It writes no prompt text of its own beyond the reference's corrective messages.</para>
/// <para>When to use: One for each consultation, made by <see cref="Consultation"/>.</para>
/// <para>Expected outcome: Each method returns what the next step needs and never throws for a failed call.</para>
/// <para>Exceptions: An operation canceled exception when the token is canceled during a call.</para>
/// </remarks>
internal sealed class ConsultRun
{
    /// <summary>The label of the final round's call.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the calls of one consultation apart in the log.</para>
    /// <para>When to use: For the one round after the limit.</para>
    /// <para>Expected outcome: The reference's label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FinalLabel = "requestOrders final";

    /// <summary>The label of the repair call.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the calls of one consultation apart in the log.</para>
    /// <para>When to use: For the one repair.</para>
    /// <para>Expected outcome: The reference's label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string RepairLabel = "requestOrders repair";

    /// <summary>What the consultation was given.</summary>
    /// <remarks>
    /// <para>Purpose: The model, the workspace and the collectors that every round uses.</para>
    /// <para>When to use: By every method.</para>
    /// <para>Expected outcome: Never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConsultSetup _setup;

    /// <summary>The conversation so far.</summary>
    /// <remarks>
    /// <para>Purpose: Each request sends the whole conversation, because the service keeps none.</para>
    /// <para>When to use: Grows with each reply, tool answer and corrective message.</para>
    /// <para>Expected outcome: The system message first, then the situation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<JsonObject> _messages;

    /// <summary>The names of the tools the model may call.</summary>
    /// <remarks>
    /// <para>Purpose: A model can ask for a tool it was not offered.</para>
    /// <para>When to use: When a tool call is run.</para>
    /// <para>Expected outcome: The names in <see cref="Tools"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<string> _enabled;

    /// <summary>When the consultation started.</summary>
    /// <remarks>
    /// <para>Purpose: Measures the wall-clock budget with the clock that was given, so a test can move it.</para>
    /// <para>When to use: By <see cref="WallClockSpent"/>.</para>
    /// <para>Expected outcome: A timestamp of the setup's clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly long _started;

    /// <summary>Starts the conversation.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the prompt in place and sets every tool count to zero.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: No call has been made yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setup">The model, the workspace and the collectors.</param>
    /// <param name="prompt">The system text, the situation and the tools.</param>
    public ConsultRun(ConsultSetup setup, ConsultMessages prompt)
    {
        _setup = setup;
        ImmutableArray<string> users = prompt.Users;
        _messages = [new JsonObject { ["role"] = "system", ["content"] = prompt.System }, .. users.Select(text => new JsonObject { ["role"] = "user", ["content"] = text })];
        Tools = prompt.Tools;
        Definitions = ToolCatalog.Definitions(prompt.Tools);
        _enabled = prompt.Tools.ToHashSet(StringComparer.Ordinal);
        _started = setup.Time.GetTimestamp();
        Counts = ToolGroups.Registry.ToDictionary(group => group.Id, _ => 0, StringComparer.Ordinal);
    }

    /// <summary>The tools the model is offered.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether a request carries tools at all.</para>
    /// <para>When to use: When a request is built.</para>
    /// <para>Expected outcome: Empty when the model supports no tool calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> Tools { get; }

    /// <summary>The definitions of the offered tools.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into each request.</para>
    /// <para>When to use: Copied for each request, because a JSON node has one parent.</para>
    /// <para>Expected outcome: One entry for each tool.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public JsonArray Definitions { get; }

    /// <summary>How often each tool group was used.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the result and the log.</para>
    /// <para>When to use: Read when the consultation ends.</para>
    /// <para>Expected outcome: One entry for each group, zero when unused. A call to a tool that is not enabled is not counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<string, int> Counts { get; }

    /// <summary>A copy of the conversation.</summary>
    /// <remarks>
    /// <para>Purpose: A request keeps its own messages while the conversation grows.</para>
    /// <para>When to use: For each request.</para>
    /// <para>Expected outcome: Copies that later changes do not reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<JsonObject> Snapshot => [.. _messages.Select(message => (JsonObject)message.DeepClone())];

    /// <summary>The collector of rounds and fallbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the calls to it.</para>
    /// <para>When to use: By every method that records something.</para>
    /// <para>Expected outcome: The setup's collector.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ConsultTelemetry Telemetry => _setup.Telemetry;

    /// <summary>Whether the model is offered tools.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the shape of a request and of a corrective message.</para>
    /// <para>When to use: When a request is built.</para>
    /// <para>Expected outcome: True when at least one tool is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool ToolsOffered => Tools.Length > 0;

    /// <summary>Runs the rounds until the model gives its orders.</summary>
    /// <remarks>
    /// <para>Purpose: Each round is one call. A reply with tool calls is answered and starts the next round, an unusable reply is asked for again, and any other text is the final reply.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The final reply, a failure, or an exhausted budget.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled during a call.</para>
    /// </remarks>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    public async Task<RoundsResult> LoopAsync(CancellationToken cancellationToken)
    {
        int iteration = 0;
        int malformed = 0;
        while (iteration < ConsultSettings.MaxToolRounds)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return RoundsResult.Fail(Consultation.CancelledText);
            }

            if (WallClockSpent)
            {
                Telemetry.NoteWallClockExceeded();
                GameLog.Info("Consultation of {0} on turn {1}: the wall-clock budget ran out in round {2}", _setup.Seat, _setup.Turn, iteration);
                return RoundsResult.Fail(Consultation.WallClockText);
            }

            iteration++;
            Telemetry.SetToolRounds(iteration);
            ChatRequest request = Request("requestOrders", ToolsOffered, ToolsOffered && _setup.Facts.Profile.ToolChoice ? ToolChoice.Auto : null);
            ChatResult sent = await _setup.Calls.SendAsync(_setup.Model, request, cancellationToken).ConfigureAwait(false);
            if (sent.Completion is not { } completion)
            {
                return RoundsResult.Fail(sent.Error ?? "The model call failed.");
            }

            _setup.Usage.Add(completion.Usage);
            LogTruncation(completion, iteration);
            if (!completion.HasMessage)
            {
                return RoundsResult.Fail("Invalid response: no message");
            }

            MalformedStep step = await MalformedCompletion.ResolveAsync(completion, malformed, _setup, ToolsOffered ? "toolCallOrOrders" : "orders", cancellationToken).ConfigureAwait(false);
            if (step.Error is not null)
            {
                return RoundsResult.Fail(step.Error);
            }

            if (step.Retry)
            {
                malformed = step.RetryCount;
                if (step.Corrective is not null)
                {
                    _messages.Add(new JsonObject { ["role"] = "user", ["content"] = step.Corrective });
                }

                continue;
            }

            if (!completion.ToolCalls.IsDefaultOrEmpty)
            {
                RunToolCalls(completion);
                continue;
            }

            if (string.IsNullOrWhiteSpace(completion.Content))
            {
                return RoundsResult.Fail("Invalid response: no content");
            }

            return RoundsResult.Final(completion.Content, false);
        }

        return await FinalRoundAsync(iteration, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Asks once for a reply that can be read.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the model its own reply and the shape it should have, with no tools.</para>
    /// <para>When to use: When a final reply holds no orders, or when every row of it was refused.</para>
    /// <para>Expected outcome: The text of the new reply, or null when the call failed or came back empty.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled during a call.</para>
    /// </remarks>
    /// <param name="unparseable">The reply to repair.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    public async Task<string?> RepairAsync(string unparseable, CancellationToken cancellationToken)
    {
        bool none = ToolsOffered && _setup.Facts.Profile.ToolChoice;
        Telemetry.Record(ConsultFallback.ParseRepair);
        GameLog.Info("Consultation of {0} on turn {1}: asking for one repair of an unreadable reply", _setup.Seat, _setup.Turn);
        ImmutableArray<JsonObject> repair =
        [
            .. Snapshot,
            new JsonObject { ["role"] = "assistant", ["content"] = unparseable },
            new JsonObject { ["role"] = "user", ["content"] = ConsultationText.RepairRequest(_setup.Gates) },
        ];
        ChatRequest request = new()
        {
            Messages = repair,
            Label = RepairLabel,
            ToolChoice = none ? ToolChoice.None : null,
            ResponseFormat = _setup.ResponseFormat,
            Observer = Telemetry,
        };
        ChatResult sent = await _setup.Calls.SendAsync(_setup.Model, request, cancellationToken).ConfigureAwait(false);
        if (sent.Completion is not { } completion)
        {
            GameLog.Info("Consultation of {0} on turn {1}: the repair call failed", _setup.Seat, _setup.Turn);
            return null;
        }

        _setup.Usage.Add(completion.Usage);
        LogTruncation(completion, 0);
        return string.IsNullOrWhiteSpace(completion.Content) ? null : completion.Content;
    }

    /// <summary>Whether the time budget has run out.</summary>
    /// <remarks>
    /// <para>Purpose: No new round starts after it. A running call is left to its own time limits.</para>
    /// <para>When to use: Before each round.</para>
    /// <para>Expected outcome: True once the budget has passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool WallClockSpent => _setup.Time.GetElapsedTime(_started) > Consultation.MaxWallClock;

    /// <summary>Asks one last time for orders.</summary>
    /// <remarks>
    /// <para>Purpose: A model that spent every round on tools still gets to answer, with the tools withdrawn.</para>
    /// <para>When to use: After the last tool round.</para>
    /// <para>Expected outcome: The final reply, or an exhausted budget when the call fails, the time has run out or the model asks for a tool again.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled during a call.</para>
    /// </remarks>
    /// <param name="iteration">The number of rounds used.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    private async Task<RoundsResult> FinalRoundAsync(int iteration, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return RoundsResult.Fail(Consultation.CancelledText);
        }

        if (WallClockSpent)
        {
            return RoundsResult.OutOfBudget();
        }

        GameLog.Info("Consultation of {0} on turn {1}: the tool-round limit was reached, asking once for final orders", _setup.Seat, _setup.Turn);
        Telemetry.LineWritten(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Tool-round limit ({ConsultSettings.MaxToolRounds}) reached; asking once for final orders with tools withheld."), false);
        Telemetry.Record(ConsultFallback.FinalOrdersRound);
        string note = ConsultationText.FinalOrdersRequest(ConsultSettings.MaxToolRounds);
        if (_messages[^1]["role"]?.GetValue<string>() == "user")
        {
            _messages[^1] = new JsonObject { ["role"] = "user", ["content"] = note };
        }
        else
        {
            _messages.Add(new JsonObject { ["role"] = "user", ["content"] = note });
        }

        bool withdrawn = ToolsOffered && _setup.Facts.Profile.ToolChoice;
        ChatResult sent = await _setup.Calls.SendAsync(_setup.Model, Request(FinalLabel, withdrawn, withdrawn ? ToolChoice.None : null), cancellationToken).ConfigureAwait(false);
        if (sent.Completion is not { } completion)
        {
            Telemetry.LineWritten($"Final orders request failed: {sent.Error}", true);
            return RoundsResult.OutOfBudget();
        }

        _setup.Usage.Add(completion.Usage);
        LogTruncation(completion, iteration);
        if (!completion.ToolCalls.IsDefaultOrEmpty)
        {
            Telemetry.LineWritten("Model asked for a tool after the tool-round limit; no orders this period.", true);
            return RoundsResult.OutOfBudget();
        }

        if (string.IsNullOrWhiteSpace(completion.Content))
        {
            Telemetry.LineWritten("Final orders request returned no text; no orders this period.", true);
            return RoundsResult.OutOfBudget();
        }

        Telemetry.LineWritten(string.Create(CultureInfo.InvariantCulture, $"Final orders reply received ({completion.Content.Length} chars); parsing orders…"), false);
        return RoundsResult.Final(completion.Content, true);
    }

    /// <summary>Runs the tool calls of one reply.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the model's message and one answer for each call, which the service requires in the next request.</para>
    /// <para>When to use: For each reply that asks for tools.</para>
    /// <para>Expected outcome: The answers are in the conversation and the counts have grown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="completion">The reply.</param>
    private void RunToolCalls(ChatCompletion completion)
    {
        _messages.Add(new JsonObject
        {
            ["role"] = "assistant",
            ["content"] = completion.Content,
            ["tool_calls"] = new JsonArray([.. completion.ToolCalls.Select(call => (JsonNode)new JsonObject
            {
                ["id"] = call.Id,
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = call.ArgumentsJson },
            })]),
        });
        foreach (ChatToolCall call in completion.ToolCalls)
        {
            string result = ToolRunner.Run(_setup.Workspace, _enabled, call.Name, call.ArgumentsJson);
            _messages.Add(new JsonObject { ["role"] = "tool", ["tool_call_id"] = call.Id, ["content"] = result });
            if (_enabled.Contains(call.Name) && ToolGroups.Registry.FirstOrDefault(group => group.ToolNames.Contains(call.Name)) is { } owner)
            {
                Counts[owner.Id]++;
                Telemetry.ToolUsed(owner.Id);
            }
        }
    }

    /// <summary>Builds a request with the conversation so far.</summary>
    /// <remarks>
    /// <para>Purpose: One shape for the rounds and the final round.</para>
    /// <para>When to use: For each call but the repair.</para>
    /// <para>Expected outcome: A request that does not change when the conversation grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">Names the call in the log.</param>
    /// <param name="tools">Whether the tools go with it.</param>
    /// <param name="choice">How the model may use them, or null to leave it out.</param>
    private ChatRequest Request(string label, bool tools, ToolChoice? choice) => new()
    {
        Messages = Snapshot,
        Label = label,
        Tools = tools ? (JsonArray)Definitions.DeepClone() : null,
        ToolChoice = choice,
        ResponseFormat = _setup.ResponseFormat,
        Observer = Telemetry,
    };

    /// <summary>Logs a reply that was cut at the token limit.</summary>
    /// <remarks>
    /// <para>Purpose: Explains an unreadable reply that follows.</para>
    /// <para>When to use: For each reply.</para>
    /// <para>Expected outcome: One info line when the reply was cut, and nothing otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="completion">The reply.</param>
    /// <param name="round">The round it answered, or 0 for the repair.</param>
    private void LogTruncation(ChatCompletion completion, int round)
    {
        if (string.Equals(completion.FinishReason, "length", StringComparison.Ordinal) || string.Equals(completion.NativeFinishReason, "MAX_TOKENS", StringComparison.Ordinal))
        {
            GameLog.Info("Consultation of {0} on turn {1}: the model output was cut at the token limit in round {2}", _setup.Seat, _setup.Turn, round);
        }
    }
}
