using System.Collections.Immutable;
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
    private const string FinalLabel = "requestOrders final";

    private const string RepairLabel = "requestOrders repair";

    private readonly ConsultSetup _setup;

    private readonly List<JsonObject> _messages;

    private readonly HashSet<string> _enabled;

    private readonly long _started;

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

    public ImmutableArray<string> Tools { get; }

    public JsonArray Definitions { get; }

    public Dictionary<string, int> Counts { get; }

    public ImmutableArray<JsonObject> Snapshot => [.. _messages.Select(message => (JsonObject)message.DeepClone())];

    private ConsultTelemetry Telemetry => _setup.Telemetry;

    private bool ToolsOffered => Tools.Length > 0;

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

    private bool WallClockSpent => _setup.Time.GetElapsedTime(_started) > Consultation.MaxWallClock;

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
            return RoundsResult.OutOfBudget();
        }

        _setup.Usage.Add(completion.Usage);
        LogTruncation(completion, iteration);
        if (!completion.ToolCalls.IsDefaultOrEmpty || string.IsNullOrWhiteSpace(completion.Content))
        {
            return RoundsResult.OutOfBudget();
        }

        return RoundsResult.Final(completion.Content, true);
    }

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
            }
        }
    }

    private ChatRequest Request(string label, bool tools, ToolChoice? choice) => new()
    {
        Messages = Snapshot,
        Label = label,
        Tools = tools ? (JsonArray)Definitions.DeepClone() : null,
        ToolChoice = choice,
        ResponseFormat = _setup.ResponseFormat,
        Observer = Telemetry,
    };

    private void LogTruncation(ChatCompletion completion, int round)
    {
        if (string.Equals(completion.FinishReason, "length", StringComparison.Ordinal) || string.Equals(completion.NativeFinishReason, "MAX_TOKENS", StringComparison.Ordinal))
        {
            GameLog.Info("Consultation of {0} on turn {1}: the model output was cut at the token limit in round {2}", _setup.Seat, _setup.Turn, round);
        }
    }
}
