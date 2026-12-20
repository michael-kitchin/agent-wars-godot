using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Lobby;

/// <summary>The labels, choices and tips of the options for several humans.</summary>
/// <remarks>
/// <para>Purpose: One home for the words of Turn timer, Battles offered, Beat limit between players, Player drops, Pause on disconnect and Knocked-out players see, so the host lobby and the Match tab of Settings say the same.</para>
/// <para>When to use: By the host lobby's option rows and by the Match tab.</para>
/// <para>Expected outcome: Fixed words and lists of the choices the host accepts, in the order they are offered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanOptionTexts
{
    /// <summary>The label of the turn timer row.</summary>
    public const string TurnTimerLabel = "Turn timer";

    /// <summary>The label of the battles row.</summary>
    public const string BattlesLabel = "Battles offered";

    /// <summary>The label of the human beat limit row.</summary>
    public const string HumanBeatLimitLabel = "Beat limit between players";

    /// <summary>The label of the player drops row.</summary>
    public const string PlayerDropsLabel = "Player drops";

    /// <summary>The label of the pause row.</summary>
    public const string PauseLabel = "Pause on disconnect";

    /// <summary>The label of the knocked-out view row.</summary>
    public const string KnockedOutSeeLabel = "Knocked-out players see";

    /// <summary>What the tip of the turn timer says.</summary>
    public const string TurnTimerTip = "Off lets every player take as long as they need. A timer counts down once every player's playback has ended, or 60 seconds after the turn opened, and at zero each side that is not Ready commits the orders it has. Battle beats and battle offers get a quarter of the time, between 30 seconds and 2 minutes.";

    /// <summary>What the tip of the battles row says.</summary>
    public const string BattlesTip = "Which battles Ready offers to the players. Human against AI fights only battles with an AI side or Neutral. Every battle with a human adds battles between two players. Off keeps every battle on the world map.";

    /// <summary>What the tip of the human beat limit says.</summary>
    public const string HumanBeatLimitTip = "The most beats a battle between two players can run. At the limit the battle ends as if both had pressed Exit Battle. Unlimited ends it only when a side is wiped out or a player leaves.";

    /// <summary>What the tip of the player drops row says.</summary>
    public const string PlayerDropsTip = "Standing orders: a side whose player drops plays its standing orders and the match goes on. Pause and ask the host: the match pauses, and the host chooses to wait, run standing orders, or give the seat to the stand-in commander until the player returns.";

    /// <summary>What the tip of the pause row says.</summary>
    public const string PauseTip = "What the match does when no human is connected. Any match pauses and saves. All-human matches only pauses only a match that has no AI seat, and a match with AI seats plays on with standing orders.";

    /// <summary>What the tip of the knocked-out view row says.</summary>
    public const string KnockedOutSeeTip = "Applies while another human is still playing. Own view shows a knocked-out player only what their own seat could know. Every side lets them watch everything, but they never hold up a turn.";

    /// <summary>The note under the options of a lobby.</summary>
    public const string DefaultsNote = "Defaults: battles offered against AI only when an AI seat plays, every battle when all seats are human, turn timer off, and a dropped player's side runs standing orders.";

    /// <summary>The turn timer choices, in minutes, with null for Off.</summary>
    public static ImmutableArray<int?> TurnTimers { get; } = [null, 2, 3, 5, 10, 15];

    /// <summary>The battle choices.</summary>
    public static ImmutableArray<HumanBattles> BattleChoices { get; } = [HumanBattles.Off, HumanBattles.HumanAgainstAi, HumanBattles.Every];

    /// <summary>The human beat limits, with null for Unlimited.</summary>
    public static ImmutableArray<int?> HumanBeatLimits { get; } = [20, 30, 40, 50, 100, null];

    /// <summary>The player drop choices.</summary>
    public static ImmutableArray<PlayerDrops> DropChoices { get; } = [PlayerDrops.StandingOrders, PlayerDrops.AskHost];

    /// <summary>The pause choices.</summary>
    public static ImmutableArray<PauseOnDisconnect> PauseChoices { get; } = [PauseOnDisconnect.AnyMatch, PauseOnDisconnect.AllHumanOnly];

    /// <summary>The knocked-out view choices.</summary>
    public static ImmutableArray<KnockedOutSee> KnockedOutChoices { get; } = [KnockedOutSee.OwnView, KnockedOutSee.EverySide];

    /// <summary>The value the battles row starts at.</summary>
    /// <remarks>
    /// <para>Purpose: Battles between players are offered at once when no AI seat plays, and only against AI otherwise, until the host picks a value.</para>
    /// <para>When to use: While the host has not touched the row.</para>
    /// <para>Expected outcome: Every battle when all seats are human, otherwise human against AI.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="allSeatsHuman">Whether every open seat is a human seat.</param>
    public static HumanBattles DefaultBattles(bool allSeatsHuman) => allSeatsHuman ? HumanBattles.Every : HumanBattles.HumanAgainstAi;

    /// <summary>The label of a turn timer choice.</summary>
    /// <remarks>
    /// <para>Purpose: Words one choice of the list.</para>
    /// <para>When to use: In the list and as the row's value.</para>
    /// <para>Expected outcome: "Off" or "3:00, then staged orders commit".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="minutes">The minutes, or null for Off.</param>
    public static string TurnTimerValue(int? minutes) => minutes is { } number ? string.Create(CultureInfo.InvariantCulture, $"{number}:00, then staged orders commit") : "Off";

    /// <summary>The short label of a turn timer choice, for the Players tab.</summary>
    /// <remarks>
    /// <para>Purpose: A button reads "Turn timer 3:00".</para>
    /// <para>When to use: Where room is short.</para>
    /// <para>Expected outcome: "Off" or "3:00".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="minutes">The minutes, or null for Off.</param>
    public static string TurnTimerShort(int? minutes) => minutes is { } number ? string.Create(CultureInfo.InvariantCulture, $"{number}:00") : "Off";

    /// <summary>The label of a battles choice.</summary>
    /// <remarks>
    /// <para>Purpose: Words one choice of the list.</para>
    /// <para>When to use: In the list and as the row's value.</para>
    /// <para>Expected outcome: Off, Human against AI, or Every battle with a human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battles">The choice.</param>
    public static string BattlesValue(HumanBattles battles) => battles switch
    {
        HumanBattles.Every => "Every battle with a human",
        HumanBattles.HumanAgainstAi => "Human against AI",
        _ => "Off",
    };

    /// <summary>The label of a human beat limit choice.</summary>
    /// <remarks>
    /// <para>Purpose: Words one choice of the list.</para>
    /// <para>When to use: In the list and as the row's value.</para>
    /// <para>Expected outcome: "50 beats" or "Unlimited".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beats">The limit, or null for none.</param>
    public static string HumanBeatLimitValue(int? beats) => LobbyOptionTexts.BeatLimitLabel(beats);

    /// <summary>The label of a player drops choice.</summary>
    /// <remarks>
    /// <para>Purpose: Words one choice of the list.</para>
    /// <para>When to use: In the list and as the row's value.</para>
    /// <para>Expected outcome: Standing orders, or Pause and ask the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drops">The choice.</param>
    public static string DropsValue(PlayerDrops drops) => drops == PlayerDrops.AskHost ? "Pause and ask the host" : "Standing orders";

    /// <summary>The label of a pause choice.</summary>
    /// <remarks>
    /// <para>Purpose: Words one choice of the list.</para>
    /// <para>When to use: In the list and as the row's value.</para>
    /// <para>Expected outcome: Any match, or All-human matches only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pause">The choice.</param>
    public static string PauseValue(PauseOnDisconnect pause) => pause == PauseOnDisconnect.AllHumanOnly ? "All-human matches only" : "Any match";

    /// <summary>The value of a row that is on or off.</summary>
    /// <remarks>
    /// <para>Purpose: The two message options read On or Off, as in the Match tab of Settings.</para>
    /// <para>When to use: As the value of those rows.</para>
    /// <para>Expected outcome: "On" or "Off".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether the option is on.</param>
    public static string OnOff(bool on) => on ? "On" : "Off";

    /// <summary>The label of a knocked-out view choice.</summary>
    /// <remarks>
    /// <para>Purpose: Words one choice of the list.</para>
    /// <para>When to use: In the list and as the row's value.</para>
    /// <para>Expected outcome: Own view, or Every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="see">The choice.</param>
    public static string KnockedOutValue(KnockedOutSee see) => see == KnockedOutSee.EverySide ? "Every side" : "Own view";
}
