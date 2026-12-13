using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>One chat call with its one-time resends.</summary>
/// <remarks>
/// <para>Purpose: Sends the request and, when a model rejects a parameter, sends again once as <see cref="RequestFallbacks"/> says. Each resend writes the reference's line and reports its fallback to the observer.</para>
/// <para>When to use: By <see cref="OpenRouterClient"/>, once for each call.</para>
/// <para>Expected outcome: The last reply, successful or not.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the caller cancels.</para>
/// </remarks>
/// <param name="transport">Sends each body.</param>
/// <param name="capabilities">The client's memory of models.</param>
/// <param name="limits">The limits of the seat's key.</param>
/// <param name="model">The seat's model.</param>
/// <param name="request">The caller's request, already copied.</param>
/// <param name="profile">The model's profile.</param>
internal sealed class ChatExchange(
    ChatTransport transport,
    ModelCapabilities capabilities,
    KeyLimits limits,
    SeatModel model,
    ChatRequest request,
    RequestProfile profile)
{
    /// <summary>The seat's model ID, as the capabilities know it.</summary>
    /// <remarks>
    /// <para>Purpose: The memory of rejected parameters uses the ID without a <c>:nitro</c> suffix.</para>
    /// <para>When to use: For every question to the capabilities.</para>
    /// <para>Expected outcome: The ID from the seat's choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string ModelId => model.ModelId;

    /// <summary>Sends the call.</summary>
    /// <remarks>
    /// <para>Purpose: The outermost rule: the response format. Without a format, or after the model rejected it earlier, it only runs the inner rules.</para>
    /// <para>When to use: Once for each call.</para>
    /// <para>Expected outcome: The reply of the last send.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    /// <param name="cancellationToken">The caller's token.</param>
    public async Task<ChatReply> RunAsync(CancellationToken cancellationToken)
    {
        GameLog.Debug("Chat exchange {0} for model {1}", request.Label, ModelId);
        bool useFormat = request.ResponseFormat is not null
            && profile.StructuredOutputs
            && !capabilities.Has(ModelQuirk.StructuredOutputsRejected, ModelId);
        if (!useFormat)
        {
            return await SendPreparedAsync(false, cancellationToken).ConfigureAwait(false);
        }

        ChatReply first = await SendPreparedAsync(true, cancellationToken).ConfigureAwait(false);
        if (!RequestFallbacks.RejectsResponseFormat(first))
        {
            return first;
        }

        GameLog.Info("Chat exchange {0}: the structured output request was rejected with status {1}", request.Label, first.Status);
        cancellationToken.ThrowIfCancellationRequested();
        request.Observer?.LineWritten(RequestFallbacks.StructuredOutputLine, false);
        request.Observer?.FallbackUsed(ModelCallFallback.StructuredOutputDropped);
        ChatReply retry = await SendPreparedAsync(false, cancellationToken).ConfigureAwait(false);
        if (retry.Error is null)
        {
            capabilities.Mark(ModelQuirk.StructuredOutputsRejected, ModelId);
        }

        return retry;
    }

    /// <summary>Sends, then applies the cache and joined messages rules in order.</summary>
    /// <remarks>
    /// <para>Purpose: The middle rules: the cache mark, the joined messages, and the cache mark again, in the order of the reference.</para>
    /// <para>When to use: By <see cref="RunAsync"/>, with and without the response format.</para>
    /// <para>Expected outcome: The reply of the last send. A rule whose quirk is already remembered is skipped.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    private async Task<ChatReply> SendPreparedAsync(bool includeFormat, CancellationToken cancellationToken)
    {
        ChatReply reply = await SendRecoveringToolChoiceAsync(includeFormat, cancellationToken).ConfigureAwait(false);
        foreach (PreparedRule rule in RequestFallbacks.PreparedRules)
        {
            if (reply.Error is not { } error || !rule.Rejects(error) || capabilities.Has(rule.Quirk, ModelId))
            {
                continue;
            }

            GameLog.Info("Chat exchange {0}: {1} rejected with status {2}", request.Label, rule.Quirk, reply.Status);
            cancellationToken.ThrowIfCancellationRequested();
            request.Observer?.LineWritten(rule.Line, false);
            request.Observer?.FallbackUsed(rule.Fallback);
            capabilities.Mark(rule.Quirk, ModelId);
            reply = await SendRecoveringToolChoiceAsync(includeFormat, cancellationToken).ConfigureAwait(false);
        }

        return reply;
    }

    /// <summary>Sends, and resends once with automatic tool choice when the model rejects a required one.</summary>
    /// <remarks>
    /// <para>Purpose: The innermost rule, around every send.</para>
    /// <para>When to use: By <see cref="SendPreparedAsync"/>.</para>
    /// <para>Expected outcome: The reply of the last send. The model is marked only when the resend succeeds.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    private async Task<ChatReply> SendRecoveringToolChoiceAsync(bool includeFormat, CancellationToken cancellationToken)
    {
        ToolChoice? choice = ChatRequestBody.EffectiveToolChoice(request, profile, capabilities.Has(ModelQuirk.RequiredToolChoiceRejected, ModelId));
        ChatReply reply = await SendAsync(includeFormat, choice, cancellationToken).ConfigureAwait(false);
        if (reply.Error is null || choice != ToolChoice.Required || !RequestFallbacks.RejectsRequiredToolChoice(reply))
        {
            return reply;
        }

        GameLog.Info("Chat exchange {0}: the required tool choice was rejected with status {1}", request.Label, reply.Status);
        cancellationToken.ThrowIfCancellationRequested();
        request.Observer?.LineWritten(RequestFallbacks.ToolChoiceLine, false);
        request.Observer?.FallbackUsed(ModelCallFallback.ToolChoiceAuto);
        ChatReply retry = await SendAsync(includeFormat, ToolChoice.Auto, cancellationToken).ConfigureAwait(false);
        if (retry.Error is null)
        {
            capabilities.Mark(ModelQuirk.RequiredToolChoiceRejected, ModelId);
        }

        return retry;
    }

    /// <summary>Builds the body from the model's current marks and sends it.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a new body each time, because a rule may have marked the model since the last one.</para>
    /// <para>When to use: For every send and resend.</para>
    /// <para>Expected outcome: The transport's reply.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    private Task<ChatReply> SendAsync(bool includeFormat, ToolChoice? choice, CancellationToken cancellationToken)
    {
        bool cacheMark = PromptCacheBreakpoint.UsesExplicitCache(ModelId) && !capabilities.Has(ModelQuirk.CacheBreakpointDropped, ModelId);
        bool join = capabilities.Has(ModelQuirk.SituationMessagesJoined, ModelId);
        int maxTokens = limits.EffectiveMaxTokens(profile.PreferredMaxTokens);
        var choices = new BodyChoices(includeFormat, choice, cacheMark, join);
        var body = ChatRequestBody.Build(request, model, profile, choices, maxTokens);
        return transport.SendAsync(new ChatCall(model.Key, limits, body, request.Label, request.Observer), cancellationToken);
    }
}
