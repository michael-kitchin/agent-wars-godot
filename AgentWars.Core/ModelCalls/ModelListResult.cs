using System.Collections.Immutable;

namespace AgentWars.Core.ModelCalls;

/// <summary>The result of a model list call.</summary>
/// <remarks>
/// <para>Purpose: Holds the models or an error text, never both. Failures are described here and never thrown. Cancellation throws.</para>
/// <para>When to use: Returned by <see cref="OpenRouterClient.ListModelsAsync"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Models">The listed models, or null on failure. A body without a <c>data</c> array is an empty list.</param>
/// <param name="Error">The text for a player, or null on success.</param>
public sealed record ModelListResult(ImmutableArray<OpenRouterModel>? Models, string? Error)
{
    /// <summary>Makes a successful result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the either-or rule in one place.</para>
    /// <para>When to use: When the list was parsed.</para>
    /// <para>Expected outcome: A result with no error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="models">The listed models.</param>
    public static ModelListResult Success(ImmutableArray<OpenRouterModel> models) => new(models, null);

    /// <summary>Makes a failed result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the either-or rule in one place.</para>
    /// <para>When to use: When the call failed.</para>
    /// <para>Expected outcome: A result with an error and no models.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The text for a player.</param>
    public static ModelListResult Failure(string error) => new(null, error);
}
