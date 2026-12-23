using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Lobby;

/// <summary>The options for several humans, as the host sent them.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="HostLobbyModel"/>. The values are the rules' own enums, which this project already sees.</para>
/// <para>When to use: Built by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbySettingsInput
{
    /// <summary>Minutes, or null for Off.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies minutes, or null for Off.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? TurnTimerMinutes { get; init; }

    /// <summary>What a dropped player's seat does.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what a dropped player's seat does.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlayerDrops PlayerDrops { get; init; }

    /// <summary>Which matches pause when nobody is connected.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies which matches pause when nobody is connected.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PauseOnDisconnect PauseOnDisconnect { get; init; }

    /// <summary>What a knocked-out player sees.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what a knocked-out player sees.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required KnockedOutSee KnockedOutSee { get; init; }

    /// <summary>The beat limit between players, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the beat limit between players, or null for none.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? HumanBeatLimit { get; init; }

    /// <summary>Which battles are offered.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies which battles are offered.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HumanBattles Battles { get; init; }

    /// <summary>Whether a knocked-out player may still write to other humans.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a knocked-out player may still write to other humans.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KnockedOutMayMessage { get; init; }

    /// <summary>Whether direct messages between humans are revealed after the match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether direct messages between humans are revealed after the match.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RevealDirectMessages { get; init; }

    /// <summary>The game options of the solo screen (size, month, victory, fog, bonuses, agreements), or null when the host sent none.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the game options of the solo screen (size, month, victory, fog, bonuses, agreements), or null when the host sent none.</para>
    /// <para>When to use: Set it when a <see cref="LobbySettingsInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyOptions? Setup { get; init; }
}
