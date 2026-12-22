using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions.StandIns;

/// <summary>How the stand-in commander is set up: its own key, model, reasoning, provider and doctrine.</summary>
/// <remarks>
/// <para>Purpose: The host's choice of a commander for a seat whose player dropped. It belongs to the host and never stands in for another commander's key, nor does another commander's key stand in for it.</para>
/// <para>When to use: Put it in the options of a session that may answer "stand-in". A session without it refuses that answer.</para>
/// <para>Expected outcome: An immutable value. Its key is an <see cref="ApiKey"/>, which prints as a placeholder, so no log line or message shows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The key of the stand-in's model service.</param>
/// <param name="ModelId">The model's identifier.</param>
/// <param name="Effort">The reasoning effort, or null for the model's default.</param>
/// <param name="Sort">How the provider is chosen.</param>
/// <param name="Doctrine">The doctrine that the stand-in plays by, or random.</param>
public sealed record StandInSetup(ApiKey Key, string ModelId, string? Effort, ProviderSort Sort, DoctrineChoice Doctrine);
