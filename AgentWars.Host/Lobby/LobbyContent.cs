using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>What a lobby starts with.</summary>
/// <remarks>
/// <para>Purpose: Describes the map, the seats and the options of the match that the players gather for.</para>
/// <para>When to use: When a lobby is made.</para>
/// <para>Expected outcome: The lobby shows it and lets the right people change it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map.</param>
/// <param name="Seats">The seats, in order. At most the map's most sides.</param>
/// <param name="Settings">The options.</param>
/// <param name="Dedicated">Whether the host has no player of its own, and the settings file decides the rest.</param>
/// <param name="Loaded">Whether the lobby is that of a saved match, whose map, options and seats are fixed.</param>
internal sealed record LobbyContent(MapSummary Map, ImmutableArray<LobbySeatSpec> Seats, LobbySettings Settings, bool Dedicated, bool Loaded)
{
    /// <summary>The name that the host player's own client is shown with until it changes it.</summary>
    /// <remarks>
    /// <para>Purpose: The host player's client does not sign in, so it has no name from the register.</para>
    /// <para>When to use: When the lobby names the holder of a seat that the host player took.</para>
    /// <para>Expected outcome: "Host" unless the caller says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string HostName { get; init; } = "Host";

    /// <summary>Whether the options already hold a human battles value that somebody chose.</summary>
    /// <remarks>
    /// <para>Purpose: Until a value is chosen, the lobby sets the option from the seats: every battle when all seats are human, otherwise battles against AI only.</para>
    /// <para>When to use: Set when the opener knows the value was chosen, such as a settings file that names it.</para>
    /// <para>Expected outcome: False leaves the option to the seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BattlesPicked { get; init; }

    /// <summary>The seat that the host player's own client takes when it attaches, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby of another match seats the host player where they sat in the match before.</para>
    /// <para>When to use: Set by the next lobby of a hosted game.</para>
    /// <para>Expected outcome: The host's client holds the seat as soon as it is attached, when the seat is human and free.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? LocalSeat { get; init; }

    /// <summary>Finds a map by its ID, for a change of map.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby knows only the map it has, and the host knows which maps are installed.</para>
    /// <para>When to use: When the host player asks for another map. Null refuses every change.</para>
    /// <para>Expected outcome: The summary of an installed map, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<string, AgentWars.Core.Maps.MapSummary?>? FindMap { get; init; }
}
