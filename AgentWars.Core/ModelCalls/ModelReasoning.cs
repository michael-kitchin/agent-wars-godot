using System.Collections.Immutable;

namespace AgentWars.Core.ModelCalls;

/// <summary>What a model says about its reasoning.</summary>
/// <remarks>
/// <para>Purpose: Holds the <c>reasoning</c> object of a model row. A null <c>supported_efforts</c> in the row means that every known effort is offered, and a missing one means that none is. The two are kept apart with <see cref="OffersEveryEffort"/>.</para>
/// <para>When to use: Read through <see cref="OpenRouterModel.Reasoning"/> and <see cref="ReasoningEfforts"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ModelReasoning
{
    /// <summary>The effort that the model uses when none is sent, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a player what a model does when nothing is chosen.</para>
    /// <para>When to use: By <see cref="ReasoningEfforts.Default"/>.</para>
    /// <para>Expected outcome: The row's text, trimmed. It may name an effort that the model does not list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? DefaultEffort { get; init; }

    /// <summary>Whether reasoning is on by default, or null when the row does not say.</summary>
    /// <remarks>
    /// <para>Purpose: Kept from the row for a screen that explains a model.</para>
    /// <para>When to use: When showing a model.</para>
    /// <para>Expected outcome: The row's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? DefaultEnabled { get; init; }

    /// <summary>Whether reasoning cannot be turned off, or null when the row does not say.</summary>
    /// <remarks>
    /// <para>Purpose: Such a model cannot take the effort <c>none</c>.</para>
    /// <para>When to use: By <see cref="ReasoningEfforts.Selectable"/>.</para>
    /// <para>Expected outcome: The row's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? Mandatory { get; init; }

    /// <summary>The efforts that the row lists. Empty when the row lists none.</summary>
    /// <remarks>
    /// <para>Purpose: The choices that a player may make for this model.</para>
    /// <para>When to use: When <see cref="OffersEveryEffort"/> is false.</para>
    /// <para>Expected outcome: The row's texts, in its order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> SupportedEfforts { get; init; } = [];

    /// <summary>True when the row's <c>supported_efforts</c> is null, which means every known effort.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a null list apart from a missing one, which means that no effort can be chosen.</para>
    /// <para>When to use: Before reading <see cref="SupportedEfforts"/>.</para>
    /// <para>Expected outcome: False when the row has a list or no such field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OffersEveryEffort { get; init; }
}
