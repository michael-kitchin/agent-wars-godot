namespace AgentWars.Core.ModelCalls;

/// <summary>What one seat plays with.</summary>
/// <remarks>
/// <para>Purpose: Bundles the seat's own key, model and choices for one call.</para>
/// <para>When to use: Pass it to <c>OpenRouterClient.SendAsync</c>.</para>
/// <para>Expected outcome: An immutable record. Printing it never shows the key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The seat's key.</param>
/// <param name="ModelId">The model ID, such as <c>openai/gpt-4o</c>.</param>
/// <param name="Effort">The reasoning effort the seat chose, or null for the model's default.</param>
/// <param name="Sort">How OpenRouter should pick a provider.</param>
public sealed record SeatModel(ApiKey Key, string ModelId, string? Effort, ProviderSort Sort);
