using System.Collections.Immutable;

namespace AgentWars.Core.ModelCalls;

/// <summary>One model of OpenRouter's list.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OpenRouterModel</c>: the fields that the request choices need. A missing or wrongly typed field is null or empty.</para>
/// <para>When to use: Made by <see cref="OpenRouterModelList"/> and remembered by <see cref="ModelCapabilities"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OpenRouterModel
{
    /// <summary>The model's identifier, such as <c>openai/gpt-4o</c>. Never empty.</summary>
    public required string Id { get; init; }

    /// <summary>The display name, or null.</summary>
    public string? Name { get; init; }

    /// <summary>The trimmed description, or null.</summary>
    public string? Description { get; init; }

    /// <summary>The price of a prompt token, kept as text, or null.</summary>
    public string? PromptPrice { get; init; }

    /// <summary>The price of a completion token, kept as text, or null.</summary>
    public string? CompletionPrice { get; init; }

    /// <summary>What the model says about reasoning, or null.</summary>
    public ModelReasoning? Reasoning { get; init; }

    /// <summary>The parameters that the model supports. Empty when the row lists none.</summary>
    public ImmutableArray<string> SupportedParameters { get; init; } = [];

    /// <summary>The largest reply that the model's provider allows, or null.</summary>
    public int? MaxCompletionTokens { get; init; }
}
