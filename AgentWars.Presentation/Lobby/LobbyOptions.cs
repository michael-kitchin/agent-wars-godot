using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Lobby;

/// <summary>The choices of the new-game screen that are not about sides.</summary>
/// <remarks>
/// <para>Purpose: The Forces section and the Game Options popover set these: the game size, the starting month, the victory rule and turn limit, the four bonuses and fog of war, and the player's nickname. The defaults are the reference's.</para>
/// <para>When to use: Held by the new-game screen, and turned into match settings when Start is pressed.</para>
/// <para>Expected outcome: An immutable value. Opening the screen resets it except the size, which lasts while the client is open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbyOptions
{
    /// <summary>The choices a new client starts with.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's defaults: Default size, January, Deathmatch with a remembered limit of 50, fog on, and every bonus at its Default level.</para>
    /// <para>When to use: When no screen has opened yet, and for a match that a launch option starts.</para>
    /// <para>Expected outcome: The same value each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static LobbyOptions Default { get; } = new();

    /// <summary>How many units each side may field.</summary>
    /// <remarks>
    /// <para>Purpose: Scales the caps and nothing else.</para>
    /// <para>When to use: Read by the Forces section.</para>
    /// <para>Expected outcome: Medium, which the screen calls Default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameSize Size { get; init; } = GameSize.Medium;

    /// <summary>The month the match starts in, from 1 to 12.</summary>
    /// <remarks>
    /// <para>Purpose: Weather and the date follow it.</para>
    /// <para>When to use: Read by the Forces section.</para>
    /// <para>Expected outcome: 1 for <see cref="Default"/>, and a random month each time the screen opens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StartMonth { get; init; } = 1;

    /// <summary>The victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: Deathmatch, or most city hexes at the turn limit.</para>
    /// <para>When to use: Read by the Victory section.</para>
    /// <para>Expected outcome: Deathmatch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public VictoryRule Rule { get; init; } = VictoryRule.LastSideStanding;

    /// <summary>The turn limit that the second rule uses.</summary>
    /// <remarks>
    /// <para>Purpose: Remembered while the first rule is chosen, so changing the rule back finds the same limit.</para>
    /// <para>When to use: Read by the Victory section.</para>
    /// <para>Expected outcome: One of 20, 30, 40, 50 and 100, with 50 at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnLimit { get; init; } = VictorySettings.DefaultTurnLimit;

    /// <summary>Whether, and how, battles between AI seats are offered to an observer.</summary>
    /// <remarks>
    /// <para>Purpose: AI-only battles are the tactical battles that an observer watches, and a new game starts them on Default, as the reference does. A match with a human seat has none whatever this says.</para>
    /// <para>When to use: Read by the Victory section and <see cref="ToMatchSettings"/>.</para>
    /// <para>Expected outcome: Balanced, which the list calls Default, at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AiOnlyBattles AiOnlyBattles { get; init; } = AiOnlyBattles.Balanced;

    /// <summary>The beat limit of an AI-only battle, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Remembered while the mode is none, so choosing a mode again finds the same limit.</para>
    /// <para>When to use: Read by the Victory section and <see cref="ToMatchSettings"/>.</para>
    /// <para>Expected outcome: One of 20, 30, 40, 50 and 100, or null, with 30 at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? BeatLimit { get; init; } = AiOnlyBeatLimit.DefaultLimit;

    /// <summary>Which contested hexes a player may fight as tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: A match with a human seat offers battles against AI sides. The launch option <c>battles=off</c> turns that off for unattended runs. A player can also switch the list off during the match.</para>
    /// <para>When to use: Read when Start is pressed.</para>
    /// <para>Expected outcome: <see cref="HumanBattles.HumanAgainstAi"/> unless the launch says otherwise. An observed match ignores it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HumanBattles WithHumans { get; init; } = HumanBattles.HumanAgainstAi;

    /// <summary>Whether fog of war is on.</summary>
    /// <remarks>
    /// <para>Purpose: Hides places and enemy units that the seat has not seen.</para>
    /// <para>When to use: Read by the Other section.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FogOfWar { get; init; } = true;

    /// <summary>Whether sight cues are on.</summary>
    /// <remarks>
    /// <para>Purpose: The choice of the Sight cues box. It is kept while fog of war is off, when the box shows unchecked and is disabled, and counts again when fog returns.</para>
    /// <para>When to use: Read by the Other section and <see cref="ToMatchSettings(bool)"/>.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool SightCues { get; init; } = true;

    /// <summary>Gets whether units take more than one hit to destroy.</summary>
    /// <remarks>
    /// <para>Purpose: The match option of step losses.</para>
    /// <para>When to use: On the new-game screen and in the lobby.</para>
    /// <para>Expected outcome: On by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool StepLosses { get; init; } = true;

    /// <summary>Whether the models plan from the first turn.</summary>
    /// <remarks>
    /// <para>Purpose: Auto-start AI of the reference. It matters only when a side has a key and a model.</para>
    /// <para>When to use: Read by the Other section and by the start.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AutoStartAi { get; init; } = true;

    /// <summary>The origin bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: A unit fighting where it was built gains attack.</para>
    /// <para>When to use: Read by the Rules section.</para>
    /// <para>Expected outcome: The reference's Default level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Origin { get; init; } = BonusLevel.Low;

    /// <summary>The terrain bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: A unit fighting on the terrain it was built on gains attack.</para>
    /// <para>When to use: Read by the Rules section.</para>
    /// <para>Expected outcome: The reference's Default level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Terrain { get; init; } = BonusLevel.Low;

    /// <summary>The weather bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Weather slows movement and cuts some attacks.</para>
    /// <para>When to use: Read by the Rules section.</para>
    /// <para>Expected outcome: The reference's Default level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Weather { get; init; } = BonusLevel.Low;

    /// <summary>The tech bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Advanced units gain attack.</para>
    /// <para>When to use: Read by the Rules section.</para>
    /// <para>Expected outcome: The reference's Default level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Tech { get; init; } = BonusLevel.Low;

    /// <summary>Whether AI commanders write to each other and make agreements.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game choice of the AI-to-AI messages check, which the match can change later.</para>
    /// <para>When to use: When the match starts.</para>
    /// <para>Expected outcome: On unless the player unchecks it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AiMessages { get; init; } = true;

    /// <summary>The allowance for each kind of agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game choice of the five agreement lists.</para>
    /// <para>When to use: When the match starts.</para>
    /// <para>Expected outcome: Default for every kind unless the player picks another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementOptions Agreements { get; init; } = AgreementOptions.Default;

    /// <summary>The human's nickname as typed.</summary>
    /// <remarks>
    /// <para>Purpose: Names the player's side. Empty means the reference's "Human".</para>
    /// <para>When to use: Read by the Game Options popover and by the start.</para>
    /// <para>Expected outcome: Up to 16 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Nickname { get; init; } = string.Empty;

    /// <summary>Makes the match settings.</summary>
    /// <remarks>
    /// <para>Purpose: The choices as the host takes them. A turn limit goes with the second rule only, and Deathmatch has none.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: Settings that <c>MatchOpening</c> accepts, with battles off, because only <see cref="ToMatchSettings(bool)"/> knows that nobody has a human seat, and a match with one that is offered a battle between AI seats would wait for ever.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The settings.</returns>
    public MatchSettings ToMatchSettings() => ToMatchSettings(false);

    /// <summary>Makes the match settings for a match with or without a human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Only an observer answers a battle between AI seats, so a match with a human seat gets no AI-only battles, whatever the choice, and offers the human its battles against AI sides as <see cref="WithHumans"/> says. This is the client only: the defaults of <see cref="BattleSettings"/> and the console stay off, because a console run has no player to answer an offer.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: As <see cref="ToMatchSettings()"/>, with the chosen AI-only battles when the player observes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observing">Whether every seat is AI, so that the player observes.</param>
    /// <returns>The settings.</returns>
    public MatchSettings ToMatchSettings(bool observing) =>
        new(Size, VictorySettings.ForRequest(Rule, TurnLimit), FogOfWar)
        {
            SightCues = FogOfWar && SightCues,
            StepLosses = StepLosses,
            Bonuses = new MatchBonuses(Origin, Terrain, Weather, Tech, StartMonth),
            Diplomacy = DiplomacySettings.Default with { AiMessages = AiMessages, Agreements = Agreements },
            Battles = observing ? (AiOnlyBattles == AiOnlyBattles.None ? BattleSettings.Off : new BattleSettings(AiOnlyBattles, BeatLimit, HumanBattles.Off)) : new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, WithHumans),
        };

    /// <summary>Gives the nickname for the human seat.</summary>
    /// <remarks>
    /// <para>Purpose: The core cleans a nickname and an empty one means none.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: The cleaned nickname, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The nickname, or null.</returns>
    public string? SeatNickname()
    {
        string cleaned = Nicknames.Normalize(Nickname);
        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>Makes the choices for a screen that is opening.</summary>
    /// <remarks>
    /// <para>Purpose: Every opening resets the choices, except that the size lasts while the client is open. The starting month is random each time.</para>
    /// <para>When to use: When the new-game screen opens.</para>
    /// <para>Expected outcome: Defaults with the previous size, the saved nickname and a month from <paramref name="pick"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The choices of the last opening.</param>
    /// <param name="nickname">The nickname saved in the settings file.</param>
    /// <param name="pick">Gives a number from 0 to below its argument.</param>
    /// <returns>The new choices.</returns>
    public static LobbyOptions Opened(LobbyOptions previous, string nickname, Func<int, int> pick)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(pick);
        return new LobbyOptions { Size = previous.Size, StartMonth = pick(12) + 1, Nickname = nickname };
    }
}
