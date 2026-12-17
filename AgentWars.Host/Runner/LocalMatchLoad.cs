using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Runner;

/// <summary>What a client asks for to go on with a saved match in its own process.</summary>
/// <remarks>
/// <para>Purpose: Gives <see cref="LocalMatch.LoadAsync"/> the opened match, the keys of the AI seats and the models' shelf.</para>
/// <para>When to use: After <see cref="SavedMatch.OpenAsync"/> succeeded.</para>
/// <para>Expected outcome: An immutable value. The key function is called for the seats whose stored commander names a model, and returns null for none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Opened">The opened match, which the local match disposes.</param>
/// <param name="KeyOf">Gives the key for a seat, or null when there is none.</param>
/// <param name="Models">The shelf of the models' client, or null when no model plays.</param>
/// <param name="AutoStartAi">Whether the models plan at once. A client load sets it to false.</param>
public sealed record LocalMatchLoad(OpenedMatch Opened, Func<SeatId, ApiKey?> KeyOf, ModelShelf? Models, bool AutoStartAi);
