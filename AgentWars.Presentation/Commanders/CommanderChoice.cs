using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>What one AI row holds, without its key.</summary>
/// <remarks>
/// <para>Purpose: The model, reasoning effort, provider sort, doctrine and nickname of a commander. The key is kept apart, in the client, and no type of this project has a member that can hold one.</para>
/// <para>When to use: By the new-game screen, for each AI row, and by the copy rules.</para>
/// <para>Expected outcome: An immutable value. The reasoning effort is null for the model's default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ModelId">The model's ID, or null when none was chosen.</param>
/// <param name="Effort">The reasoning effort, or null for the model's default.</param>
/// <param name="Sort">How the provider is chosen.</param>
/// <param name="Doctrine">The doctrine choice.</param>
/// <param name="Nickname">The nickname as shown in the field.</param>
public sealed record CommanderChoice(string? ModelId, string? Effort, ProviderSort Sort, DoctrineChoice Doctrine, string Nickname)
{
    /// <summary>A commander with no model.</summary>
    /// <remarks>
    /// <para>Purpose: The starting choice of a row: no model, Highest Throughput, Balanced and no nickname.</para>
    /// <para>When to use: For a row that nothing has set.</para>
    /// <para>Expected outcome: The same value each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CommanderChoice None { get; } = new(null, null, ProviderSort.Throughput, DoctrineChoice.Balanced, string.Empty);

    /// <summary>Whether a model was chosen.</summary>
    /// <remarks>
    /// <para>Purpose: A row without a model is played by the built-in commander.</para>
    /// <para>When to use: When summarising a row.</para>
    /// <para>Expected outcome: True when the model's ID is not blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasModel => !string.IsNullOrWhiteSpace(ModelId);
}
