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
    public string? DefaultEffort { get; init; }

    /// <summary>Whether reasoning is on by default, or null when the row does not say.</summary>
    public bool? DefaultEnabled { get; init; }

    /// <summary>Whether reasoning cannot be turned off, or null when the row does not say.</summary>
    public bool? Mandatory { get; init; }

    /// <summary>The efforts that the row lists. Empty when the row lists none.</summary>
    public ImmutableArray<string> SupportedEfforts { get; init; } = [];

    /// <summary>True when the row's <c>supported_efforts</c> is null, which means every known effort.</summary>
    public bool OffersEveryEffort { get; init; }
}
