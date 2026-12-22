using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>What the Players tab is made from.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="PlayersTabModel"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The seats.</param>
/// <param name="YouControl">Whether this client has the player controls.</param>
/// <param name="YouHost">Whether this client is the host player's own.</param>
/// <param name="Dedicated">Whether the host has no player of its own.</param>
/// <param name="DoorOpen">Whether the host's door is open, which the host player's own client knows.</param>
/// <param name="JoinAddress">The address players join by, or null.</param>
/// <param name="Paused">Whether the match is paused.</param>
public sealed record PlayersTabInput(ImmutableArray<PlayerRowInput> Rows, bool YouControl, bool YouHost, bool Dedicated, bool DoorOpen, string? JoinAddress, bool Paused);
