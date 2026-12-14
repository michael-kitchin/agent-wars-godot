using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>Sends one talk to a model and reads its answer.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>requestTalk</c> of the reference for the turn form: one call with no tools, the schema only for a model that supports it, and no second try for a reply that cannot be read.</para>
/// <para>When to use: Once for each seat that talks in a round.</para>
/// <para>Expected outcome: A result that is never an exception: the reply that was read, or silence with a reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkRequest
{
    /// <summary>The time one call has.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives a model call this much before it counts as timed out.</para>
    /// <para>When to use: As the default limit of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: 60 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan CallLimit = TimeSpan.FromSeconds(60);

    /// <summary>Runs one talk.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the two texts, makes one call, and turns the answer, or the lack of one, into a result. Every exception becomes a silent result with the reason failed, after it is logged without its text, because the text of a transport error can hold a piece of the reply.</para>
    /// <para>When to use: By a commander that talks.</para>
    /// <para>Expected outcome: Silent with no recipients before any call when the seat has no one to write to, and cancelled before any call when the caller has already stopped. A call that runs past the limit is timed out, and one that the caller stops is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">What the talk is written from.</param>
    /// <param name="model">The seat's key, model and choices.</param>
    /// <param name="calls">Sends the request.</param>
    /// <param name="time">The clock that the limit runs on.</param>
    /// <param name="cancellationToken">Stops the talk.</param>
    /// <param name="limit">The time the call has, or null for <see cref="CallLimit"/>.</param>
    public static async Task<TalkResult> RunAsync(TalkPromptRead prompt, SeatModel model, IModelCalls calls, TimeProvider time, CancellationToken cancellationToken, TimeSpan? limit = null)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(calls);
        ArgumentNullException.ThrowIfNull(time);
        long started = time.GetTimestamp();
        var usage = new ConsultUsage();
        using var deadline = new CancellationTokenSource(limit ?? CallLimit, time);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        TalkResult result;
        try
        {
            result = await TalkAsync(prompt, model, calls, usage, linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            result = TalkResult.Silent(cancellationToken.IsCancellationRequested ? TalkSilence.Cancelled : TalkSilence.TimedOut, usage.Cost);
        }
#pragma warning disable CA1031 // A talk must end as a silent result, whatever went wrong inside it.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(new InvalidOperationException(exception.GetType().Name), "The talk of {0} failed", prompt.Seat);
            result = TalkResult.Silent(TalkSilence.Failed, usage.Cost);
        }

        LogResult(prompt, result, time.GetElapsedTime(started));
        return result;
    }

    /// <summary>Makes the call and reads the answer.</summary>
    /// <remarks>
    /// <para>Purpose: The steps of one talk after its token is made.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The result. A cancelled token throws, and the caller decides whether it was the limit.</para>
    /// <para>Exceptions: An operation canceled exception when the token is cancelled during the call.</para>
    /// </remarks>
    /// <param name="prompt">What the talk is written from.</param>
    /// <param name="model">The seat's key, model and choices.</param>
    /// <param name="calls">Sends the request.</param>
    /// <param name="usage">Collects the cost.</param>
    /// <param name="cancellationToken">Stops the call.</param>
    private static async Task<TalkResult> TalkAsync(TalkPromptRead prompt, SeatModel model, IModelCalls calls, ConsultUsage usage, CancellationToken cancellationToken)
    {
        if (prompt.SideCodes.IsDefaultOrEmpty)
        {
            return TalkResult.Silent(TalkSilence.NoRecipients);
        }

        cancellationToken.ThrowIfCancellationRequested();
        ModelFacts facts = calls.FactsOf(model);
        bool schema = facts.Profile.StructuredOutputs && !facts.StructuredOutputsRejected;
        bool agreements = !prompt.Input.AgreementKinds.IsEmpty;
        var request = new ChatRequest
        {
            Messages =
            [
                new JsonObject { ["role"] = "system", ["content"] = TalkSystemText.Build(prompt.Input) },
                new JsonObject { ["role"] = "user", ["content"] = TalkPromptText.Situation(prompt.Input) },
            ],
            Label = "requestTalk",
            ResponseFormat = schema ? TalkReplySchema.ResponseFormat(prompt.SideCodes, agreements, prompt.Input.AgreementKinds) : null,
        };
        ChatResult sent = await calls.SendAsync(model, request, cancellationToken).ConfigureAwait(false);
        usage.Add(sent.Completion?.Usage);
        if (sent.Completion is null)
        {
            return TalkResult.Silent(ReasonFor(sent.Error), usage.Cost);
        }

        string text = sent.Completion.Content ?? string.Empty;
        ImmutableArray<(SeatId Seat, string Code)> sides = [.. prompt.Addressable.Zip(prompt.SideCodes, (seat, code) => (seat, code))];
        ParsedTalkReply? reply = text.Length > 0 ? TalkReplyParser.Parse(text, prompt.Seat, sides, agreements) : null;
        return reply is null ? TalkResult.Silent(TalkSilence.Unparsed, usage.Cost) : TalkResult.Spoke(reply, usage.Cost);
    }

    /// <summary>Tells why a call that gave no answer was silent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>silenceReasonForTransport</c>: an error that says the call timed out is a time out, one that says it was cancelled is a cancel, and any other is a failure.</para>
    /// <para>When to use: When the call returned an error.</para>
    /// <para>Expected outcome: The reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The error text.</param>
    private static TalkSilence ReasonFor(string? error)
    {
        string text = error ?? string.Empty;
        if (string.Equals(text, "Cancelled", StringComparison.Ordinal) || text.Contains("AbortError", StringComparison.Ordinal))
        {
            return TalkSilence.Cancelled;
        }

        return text.Contains("timed out", StringComparison.OrdinalIgnoreCase) ? TalkSilence.TimedOut : TalkSilence.Failed;
    }

    /// <summary>Logs one line for a talk.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the seat, the turn, the result, the counts, the cost and the time, and nothing that a model wrote.</para>
    /// <para>When to use: Once at the end of each talk.</para>
    /// <para>Expected outcome: One information line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">What the talk was written from.</param>
    /// <param name="result">The result.</param>
    /// <param name="elapsed">How long the talk took.</param>
    private static void LogResult(TalkPromptRead prompt, TalkResult result, TimeSpan elapsed)
    {
        string outcome = result.Reply is { } reply
            ? $"spoke with {reply.Messages.Length} messages, {reply.Stances.Length} stances, {reply.Agreements.Length} agreements and {reply.DroppedCount} dropped"
            : $"was silent: {result.Silence}";
        GameLog.Info("The talk of {0} on turn {1} {2}, at a cost of {3} dollars in {4} ms", prompt.Seat, prompt.Input.TurnNumber, outcome, result.CostUsd.ToString("0.0000", CultureInfo.InvariantCulture), (long)elapsed.TotalMilliseconds);
    }
}
