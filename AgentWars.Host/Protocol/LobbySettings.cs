using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Host.Protocol;

/// <summary>The options of the match that the lobby shows and the host changes.</summary>
/// <remarks>
/// <para>Purpose: Holds the options that matter for several humans, so that every player can read them before the start.</para>
/// <para>When to use: In the lobby state and in the request that changes them.</para>
/// <para>Expected outcome: The host checks that each value is one that is offered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnTimerMinutes">The turn timer in minutes, or null for off.</param>
/// <param name="PlayerDrops">What happens when a player drops.</param>
/// <param name="PauseOnDisconnect">Which matches pause when nobody is connected.</param>
/// <param name="KnockedOutSee">What a knocked-out player sees.</param>
/// <param name="HumanBeatLimit">The beat limit between humans, or null for none.</param>
/// <param name="Battles">Which battles humans may fight.</param>
public sealed record LobbySettings(int? TurnTimerMinutes, PlayerDrops PlayerDrops, PauseOnDisconnect PauseOnDisconnect, KnockedOutSee KnockedOutSee, int? HumanBeatLimit, HumanBattles Battles)
{
    /// <summary>Whether a knocked-out human may still write to other humans.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every player read, before the start, who may still speak after being knocked out.</para>
    /// <para>When to use: In the lobby state and in the request that changes the options.</para>
    /// <para>Expected outcome: Off unless the host turned it on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KnockedOutMayMessage { get; init; }

    /// <summary>Whether the direct messages between humans are revealed after the match.</summary>
    /// <remarks>
    /// <para>Purpose: A player must know before joining whether private messages stay private.</para>
    /// <para>When to use: In the lobby state and in the request that changes the options.</para>
    /// <para>Expected outcome: Off unless the host turned it on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RevealDirectMessages { get; init; }

    /// <summary>The game options besides the human ones, or null when the host's own defaults apply.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every player read the map's forces and rules before the start, and lets the host player edit them in the lobby.</para>
    /// <para>When to use: In the lobby state and in the request that changes the options.</para>
    /// <para>Expected outcome: Checked by <see cref="LobbyGameSetup.IsOffered"/> when it arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyGameSetup? Setup { get; init; }

    /// <summary>Tells whether every value is one that the match offers.</summary>
    /// <remarks>
    /// <para>Purpose: A request from the network is checked before it is kept.</para>
    /// <para>When to use: Before the host stores a change.</para>
    /// <para>Expected outcome: True when each value is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOffered() =>
        (TurnTimerMinutes is null || HumanSettings.IsOffered(TurnTimerMinutes.Value))
        && Enum.IsDefined(PlayerDrops) && Enum.IsDefined(PauseOnDisconnect) && Enum.IsDefined(KnockedOutSee) && Enum.IsDefined(Battles)
        && (HumanBeatLimit is null || HumanBeatLimits.IsOffered(HumanBeatLimit.Value))
        && (Setup is null || Setup.IsOffered());
}
