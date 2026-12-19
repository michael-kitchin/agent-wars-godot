using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>The whole lobby, for one client.</summary>
/// <remarks>
/// <para>Purpose: Gives a client everything the lobby screen shows, and what it may do.</para>
/// <para>When to use: To each client on every change of the lobby.</para>
/// <para>Expected outcome: The client replaces its copy. It holds no key, no token and no other player's ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The map.</param>
/// <param name="Seats">The seats.</param>
/// <param name="Settings">The options.</param>
/// <param name="HostOpen">Whether the host lets other computers in.</param>
/// <param name="StartWaits">What holds the start back, as facts.</param>
/// <param name="CanStart">Whether the start would go ahead now.</param>
/// <param name="StartNeedsConfirmation">Whether the start needs the confirmed flag, because empty seats would be left out.</param>
/// <param name="YouControl">Whether this client may start the match and release and remove players.</param>
/// <param name="YouHost">Whether this client is the host player, who changes the map, options and seats.</param>
/// <param name="Dedicated">Whether the host has no player of its own.</param>
/// <param name="Loaded">Whether the lobby is that of a saved match, whose map, options and seats are fixed.</param>
/// <param name="YourSeat">The seat that this client holds, or null.</param>
public sealed record LobbyStateUpdate(
    string MapId,
    ImmutableArray<LobbySeat> Seats,
    LobbySettings Settings,
    bool HostOpen,
    ImmutableArray<StartReason> StartWaits,
    bool CanStart,
    bool StartNeedsConfirmation,
    bool YouControl,
    bool YouHost,
    bool Dedicated,
    bool Loaded,
    int? YourSeat) : HostMessage;
