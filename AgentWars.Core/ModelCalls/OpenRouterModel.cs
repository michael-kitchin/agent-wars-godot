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
    /// <remarks>
    /// <para>Purpose: The text that a request sends.</para>
    /// <para>When to use: As the key of every lookup.</para>
    /// <para>Expected outcome: Compared ordinally.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>The display name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: What a player reads in a list.</para>
    /// <para>When to use: When showing or sorting models. Use <see cref="Id"/> without one.</para>
    /// <para>Expected outcome: The row's text, not trimmed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Name { get; init; }

    /// <summary>The trimmed description, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Helps a player choose.</para>
    /// <para>When to use: When showing one model.</para>
    /// <para>Expected outcome: Text from the service, so treat it as data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Description { get; init; }

    /// <summary>The price of a prompt token, kept as text, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Kept as text so that a very small price loses no digits.</para>
    /// <para>When to use: When showing costs.</para>
    /// <para>Expected outcome: US dollars, in invariant digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? PromptPrice { get; init; }

    /// <summary>The price of a completion token, kept as text, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Kept as text so that a very small price loses no digits.</para>
    /// <para>When to use: When showing costs.</para>
    /// <para>Expected outcome: US dollars, in invariant digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? CompletionPrice { get; init; }

    /// <summary>What the model says about reasoning, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Says which efforts a player may choose.</para>
    /// <para>When to use: By <see cref="ReasoningEfforts"/>.</para>
    /// <para>Expected outcome: Null when the row says nothing about reasoning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelReasoning? Reasoning { get; init; }

    /// <summary>The parameters that the model supports. Empty when the row lists none.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which fields a request may have.</para>
    /// <para>When to use: By the static methods of <see cref="ModelCapabilities"/>.</para>
    /// <para>Expected outcome: OpenRouter's parameter names, trimmed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> SupportedParameters { get; init; } = [];

    /// <summary>The largest reply that the model's provider allows, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for as large a reply as the model can give.</para>
    /// <para>When to use: By <see cref="RequestProfile.Resolve"/>.</para>
    /// <para>Expected outcome: A positive number of tokens, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? MaxCompletionTokens { get; init; }
}
