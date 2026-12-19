using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Runner;

/// <summary>One seat of the settings file of a dedicated host.</summary>
/// <remarks>
/// <para>Purpose: Names what the file fixes for a seat: its kind, and optionally a name, a home region and, for an AI seat, its commander.</para>
/// <para>When to use: Made by <see cref="DedicatedSettings"/>.</para>
/// <para>Expected outcome: A seat whose commander values were checked. A human seat has the default commander, which nothing reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Human or AI.</param>
/// <param name="Name">The name that the seat keeps, or null to let its player or the commander choose.</param>
/// <param name="Home">The ID of the home region that the seat keeps, or null to let its player choose.</param>
/// <param name="Commander">What leads an AI seat.</param>
public sealed record DedicatedSeat(SeatKind Kind, string? Name, string? Home, DedicatedCommander Commander)
{
    /// <summary>The OpenRouter key of a seat that a model leads, read from the environment and never from the file.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the match build a commander for the seat.</para>
    /// <para>When to use: Read when the match is built.</para>
    /// <para>Expected outcome: Null for a seat that a scripted commander leads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ApiKey? Key { get; init; }
}

/// <summary>What leads an AI seat of a dedicated host.</summary>
/// <remarks>
/// <para>Purpose: Holds the console's per-seat commander values, as parsed by the same code.</para>
/// <para>When to use: Part of <see cref="DedicatedSeat"/>.</para>
/// <para>Expected outcome: A null model means a scripted commander.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Model">The OpenRouter model ID, or null for a scripted commander.</param>
/// <param name="Effort">The reasoning effort, or null for the default.</param>
/// <param name="Sort">How the provider is chosen.</param>
/// <param name="Doctrine">The doctrine, which is random unless the file says.</param>
public sealed record DedicatedCommander(string? Model, string? Effort, ProviderSort Sort, DoctrineChoice Doctrine);
