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
    /// <summary>The turn timer in minutes, or null when it is off.</summary>
    /// <remarks>
    /// <para>Purpose: Holds how long players have to plan a turn before their staged orders commit.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> words it in the Turn timer row with <see cref="HumanOptionTexts.TurnTimerValue"/>, and <see cref="HostOptionCycle"/> changes it when the host picks another value.</para>
    /// <para>Expected outcome: A count of minutes, shown as <c>5:00, then staged orders commit</c>. Null shows <c>Off</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? TurnTimerMinutes { get; init; }

    /// <summary>What happens to the seat of a player who drops.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the Player drops option, which also decides whether the host is asked about a stand-in.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> words it in the Player drops row, <see cref="HostOptionCycle"/> changes it, and the Godot client's <c>NetworkSetupColumn</c> adds the stand-in choice when it is <see cref="PlayerDrops.AskHost"/>.</para>
    /// <para>Expected outcome: <see cref="PlayerDrops.StandingOrders"/> runs the side on its standing orders. <see cref="PlayerDrops.AskHost"/> asks the host seat what to do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlayerDrops PlayerDrops { get; init; }

    /// <summary>Which matches pause when a player disconnects.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the Pause option of a match with several people.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> words it in the Pause row, and <see cref="HostOptionCycle"/> changes it.</para>
    /// <para>Expected outcome: <see cref="PauseOnDisconnect.AnyMatch"/> pauses any match. <see cref="PauseOnDisconnect.AllHumanOnly"/> pauses only a match whose seats are all human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PauseOnDisconnect PauseOnDisconnect { get; init; }

    /// <summary>What a knocked-out player sees for the rest of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the option that decides whether a knocked-out player keeps their own view or watches every side.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> words it in its row, and <see cref="HostOptionCycle"/> changes it.</para>
    /// <para>Expected outcome: <see cref="KnockedOutSee.OwnView"/> keeps the player's own view. <see cref="KnockedOutSee.EverySide"/> shows every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required KnockedOutSee KnockedOutSee { get; init; }

    /// <summary>The most beats that a battle between two humans may last, or null for no limit.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the beat limit of battles between people.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> shows its row only when <see cref="LobbySettingsInput.Battles"/> is <see cref="HumanBattles.Every"/>, and <see cref="HostOptionCycle"/> changes it.</para>
    /// <para>Expected outcome: A count of beats. Null means the battle ends only when a side is wiped out or a player exits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? HumanBeatLimit { get; init; }

    /// <summary>Which tactical battles are offered to players.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the Battles option, which also decides whether the human beat limit row shows.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> words it in the Battles row, and <see cref="HostOptionCycle"/> changes it.</para>
    /// <para>Expected outcome: <see cref="HumanBattles.Off"/> offers none, <see cref="HumanBattles.HumanAgainstAi"/> offers battles against AI sides, and <see cref="HumanBattles.Every"/> also offers battles between humans.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HumanBattles Battles { get; init; }

    /// <summary>Whether a knocked-out player may still write to other humans.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the option that keeps a knocked-out player in the conversation.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> shows it as an on and off row, and <see cref="HostOptionCycle"/> toggles it.</para>
    /// <para>Expected outcome: True lets the player write. False, the default, silences them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KnockedOutMayMessage { get; init; }

    /// <summary>Whether the direct messages between humans are revealed after the match.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the option that opens the private messages of people once the match is over.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbyModel.Of"/> shows it as an on and off row, and <see cref="HostOptionCycle"/> toggles it.</para>
    /// <para>Expected outcome: True reveals them after the match. False, the default, keeps them private.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RevealDirectMessages { get; init; }

    /// <summary>The game options of the solo screen, such as size, month, victory, fog, bonuses and agreements, or null when the host sent none.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the match setup, which the host edits and joiners read.</para>
    /// <para>When to use: Set by the Godot client's <c>LobbyAdapter</c> from the host's lobby settings. <see cref="HostLobbySetup"/> words it for the setup rows, <see cref="NetworkShadow"/> copies it into the host's editable model, and the Godot client's <c>HostLobbyDriver</c> sends a changed copy back.</para>
    /// <para>Expected outcome: A <see cref="LobbyOptions"/>. Null leaves the setup rows empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyOptions? Setup { get; init; }
}
