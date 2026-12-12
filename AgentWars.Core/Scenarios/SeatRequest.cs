using AgentWars.Core.Seats;

namespace AgentWars.Core.Scenarios;

/// <summary>A request for one seat of a new match.</summary>
/// <remarks>
/// <para>Purpose: Holds the kind, the home the player picked, the doctrine choice and the nickname.</para>
/// <para>When to use: In a <see cref="NewMatchRequest"/>.</para>
/// <para>Expected outcome: An immutable value that the host checks before use.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Whether a person or a commander plays the seat.</param>
/// <param name="HomeId">The home ID, or null or blank to take the first free home other than Antarctica.</param>
/// <param name="Doctrine">The doctrine choice, used by AI seats.</param>
/// <param name="Nickname">The nickname that the player typed, or null.</param>
public sealed record SeatRequest(SeatKind Kind, string? HomeId = null, DoctrineChoice Doctrine = DoctrineChoice.Balanced, string? Nickname = null);
