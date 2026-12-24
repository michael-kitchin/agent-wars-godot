using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Posts one chat body to OpenRouter, with the retry rules of the reference.</summary>
/// <remarks>
/// <para>Purpose: Sends a body, retries what the reference retries, resends once at a smaller reply size after a 402 that names one, and describes every failure. The retry rules are, by result:
/// 2xx returns. A network error or HTTP 408, 429, 502, 503 or 504 gets one more attempt after the retry delay. A timeout, a stall, 500, 401 or another status is not retried.
/// A 402 that names N, with N at least 512 and below the request's size, sends once more at once with that size, and this resend does not use up the retry above.</para>
/// <para>When to use: By <see cref="OpenRouterClient"/> for every chat send.</para>
/// <para>Expected outcome: A <see cref="ChatReply"/>. A cancelled token throws <see cref="OperationCanceledException"/> after the attempt is recorded.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the caller cancels.</para>
/// </remarks>
/// <param name="http">The client from <see cref="OpenRouterHttp.CreateClient"/>.</param>
/// <param name="chatAddress">Where to post.</param>
/// <param name="timings">The limits.</param>
public sealed class ChatTransport(HttpClient http, Uri chatAddress, ModelCallTimings timings)
{
    /// <summary>How many attempts a call may use, the first included. The reference retries once.</summary>
    /// <remarks>
    /// <para>Purpose: The limit in the retry loop, and the second number in each line.</para>
    /// <para>When to use: By <see cref="SendAsync"/>.</para>
    /// <para>Expected outcome: Two. The resend after a 402 is not counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxAttempts = 2;

    /// <summary>The statuses that get one more attempt.</summary>
    /// <remarks>
    /// <para>Purpose: These say that the service was busy or timed out, so the same request may work a moment later. 500 is not among them, as in the reference.</para>
    /// <para>When to use: After an HTTP failure.</para>
    /// <para>Expected outcome: Five statuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] RetryableStatuses = [408, 429, 502, 503, 504];

    /// <summary>Sends one attempt at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one send and its time limits apart from the retry rules.</para>
    /// <para>When to use: By <see cref="SendAsync"/>.</para>
    /// <para>Expected outcome: Holds no state between attempts, so calls can share it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ChatAttempt _attempt = new(http, timings);

    /// <summary>Sends the body and applies the retry rules.</summary>
    /// <remarks>
    /// <para>Purpose: The one method a send goes through. It lowers <c>max_tokens</c> to the key's remembered size before every send, and changes only a copy of the body.</para>
    /// <para>When to use: For every chat request.</para>
    /// <para>Expected outcome: The reply, or a described failure. A key repeated by the server is redacted from every text.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled before the call or during it. An attempt that was running is recorded as cancelled, and no attempt is recorded when the token was cancelled before the call.</exception>
    /// <param name="call">What to send.</param>
    /// <param name="cancellationToken">The caller's token.</param>
    public async Task<ChatReply> SendAsync(ChatCall call, CancellationToken cancellationToken)
    {
        GameLog.Debug("Chat call {0}", call.Label);
        cancellationToken.ThrowIfCancellationRequested();
        var body = (JsonObject)call.Body.DeepClone();
        bool creditClampDone = false;
        int sendCount = 0;
        for (int retryCount = 0; retryCount < MaxAttempts; retryCount++)
        {
            bool willRetry = retryCount < MaxAttempts - 1;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                sendCount++;
                ApplyKeyLimits(body, call.Limits);
                using HttpRequestMessage request = OpenRouterHeaders.ChatRequest(chatAddress, call.Key, JsonSerializer.SerializeToUtf8Bytes(body));
                AttemptResult result = await _attempt.RunAsync(request, cancellationToken).ConfigureAwait(false);
                if (result.Failure is not null)
                {
                    LogFailure(call, result);
                }

                if (result.Outcome == ModelCallOutcome.Ok)
                {
                    Record(call, sendCount, result, false);
                    return new ChatReply(result.Status, result.Body, null);
                }

                if (result.Outcome == ModelCallOutcome.Cancelled)
                {
                    Record(call, sendCount, result, false);
                    throw new OperationCanceledException(cancellationToken);
                }

                if (result.Outcome == ModelCallOutcome.Timeout)
                {
                    string line = ModelCallLines.Failure(ModelCallOutcome.Timeout, sendCount, MaxAttempts, false, timings.Request);
                    call.Observer?.LineWritten(line, true);
                    Record(call, sendCount, result, false);
                    long seconds = (long)Math.Floor(timings.Request.TotalSeconds + 0.5);
                    return new ChatReply(null, string.Empty, string.Create(CultureInfo.InvariantCulture, $"Model call timed out after {seconds}s."));
                }

                if (result.Outcome == ModelCallOutcome.StreamStall)
                {
                    string line = ModelCallLines.Failure(ModelCallOutcome.StreamStall, retryCount + 1, MaxAttempts, false);
                    call.Observer?.LineWritten(line, true);
                    Record(call, sendCount, result, false);
                    return new ChatReply(null, string.Empty, line);
                }

                if (result.Outcome == ModelCallOutcome.Network)
                {
                    call.Observer?.LineWritten(ModelCallLines.Failure(ModelCallOutcome.Network, retryCount + 1, MaxAttempts, willRetry), true);
                    if (!willRetry)
                    {
                        Record(call, sendCount, result, false);
                        return new ChatReply(null, string.Empty, $"Model call network error after {MaxAttempts} attempts.");
                    }

                    await RetryAfterDelayAsync(call, sendCount, result, ModelCallFallback.NetworkRetry, cancellationToken).ConfigureAwait(false);
                    break;
                }

                // An HTTP failure.
                int status = result.Status ?? 0;
                string error = OpenRouterErrorText.Format(status, result.Body, call.Key, call.Limits);
                GameLog.Debug("Chat call {0}: API error, status {1}, attempt {2}", call.Label, status, sendCount);
                if (status == 402 && !creditClampDone && TryClamp(call, body, result.Body))
                {
                    creditClampDone = true;
                    if (cancellationToken.IsCancellationRequested)
                    {
                        Record(call, sendCount, result, false);
                        throw new OperationCanceledException(cancellationToken);
                    }

                    call.Observer?.LineWritten(ModelCallLines.CreditHeadroom(MaxTokensOf(body)!.Value), false);
                    call.Observer?.FallbackUsed(ModelCallFallback.CreditClamp);
                    Record(call, sendCount, result, true);
                    continue;
                }

                bool retryStatus = willRetry && Array.IndexOf(RetryableStatuses, status) >= 0;
                call.Observer?.LineWritten(ModelCallLines.Failure(ModelCallOutcome.Http, retryCount + 1, MaxAttempts, retryStatus, httpStatus: status), true);
                if (!retryStatus)
                {
                    Record(call, sendCount, result, false);
                    return new ChatReply(status, call.Key.Redact(result.Body), error);
                }

                await RetryAfterDelayAsync(call, sendCount, result, ModelCallFallback.HttpStatusRetry, cancellationToken).ConfigureAwait(false);
                break;
            }
        }

        // Every pass above returns, throws or retries, so the loop cannot end by itself.
        throw new InvalidOperationException("The retry loop ended without a result.");
    }

    /// <summary>Waits the retry delay, then records the failed attempt as retried.</summary>
    /// <remarks>
    /// <para>Purpose: Reports an attempt once, when it is known whether it is retried. A cancel during the delay records it as not retried and throws.</para>
    /// <para>When to use: After a network error or a retryable status with a retry left.</para>
    /// <para>Expected outcome: The attempt is recorded and the fallback is reported.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled during the delay.</exception>
    private async Task RetryAfterDelayAsync(ChatCall call, int sendCount, AttemptResult result, ModelCallFallback fallback, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(timings.RetryDelay(), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
        {
            GameLog.Error(exception, "Chat call {0} was cancelled before its retry", call.Label);
            Record(call, sendCount, result, false);
            throw;
        }

        call.Observer?.FallbackUsed(fallback);
        Record(call, sendCount, result, true);
    }

    /// <summary>Applies a 402's affordable size to the body, when the reference would.</summary>
    /// <remarks>
    /// <para>Purpose: The size must be at least 512 and below the size that was sent.</para>
    /// <para>When to use: On the first 402 of a call.</para>
    /// <para>Expected outcome: True, with the key's limits noted and <c>max_tokens</c> lowered, or false with nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool TryClamp(ChatCall call, JsonObject body, string replyBody)
    {
        int? affordable = OpenRouterErrorText.AffordableTokens(replyBody);
        int? current = MaxTokensOf(body);
        if (affordable is not { } size || current is not { } sent || size < KeyLimits.MinMaxTokens || size >= sent)
        {
            return false;
        }

        call.Limits.NoteAffordableTokens(size);
        body["max_tokens"] = size;
        return true;
    }

    /// <summary>Lowers <c>max_tokens</c> to the size that the key can afford now.</summary>
    /// <remarks>
    /// <para>Purpose: Another call with the same key may have learned a smaller size since the body was made.</para>
    /// <para>When to use: Before every send.</para>
    /// <para>Expected outcome: <c>max_tokens</c> is the key's effective size, or unchanged when it is missing or not a positive whole number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void ApplyKeyLimits(JsonObject body, KeyLimits limits)
    {
        if (MaxTokensOf(body) is not { } requested)
        {
            return;
        }

        int effective = limits.EffectiveMaxTokens(requested);
        if (effective != requested)
        {
            GameLog.Debug("Lowering max_tokens from {0} to {1}", requested, effective);
            body["max_tokens"] = effective;
        }
    }

    /// <summary>Reads <c>max_tokens</c> when it is a positive whole number.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the resend rules against a body without a usable size.</para>
    /// <para>When to use: Before comparing or lowering the size.</para>
    /// <para>Expected outcome: The size, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int? MaxTokensOf(JsonObject body) =>
        body["max_tokens"] is JsonValue value && value.TryGetValue(out int tokens) && tokens > 0 ? tokens : null;

    /// <summary>Tells the observer about one finished attempt.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the outcome, the status, the time and the provider in one report.</para>
    /// <para>When to use: Once for each attempt, when it is known whether it is retried.</para>
    /// <para>Expected outcome: One call to the observer, if there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void Record(ChatCall call, int sendCount, AttemptResult result, bool isRetried)
    {
        bool ok = result.Outcome == ModelCallOutcome.Ok;
        string? provider = result.Outcome is ModelCallOutcome.Ok or ModelCallOutcome.Http
            ? OpenRouterErrorText.ProviderOf(result.Body, ok)
            : null;
        call.Observer?.AttemptFinished(new ModelCallAttempt
        {
            Label = call.Label,
            Attempt = sendCount,
            Outcome = result.Outcome,
            HttpStatus = result.Status,
            Duration = result.Duration,
            Provider = provider,
            IsRetried = isRetried,
        });
    }

    /// <summary>Logs an attempt that ended without a reply, with the key removed from its text.</summary>
    /// <remarks>
    /// <para>Purpose: The log needs the cause, while the player's text stays short.</para>
    /// <para>When to use: After a network error, a missed limit or a cancel.</para>
    /// <para>Expected outcome: One error line that never holds the key. A cancel, which a closing program, a changed model or an ended battle asks for, is one plain line with no stack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static void LogFailure(ChatCall call, AttemptResult result)
    {
        if (result.Outcome == ModelCallOutcome.Cancelled)
        {
            GameLog.Info("Chat call {0}: the attempt was cancelled", call.Label);
            return;
        }

        // The exception text could hold the key, so only its redacted text is logged.
        string text = call.Key.Redact(result.Failure ?? string.Empty);
        GameLog.Error(new HttpRequestException(text), "Chat call {0}: the attempt ended as {1}", call.Label, result.Outcome);
    }
}
