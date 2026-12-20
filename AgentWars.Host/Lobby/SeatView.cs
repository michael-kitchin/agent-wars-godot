using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>A seat of the lobby as the rules read it.</summary>
/// <remarks>
/// <para>Purpose: Gathers who plays a seat and what is known about it, so that the checks need no access to the table.</para>
/// <para>When to use: By the start check and the state that is sent.</para>
/// <para>Expected outcome: A copy that does not change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The seat number, from 1.</param>
/// <param name="Kind">Who plays it.</param>
/// <param name="HomeId">The home that counts for the seat, the fixed one or the picked one, or null.</param>
/// <param name="Holder">The player who holds a human seat, or null.</param>
/// <param name="KnockedOut">Whether the seat of a saved match was out.</param>
/// <param name="HandedToAi">Whether the host player gave the seat to the AI after the load.</param>
/// <param name="FixedName">A name that the settings file fixed, or null.</param>
/// <param name="HomeFixed">Whether the settings file fixed the home.</param>
/// <param name="CommanderName">The name an AI seat is shown with.</param>
/// <param name="Model">The model of an AI seat, or null.</param>
internal sealed record SeatView(int Number, LobbySeatKind Kind, string? HomeId, HolderView? Holder, bool KnockedOut, bool HandedToAi, string? FixedName, bool HomeFixed, string CommanderName, string? Model);

/// <summary>The player who holds a seat of the lobby.</summary>
/// <remarks>
/// <para>Purpose: Names the player and says whether they are there.</para>
/// <para>When to use: In a seat view.</para>
/// <para>Expected outcome: Read only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The name the player is shown with.</param>
/// <param name="Connected">Whether the player is connected.</param>
/// <param name="PlayerId">The register's ID, or null for the host player's own client.</param>
/// <param name="Person">The name the person signed in with when <paramref name="Name"/> is the side's saved name, else null.</param>
internal sealed record HolderView(string Name, bool Connected, string? PlayerId, string? Person = null);
