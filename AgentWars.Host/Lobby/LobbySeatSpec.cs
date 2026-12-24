using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>What the lobby is given for one seat.</summary>
/// <remarks>
/// <para>Purpose: Holds the starting state of a seat, including what a settings file fixed.</para>
/// <para>When to use: When a lobby is made, from a dedicated host's settings file, from a new match's defaults or from a saved match.</para>
/// <para>Expected outcome: The lobby starts with the seat as described.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record LobbySeatSpec
{
    /// <summary>Whether a person, an AI commander or nobody plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the lobby offers the seat to players, lists a commander for it or keeps it shut.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Host.Runner.DedicatedLobby"/>, <see cref="AgentWars.Host.Hosting.HostedLobbies.BeginNew"/>, <see cref="AgentWars.Host.Hosting.NextLobby"/> and <see cref="LobbyContents.ForLoaded"/>; read by <see cref="LobbyTable"/>, which copies it into the seat's row.</para>
    /// <para>Expected outcome: Human, AI or closed; a saved match gives only human or AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKind Kind { get; init; }

    /// <summary>The name that a settings file or a saved match fixed for a human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the seat under that name, whoever sits there, and keeps it from being changed.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Host.Runner.DedicatedLobby"/> from the settings file and by <see cref="LobbyContents.ForLoaded"/> from a human seat's nickname; read by <see cref="LobbyTable"/> for the seat's holder.</para>
    /// <para>Expected outcome: Null when the name is free, and the holder's own name then shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FixedName { get; init; }

    /// <summary>The ID of the home region that a settings file or a saved match fixed for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the home from being changed in the lobby and from being picked by another seat.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Host.Runner.DedicatedLobby"/> from the settings file and by <see cref="LobbyContents.ForLoaded"/> from the saved home; read by <see cref="LobbyTable"/>.</para>
    /// <para>Expected outcome: Null when a player may pick the home; when set, it wins over <see cref="Home"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FixedHome { get; init; }

    /// <summary>The name that an AI seat's commander is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: Names the commander in the lobby and in the match that starts from it.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Host.Runner.DedicatedLobby"/>, <see cref="AgentWars.Host.Hosting.HostedLobbies.BeginNew"/>, <see cref="AgentWars.Host.Hosting.NextLobby"/> and <see cref="LobbyContents.ForLoaded"/>; read by <see cref="LobbyTable"/>, which copies it into the seat's row.</para>
    /// <para>Expected outcome: Text for an AI seat, <c>Commander</c> when nothing names it; empty for a human or closed seat from a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CommanderName { get; init; } = "";

    /// <summary>The ID of the model that leads an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows and keeps which model plays the seat; it is never a key.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Host.Runner.DedicatedLobby"/>, <see cref="AgentWars.Host.Hosting.HostedLobbies.BeginNew"/>, <see cref="AgentWars.Host.Hosting.NextLobby"/> and <see cref="LobbyContents.ForLoaded"/>; read by <see cref="LobbyTable"/>, which copies it into the seat's row.</para>
    /// <para>Expected outcome: A model ID such as an OpenRouter ID; null for a scripted commander or a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>Whether the seat of a saved match was already knocked out when it was saved.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the lobby show the seat as out, and lets the match start with nobody in it.</para>
    /// <para>When to use: Set by <see cref="LobbyContents.ForLoaded"/> from the saved seat; read by <see cref="LobbyTable"/>.</para>
    /// <para>Expected outcome: False for every seat of a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KnockedOut { get; init; }

    /// <summary>The ID of the home region that the seat starts with.</summary>
    /// <remarks>
    /// <para>Purpose: Presets the seat's home, which a player may change unless <see cref="FixedHome"/> is set.</para>
    /// <para>When to use: Set by <see cref="AgentWars.Host.Runner.DedicatedLobby"/>, <see cref="AgentWars.Host.Hosting.HostedLobbies.BeginNew"/>, <see cref="AgentWars.Host.Hosting.NextLobby"/> and <see cref="LobbyContents.ForLoaded"/>; read by <see cref="LobbyTable"/>, which copies it into the seat's row.</para>
    /// <para>Expected outcome: Null for no home yet; a saved match gives each seat its home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Home { get; init; }
}
