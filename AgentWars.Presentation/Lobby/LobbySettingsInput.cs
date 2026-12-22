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
/// <param name="TurnTimerMinutes">Minutes, or null for Off.</param>
/// <param name="PlayerDrops">What a dropped player's seat does.</param>
/// <param name="PauseOnDisconnect">Which matches pause when nobody is connected.</param>
/// <param name="KnockedOutSee">What a knocked-out player sees.</param>
/// <param name="HumanBeatLimit">The beat limit between players, or null for none.</param>
/// <param name="Battles">Which battles are offered.</param>
/// <param name="KnockedOutMayMessage">Whether a knocked-out player may still write to other humans.</param>
/// <param name="RevealDirectMessages">Whether direct messages between humans are revealed after the match.</param>
/// <param name="Setup">The game options of the solo screen (size, month, victory, fog, bonuses, agreements), or null when the host sent none.</param>
public sealed record LobbySettingsInput(int? TurnTimerMinutes, PlayerDrops PlayerDrops, PauseOnDisconnect PauseOnDisconnect, KnockedOutSee KnockedOutSee, int? HumanBeatLimit, HumanBattles Battles, bool KnockedOutMayMessage = false, bool RevealDirectMessages = false, LobbyOptions? Setup = null);
