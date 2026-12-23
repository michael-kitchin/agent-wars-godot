using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>What one commander has cost.</summary>
/// <remarks>
/// <para>Purpose: Everyone sees what the AI commanders cost, so the cost reaches every row.</para>
/// <para>When to use: Built by a thin adapter in the client from a host message, and read by <see cref="PlayersFeedModel"/>.</para>
/// <para>Expected outcome: An immutable record that holds no decision.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that the commander plays.</param>
/// <param name="Model">The model's ID, or null for the built-in commander.</param>
/// <param name="CostUsd">What its calls cost in this match, in US dollars.</param>
/// <param name="Consultations">How many consultations finished.</param>
public sealed record PlayersFeedCommander(int Seat, string? Model, double CostUsd, int Consultations)
{
    /// <summary>When the commander's last consultation finished, on this computer's own clock in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends how long ago it was. The adapter turns that into a moment on this computer's clock, so the tab can add the time that has passed since.</para>
    /// <para>When to use: Read it with <see cref="Consultations"/>.</para>
    /// <para>Expected outcome: Null before the first consultation, or when the host sent none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? ConsultedAtMilliseconds { get; init; }
}
