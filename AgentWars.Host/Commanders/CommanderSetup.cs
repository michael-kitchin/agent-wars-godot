using AgentWars.Core.ModelCalls;

namespace AgentWars.Host.Commanders;

/// <summary>What a player chose for one AI commander, key included.</summary>
/// <remarks>
/// <para>Purpose: The key, model, reasoning effort and provider sort of one AI side. Doctrine and nickname travel in the seat request, so they are not here.</para>
/// <para>When to use: Handed from the client to the host when a match starts. It never crosses the protocol, and nothing that a client or the protocol can see holds it.</para>
/// <para>Expected outcome: An immutable value. <see cref="ToString"/> shows the key as its placeholder.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The key, or null when none was entered.</param>
/// <param name="ModelId">The model's ID, or null when none was chosen.</param>
/// <param name="Effort">The reasoning effort, or null for the model's default.</param>
/// <param name="Sort">How the provider is chosen.</param>
public sealed record CommanderSetup(ApiKey? Key, string? ModelId, string? Effort, ProviderSort Sort)
{
    /// <summary>Whether the seat can be led by a model.</summary>
    /// <remarks>
    /// <para>Purpose: A seat without a key or a model is played by the built-in commander.</para>
    /// <para>When to use: When a match is wired.</para>
    /// <para>Expected outcome: True only when both a key and a model are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanPlan => Key is not null && ModelId is not null;
}
