using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the choices of the Forces section and the Game Options popover.</summary>
/// <remarks>
/// <para>Purpose: The choices have the reference defaults, become match settings and reset when the screen opens.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each choice reaches the settings, a turn limit goes only with the second rule, and the size lasts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyOptionsTests
{


    /// <summary>A new client starts with the reference defaults.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing may differ from the reference until the player chooses.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Default size, January, Deathmatch, fog on, every bonus at Default and no nickname.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDefaultsAreTheReferencesDefaults()
    {
        LobbyOptions options = LobbyOptions.Default;
        MatchSettings settings = options.ToMatchSettings();
        Assert.Equal(GameSize.Medium, settings.Size);
        Assert.Equal(new VictorySettings(VictoryRule.LastSideStanding, null), settings.Victory);
        Assert.True(settings.FogOfWar);
        Assert.Equal(MatchBonuses.Default, settings.Bonuses);
        Assert.Null(options.SeatNickname());
    }

    /// <summary>Auto-start AI is on at first, as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Planning starts with the match unless the player unticks the box.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On by default, off after the choice, and not part of the match settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSettingsTheLobbyBuildsOfferBattlesToAPlayer()
    {
        Assert.Equal(new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.HumanAgainstAi), LobbyOptions.Default.ToMatchSettings().Battles);
        Assert.Equal(new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.HumanAgainstAi), (LobbyOptions.Default with { AiMessages = false }).ToMatchSettings().Battles);
    }

    /// <summary>A mode that is none gives the battles off whatever limit was remembered.</summary>
    /// <remarks>
    /// <para>Purpose: A remembered limit must not turn on a battle that was not asked for.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal to <see cref="BattleSettings.Off"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModeOfNoneGivesTheBattlesOffWhateverTheLimit()
    {
        Assert.Equal(BattleSettings.Off, (LobbyOptions.Default with { AiOnlyBattles = AiOnlyBattles.None, BeatLimit = 50 }).ToMatchSettings(true).Battles);
    }

    /// <summary>A match with a human seat gets no AI-only battles, and the choice stays.</summary>
    /// <remarks>
    /// <para>Purpose: Only an observer answers a battle between AI seats, so a human seat's match would wait for ever. It does offer the human its own battles.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Off with a human seat, and the chosen mode with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMatchWithAHumanSeatHasNoAiOnlyBattles()
    {
        LobbyOptions chosen = LobbyOptions.Default with { AiOnlyBattles = AiOnlyBattles.Random, BeatLimit = 40 };

        Assert.Equal(new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.HumanAgainstAi), chosen.ToMatchSettings(false).Battles);
        Assert.Equal(new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.HumanAgainstAi), chosen.ToMatchSettings().Battles);
        Assert.Equal(new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.Off), (chosen with { WithHumans = HumanBattles.Off }).ToMatchSettings(false).Battles);
        Assert.Equal(BattleSettings.Off, (chosen with { WithHumans = HumanBattles.Every, AiOnlyBattles = AiOnlyBattles.None }).ToMatchSettings(true).Battles);
        Assert.Equal(new BattleSettings(AiOnlyBattles.Random, 40, HumanBattles.Off), chosen.ToMatchSettings(true).Battles);
    }

    /// <summary>The choices of AI-only battles and the beat limit read as the reference reads them.</summary>
    /// <remarks>
    /// <para>Purpose: The order and the words of the two lists, and Unlimited last.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Default first and None last, and the limits with no limit last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBattleChoicesReadAsTheReferenceReadsThem()
    {
        Assert.Equal(["Default", "Unbalanced", "Random", "None"], LobbyOptionTexts.AiOnlyModes.Select(AiOnlyBattleModes.Label));
        Assert.Equal(["20 beats", "30 beats", "40 beats", "50 beats", "100 beats", "Unlimited"], LobbyOptionTexts.BeatLimits.Select(LobbyOptionTexts.BeatLimitLabel));
        Assert.Equal(new BattleSettings(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.HumanAgainstAi), LobbyOptions.Default.ToMatchSettings().Battles);
    }

    /// <summary>A chosen mode and limit reach the match settings with no battle for a human.</summary>
    /// <remarks>
    /// <para>Purpose: AI-only battles are the only battles that the client can show.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The mode, the limit and <see cref="HumanBattles.Off"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The mode.</param>
    /// <param name="limit">The limit, or null for none.</param>
    [Theory]
    [InlineData(AiOnlyBattles.Balanced, 30)]
    [InlineData(AiOnlyBattles.Unbalanced, 100)]
    [InlineData(AiOnlyBattles.Random, null)]
    public void AChosenModeReachesTheMatchSettings(AiOnlyBattles mode, int? limit)
    {
        BattleSettings battles = (LobbyOptions.Default with { AiOnlyBattles = mode, BeatLimit = limit }).ToMatchSettings(true).Battles;
        Assert.Equal(new BattleSettings(mode, limit, HumanBattles.Off), battles);
    }

    /// <summary>The AI starts by itself at first, and the choice is not part of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the box is an option of this client, so a match file does not hold it.</para>
    /// <para>When to use: Run it after a change to the options of the new-game screen.</para>
    /// <para>Expected outcome: On by default, and the match settings are equal either way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AutoStartAiIsOnAtFirstAndIsNotAMatchSetting()
    {
        Assert.True(LobbyOptions.Default.AutoStartAi);
        LobbyOptions off = LobbyOptions.Default with { AutoStartAi = false };
        Assert.False(off.AutoStartAi);
        Assert.Equal(LobbyOptions.Default.ToMatchSettings(), off.ToMatchSettings());
    }

    /// <summary>Each choice is in the settings that Start sends.</summary>
    /// <remarks>
    /// <para>Purpose: The screen is only worth having if its choices take effect.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Size, month, rule, limit, fog and the four bonuses all arrive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachChoiceReachesTheMatchSettings()
    {
        var options = new LobbyOptions
        {
            Size = GameSize.Large,
            StartMonth = 9,
            Rule = VictoryRule.MostCityHexesAtTurnLimit,
            TurnLimit = 30,
            FogOfWar = false,
            Origin = BonusLevel.High,
            Terrain = BonusLevel.Off,
            Weather = BonusLevel.High,
            Tech = BonusLevel.Off,
        };
        MatchSettings settings = options.ToMatchSettings();
        Assert.Equal(GameSize.Large, settings.Size);
        Assert.Equal(new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30), settings.Victory);
        Assert.False(settings.FogOfWar);
        Assert.Equal(new MatchBonuses(BonusLevel.High, BonusLevel.Off, BonusLevel.High, BonusLevel.Off, 9), settings.Bonuses);
    }

    /// <summary>Deathmatch has no turn limit, and the limit is remembered for the other rule.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows Unlimited under Deathmatch and keeps the last limit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The settings carry no limit under Deathmatch, and the same limit comes back with the other rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnLimitGoesOnlyWithTheSecondRule()
    {
        var options = new LobbyOptions { TurnLimit = 20 };
        Assert.Null(options.ToMatchSettings().Victory.TurnLimit);
        Assert.Equal(20, (options with { Rule = VictoryRule.MostCityHexesAtTurnLimit }).ToMatchSettings().Victory.TurnLimit);
    }

    /// <summary>Opening the screen resets the choices, keeps the size and picks a month.</summary>
    /// <remarks>
    /// <para>Purpose: The reference resets the controls on each open, and the size lasts while the client is open.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The defaults with the old size, the saved nickname and the picked month.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpeningTheScreenResetsEverythingButTheSize()
    {
        var used = new LobbyOptions { Size = GameSize.Small, StartMonth = 3, Rule = VictoryRule.MostCityHexesAtTurnLimit, TurnLimit = 100, FogOfWar = false, Origin = BonusLevel.High, Nickname = "temp" };
        LobbyOptions opened = LobbyOptions.Opened(used, "Halyard", limit => limit - 1);
        Assert.Equal(GameSize.Small, opened.Size);
        Assert.Equal(12, opened.StartMonth);
        Assert.Equal("Halyard", opened.Nickname);
        Assert.Equal(VictoryRule.LastSideStanding, opened.Rule);
        Assert.Equal(50, opened.TurnLimit);
        Assert.True(opened.FogOfWar);
        Assert.Equal(BonusLevel.Low, opened.Origin);
        Assert.Equal(1, LobbyOptions.Opened(used, string.Empty, _ => 0).StartMonth);
    }

    /// <summary>The nickname goes through the core cleaner, and an empty one is no nickname.</summary>
    /// <remarks>
    /// <para>Purpose: The reference says Human when the field is empty, and the core owns what a nickname may hold.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A cleaned nickname, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNicknameIsCleanedAndEmptyMeansNone()
    {
        Assert.Equal("Halyard", (LobbyOptions.Default with { Nickname = "  Halyard " }).SeatNickname());
        Assert.Null((LobbyOptions.Default with { Nickname = "   " }).SeatNickname());
        Assert.True((LobbyOptions.Default with { Nickname = new string('x', 40) }).SeatNickname()!.Length <= 16);
    }

    /// <summary>Labels and lists follow the reference.</summary>
    /// <remarks>
    /// <para>Purpose: The wording must not drift from the reference markup.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The middle size and the low level are called Default, and the limits are the five offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChoicesReadAsTheReferenceReadsThem()
    {
        Assert.Equal(["Small", "Default", "Large"], LobbyOptionTexts.Sizes.Select(LobbyOptionTexts.SizeLabel));
        Assert.Equal(["Off", "Default", "High"], LobbyOptionTexts.Levels.Select(LobbyOptionTexts.LevelLabel));
        Assert.Equal([20, 30, 40, 50, 100], LobbyOptionTexts.TurnLimits);
        Assert.Equal("50 turns", LobbyOptionTexts.TurnLimitLabel(50));
        Assert.Equal("Deathmatch", LobbyOptionTexts.RuleLabel(VictoryRule.LastSideStanding));
        Assert.Equal("Most city hexes at turn limit", LobbyOptionTexts.RuleLabel(VictoryRule.MostCityHexesAtTurnLimit));
        Assert.Equal(12, LobbyOptionTexts.Months.Length);
    }

    /// <summary>The nickname goes to the human seat and not to an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: An AI seat names itself from its home.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The human request holds the cleaned nickname, the AI request none, and none is typed means null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheHumanSeatCarriesTheNickname()
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, [new("Brazil", "Brazil"), new("Chile", "Chile"), new("Peru", "Peru")])];
        LobbyModel model = LobbyModel.Create(maps).WithOptions(LobbyOptions.Default with { Nickname = " Halyard " });
        ImmutableArray<SeatRequest> seats = model.ToSeatRequests();
        Assert.Equal("Halyard", seats[0].Nickname);
        Assert.Null(seats[1].Nickname);
        Assert.All(LobbyModel.Create(maps).ToSeatRequests(), seat => Assert.Null(seat.Nickname));
    }

    /// <summary>Sight cues are on by default, go to the settings, and are off with fog of war off.</summary>
    /// <remarks>
    /// <para>Purpose: Fog off shows the box unchecked and locked but remembers the choice, so it returns with fog.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The settings follow the choice and fog; the box rule shows the remembered value again with fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightCuesNeedFogOfWar()
    {
        Assert.True(LobbyOptions.Default.ToMatchSettings().SightCues);
        Assert.False((LobbyOptions.Default with { SightCues = false }).ToMatchSettings().SightCues);
        Assert.False((LobbyOptions.Default with { FogOfWar = false }).ToMatchSettings().SightCues);

        SightCuesFogRule off = SightCuesFogRule.Of(false, true);
        Assert.Equal((false, true, SightCuesFogRule.FogOffTip), (off.Checked, off.Disabled, off.Tip));
        SightCuesFogRule back = SightCuesFogRule.Of(true, true);
        Assert.Equal((true, false, SightCuesFogRule.UsualTip), (back.Checked, back.Disabled, back.Tip));
        Assert.False(SightCuesFogRule.Of(true, false).Checked);
    }

    /// <summary>Options change without touching the rest of the model.</summary>
    /// <remarks>
    /// <para>Purpose: A choice in Forces must not reset the sides.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same map and rows with the new options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChangingTheOptionsKeepsTheMapAndTheSides()
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, [new("Brazil", "Brazil"), new("Chile", "Chile"), new("Peru", "Peru")])];
        LobbyModel model = LobbyModel.Create(maps).AddSide();
        LobbyModel changed = model.WithOptions(model.Options with { Size = GameSize.Large });
        Assert.Equal(model.Rows, changed.Rows);
        Assert.Equal(model.Map, changed.Map);
        Assert.Equal(GameSize.Large, changed.Options.ToMatchSettings().Size);
    }
}
