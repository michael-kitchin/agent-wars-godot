using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Lobby;

/// <summary>The words of the Forces section and the Game Options popover.</summary>
/// <remarks>
/// <para>Purpose: Labels, choices and tips, letter for letter from the reference's markup and code.</para>
/// <para>When to use: By the screen that draws them.</para>
/// <para>Expected outcome: Constants and small lists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LobbyOptionTexts
{
    /// <summary>The tip of the game size choice.</summary>
    public const string SizeTip = "Set how many units each side may field. Default doubles the Small caps, and Large triples them, without changing the map or the starting forces.";

    /// <summary>The tip of the starting month choice.</summary>
    public const string MonthTip = "Pick the month the match starts in. A global turn is one month. A regional turn is one week, starting on the 1st. Weather changes when the date enters a new month, and a battle stays on the date that is current.";

    /// <summary>The tip of the button that picks a month.</summary>
    public const string MonthRandomTip = "Pick a month at random, including the month already shown.";

    /// <summary>The tip of the Game Options button.</summary>
    public const string OptionsTip = "Nickname, victory rule, turn limit, AI-only battles, beat limit, bonuses, agreements, fog of war, Sight cues, AI-to-AI messages, Auto-start AI, and Step losses.";

    /// <summary>The tip of the victory rule choice.</summary>
    public const string RuleTip = "Deathmatch ends when one side remains. Most city hexes at turn limit ends the match at the turn limit, and the side holding the most city hexes wins.";

    /// <summary>The tip of the turn limit choice.</summary>
    public const string TurnLimitTip = "How long a Most city hexes match lasts. 50 is the usual length. Deathmatch has no turn limit.";

    /// <summary>The tip of the AI-only battles choice, from the reference.</summary>
    public const string AiOnlyBattlesTip = "Default fights the battle where the two sides are closest in numbers. Unbalanced fights the least equal battle. Random picks one battle. None keeps those battles on the world map. This applies only while you are observing.";

    /// <summary>The tip of the beat limit choice, from the reference.</summary>
    public const string BeatLimitTip = "The most beats an AI-only battle can run. When it reaches them, the battle ends as if Exit Battle had been pressed. This applies only while you are observing. Choosing None under AI-only battles turns this off.";

    /// <summary>The tip of the Auto-start AI checkbox, from the reference.</summary>
    public const string AutoStartTip = "Leave this checked to turn opponent planning on when the match starts, when at least one AI opponent on this screen has an API key and a model. Uncheck it, or start without them, and planning stays off.";

    /// <summary>The tip of the Step losses box.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the option changes.</para>
    /// <para>When to use: On the new-game screen, in the lobby and on the Match tab.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StepLossesTip = "Leave this checked to make units take more than one hit to destroy. Units then cost more, and a damaged unit can be repaired in a city its side controls.";

    /// <summary>The tip of the fog of war box.</summary>
    public const string FogTip = "Leave this checked to hide places and enemy units you have not seen. Uncheck it to show the whole map for the next match.";

    /// <summary>The word for no turn limit.</summary>
    public const string Unlimited = "Unlimited";

    /// <summary>The month names, from January.</summary>
    public static ImmutableArray<string> Months { get; } =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    /// <summary>The game sizes in the order of the choice.</summary>
    public static ImmutableArray<GameSize> Sizes { get; } = [GameSize.Small, GameSize.Medium, GameSize.Large];

    /// <summary>The turn limits that a Most city hexes match offers.</summary>
    public static ImmutableArray<int> TurnLimits { get; } = [20, 30, 40, 50, 100];

    /// <summary>The AI-only battle modes in the order of the choice, with Default first as the reference lists them.</summary>
    public static ImmutableArray<AiOnlyBattles> AiOnlyModes { get; } = [AiOnlyBattles.Balanced, AiOnlyBattles.Unbalanced, AiOnlyBattles.Random, AiOnlyBattles.None];

    /// <summary>The beat limits that an AI-only battle offers, and no limit last.</summary>
    public static ImmutableArray<int?> BeatLimits { get; } = [20, 30, 40, 50, 100, null];

    /// <summary>The bonus levels in the order of the choice.</summary>
    public static ImmutableArray<BonusLevel> Levels { get; } = [BonusLevel.Off, BonusLevel.Low, BonusLevel.High];

    /// <summary>Names a game size.</summary>
    /// <remarks>
    /// <para>Purpose: The reference calls the middle size Default.</para>
    /// <para>When to use: For the size choice.</para>
    /// <para>Expected outcome: Small, Default or Large.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="size">The size.</param>
    /// <returns>The label.</returns>
    public static string SizeLabel(GameSize size) => size switch
    {
        GameSize.Small => "Small",
        GameSize.Large => "Large",
        _ => "Default",
    };

    /// <summary>Names a bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: The reference calls the low level Default.</para>
    /// <para>When to use: For the four bonus choices.</para>
    /// <para>Expected outcome: Off, Default or High.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level.</param>
    /// <returns>The label.</returns>
    public static string LevelLabel(BonusLevel level) => level switch
    {
        BonusLevel.Off => "Off",
        BonusLevel.High => "High",
        _ => "Default",
    };

    /// <summary>Names a victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's labels.</para>
    /// <para>When to use: For the rule choice.</para>
    /// <para>Expected outcome: Deathmatch, or Most city hexes at turn limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rule">The rule.</param>
    /// <returns>The label.</returns>
    public static string RuleLabel(VictoryRule rule) => rule == VictoryRule.MostCityHexesAtTurnLimit ? "Most city hexes at turn limit" : "Deathmatch";

    /// <summary>Names a turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: The choices read "20 turns" and so on.</para>
    /// <para>When to use: For the turn limit choice.</para>
    /// <para>Expected outcome: The number and the word turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The limit.</param>
    /// <returns>The label.</returns>
    public static string TurnLimitLabel(int turns) => $"{turns} turns";

    /// <summary>Names a beat limit.</summary>
    /// <remarks>
    /// <para>Purpose: The choices read "20 beats" and so on, and "Unlimited" for none.</para>
    /// <para>When to use: For the beat limit choice and the Match tab.</para>
    /// <para>Expected outcome: The number and the word beats, or the word for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beats">The limit, or null for none.</param>
    /// <returns>The label.</returns>
    public static string BeatLimitLabel(int? beats) => beats is { } number ? $"{number} beats" : Unlimited;

    /// <summary>Gives the tip of a bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Each of the four bonuses has its own sentence in the reference.</para>
    /// <para>When to use: For the four bonus choices.</para>
    /// <para>Expected outcome: The tip's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bonus">The bonus's label: Origin, Tech, Terrain or Weather.</param>
    /// <returns>The tip.</returns>
    public static string BonusTip(string bonus) => bonus switch
    {
        "Origin" => "Default adds 2 and High adds 4 when a unit fights in the area where it was built: a country in a global game, and the origin area in a regional game.",
        "Tech" => "Choose Off, Default, or High. Advanced units gain 2 attack at either level, High also adds 2 defense, and Basic units gain nothing.",
        "Terrain" => "In a battle, Default adds 2 and High adds 4 when a unit fights on the terrain where it was built. Off adds nothing, and a unit that also gets the origin bonus receives only the larger of the two.",
        _ => "Choose Off to ignore weather. Default and High slow movement and cut some attacks for units that lack that weather, and High is the harsher penalty.",
    };
}
