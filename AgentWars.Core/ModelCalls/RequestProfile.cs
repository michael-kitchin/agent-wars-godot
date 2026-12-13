using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The resolved choices for one request.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OrdersRequestProfile</c>: what a model can do and what a seat asked for, in one value.</para>
/// <para>When to use: Made by <see cref="Resolve"/> before a body is built.</para>
/// <para>Expected outcome: An immutable record. An unknown model gets <see cref="Baseline"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RequestProfile
{
    /// <summary>The reply size used for a model that names none. Same as the reference's order flow budget.</summary>
    public const int DefaultMaxTokens = 8192;

    /// <summary>The profile of a model that the list does not know: tools work, nothing else is sent.</summary>
    public static readonly RequestProfile Baseline = new()
    {
        ReasoningEffort = null,
        EffectiveReasoningEffort = null,
        StructuredOutputs = false,
        ToolCalling = true,
        ToolChoice = true,
        PreferredMaxTokens = DefaultMaxTokens,
        ProviderSort = ProviderSort.Throughput,
    };

    /// <summary>The effort to send, or null to leave it to the model.</summary>
    public required string? ReasoningEffort { get; init; }

    /// <summary>The effort the model will use: the choice, or else its default.</summary>
    public required string? EffectiveReasoningEffort { get; init; }

    /// <summary>Whether the model takes a response format.</summary>
    public required bool StructuredOutputs { get; init; }

    /// <summary>Whether the model takes tools.</summary>
    public required bool ToolCalling { get; init; }

    /// <summary>Whether the model takes <c>tool_choice</c>.</summary>
    public required bool ToolChoice { get; init; }

    /// <summary>The reply size to ask for, before the key's limits apply.</summary>
    public required int PreferredMaxTokens { get; init; }

    /// <summary>How OpenRouter should pick a provider.</summary>
    public required ProviderSort ProviderSort { get; init; }

    /// <summary>Resolves the profile for a model and a seat's choices.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveOrdersRequestProfile</c> without the environment switch. The reply size is the model's advertised limit, or the base size without one.</para>
    /// <para>When to use: Before building each request.</para>
    /// <para>Expected outcome: The profile of the model, or <see cref="Baseline"/> with the seat's sort and the base size for an unknown model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null when the list does not know it.</param>
    /// <param name="chosenEffort">The seat's effort choice, or null.</param>
    /// <param name="sort">The seat's provider choice.</param>
    /// <param name="baseMaxTokens">The reply size for a model with no advertised limit.</param>
    public static RequestProfile Resolve(OpenRouterModel? model, string? chosenEffort, ProviderSort sort, int baseMaxTokens = DefaultMaxTokens)
    {
        GameLog.Debug("Resolving the request profile for model {0}, known {1}", model?.Id, model is not null);
        if (model is null)
        {
            return Baseline with { PreferredMaxTokens = baseMaxTokens, ProviderSort = sort };
        }

        return new RequestProfile
        {
            ReasoningEffort = ReasoningEfforts.Requested(model, chosenEffort),
            EffectiveReasoningEffort = ReasoningEfforts.Effective(model, chosenEffort),
            StructuredOutputs = ModelCapabilities.SupportsStructuredOutputs(model),
            ToolCalling = ModelCapabilities.SupportsToolCalling(model),
            ToolChoice = ModelCapabilities.SupportsToolChoice(model),
            PreferredMaxTokens = model.MaxCompletionTokens is > 0 ? model.MaxCompletionTokens.Value : baseMaxTokens,
            ProviderSort = sort,
        };
    }
}
