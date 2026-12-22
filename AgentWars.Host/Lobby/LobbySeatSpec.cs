using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>What the lobby is given for one seat.</summary>
/// <remarks>
/// <para>Purpose: Holds the starting state of a seat, including what a settings file fixed.</para>
/// <para>When to use: When a lobby is made, from a dedicated host's settings file, from a new match's defaults or from a saved match.</para>
/// <para>Expected outcome: The lobby starts with the seat as described.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Who plays the seat.</param>
/// <param name="FixedName">A name that the settings file fixed, or null.</param>
/// <param name="FixedHome">A home region that the settings file fixed, or null.</param>
/// <param name="CommanderName">The name an AI seat is shown with.</param>
/// <param name="Model">The model that leads an AI seat, or null. Never a key.</param>
/// <param name="KnockedOut">Whether the seat of a saved match was out when it was saved.</param>
/// <param name="Home">A home picked at the start, or null. A saved match gives each seat its home.</param>
internal sealed record LobbySeatSpec(LobbySeatKind Kind, string? FixedName = null, string? FixedHome = null, string CommanderName = "", string? Model = null, bool KnockedOut = false, string? Home = null);
