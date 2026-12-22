using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Tests the edit of the match options and the rows that read it.</summary>
/// <remarks>
/// <para>Purpose: Checks which fields are open for whom, what Apply would send, a refusal, an edit that a new view meets, the offered turn limits and every label.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchOptionsEditTests
{
    /// <summary>Settings of a match with every option set away from the default.</summary>
    /// <remarks>
    /// <para>Purpose: A missed field shows as a default.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The turn-limit rule at 30 turns, bonuses Off, High, Default and Off, AI messages on and every allowance Default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchSettings Odd() => new(GameSize.Large, VictorySettings.ForRequest(VictoryRule.MostCityHexesAtTurnLimit, 30), false)
    {
        Bonuses = new MatchBonuses(BonusLevel.Off, BonusLevel.High, BonusLevel.Low, BonusLevel.Off, 9),
    };

    /// <summary>Settings of a Deathmatch with the defaults.</summary>
    /// <remarks>
    /// <para>Purpose: The usual opening of a match.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Deathmatch, no limit, every bonus Default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchSettings Plain() => new(GameSize.Medium, VictorySettings.ForRequest(VictoryRule.LastSideStanding, null), true) { Bonuses = MatchBonuses.Default };

    /// <summary>Finds a row by its node name.</summary>
    /// <remarks>
    /// <para>Purpose: Reads one row of the tab.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: An invalid operation exception when there is none or several.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="name">The row's name.</param>
    private static MatchTabRow Row(MatchTabModel model, string name) => model.Sections.SelectMany(section => section.Rows).Single(row => row.Name == name);

    /// <summary>Makes the open tab of a host seat.</summary>
    /// <remarks>
    /// <para>Purpose: The common start of the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A model whose rows are open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    private static MatchTabModel Open(MatchOptionsEdit edit) => MatchTabModel.Of(edit, new MatchTabInput { CanChange = true });

    /// <summary>Every row carries the new-game screen's label and value.</summary>
    /// <remarks>
    /// <para>Purpose: Words must match the new-game screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The values read as the new-game screen words them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachOptionHasItsLabelAndValue()
    {
        MatchTabModel model = MatchTabModel.Of(new MatchOptionsEdit(Odd(), 1), new MatchTabInput());

        Assert.Equal("Large", Row(model, "GameSize").Value);
        Assert.Equal("September", Row(model, "StartMonth").Value);
        Assert.Equal("Most city hexes at turn limit", Row(model, "Rule").Value);
        Assert.Equal("30 turns", Row(model, "TurnLimit").Value);
        Assert.Equal("Off", Row(model, "OriginBonus").Value);
        Assert.Equal("High", Row(model, "TerrainBonus").Value);
        Assert.Equal("Default", Row(model, "WeatherBonus").Value);
        Assert.Equal("Off", Row(model, "TechBonus").Value);
        Assert.Equal("Off", Row(model, "Fog").Value);
        Assert.Equal("Origin bonus", Row(model, "OriginBonus").Label);
        Assert.Equal("Default", Row(model, "AgreementNonAggression").Value);
        Assert.Equal("Non-aggression", Row(model, "AgreementNonAggression").Label);
        Assert.Equal("On", Row(model, "AiMessages").Value);
        Assert.Equal("AI-to-AI messages", Row(model, "AiMessages").Label);
        Assert.Equal("Knocked-out players can message", Row(model, "KnockedOut").Label);
        Assert.Equal("Reveal direct messages after the match", Row(model, "RevealDirect").Label);
        Assert.Equal("Off", Row(model, "KnockedOut").Value);
        Assert.Equal("Off", Row(model, "RevealDirect").Value);
        Assert.Equal("Off", Row(model, "AutoStart").Value);
    }

    /// <summary>The rows and sections come in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the layout of the tab.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Five sections, with the agreements between Rules and Other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTabHasTheReferencesSectionsAndRows()
    {
        MatchTabModel model = MatchTabModel.Of(new MatchOptionsEdit(Plain(), 1), new MatchTabInput { AutoStart = true });

        Assert.Equal(["FORCES", "VICTORY", "RULES", "AGREEMENTS", "OTHER"], model.Sections.Select(section => section.Title));
        Assert.Equal(["GameSize", "StartMonth", "Rule", "TurnLimit", "AiOnlyBattles", "BeatLimit", "OriginBonus", "TechBonus", "TerrainBonus", "WeatherBonus", "AgreementNonAggression", "AgreementCeasefireInPlace", "AgreementNoEntryZone", "AgreementJointAction", "AgreementInformationSharing", "Fog", "SightCues", "AiMessages", "KnockedOut", "RevealDirect", "AutoStart"], model.Sections.SelectMany(section => section.Rows).Select(row => row.Name));
        Assert.Equal("On", Row(model, "AutoStart").Value);
        Assert.Equal("Use the Commanders Start/Stop button to turn planning on or off during a match.", Row(model, "AutoStart").Tip);
        Assert.Equal("Unlimited", Row(model, "TurnLimit").Value);
    }

    /// <summary>A replay has no such rows.</summary>
    /// <remarks>
    /// <para>Purpose: A recording does not carry them.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No agreements section, no AI-to-AI messages row, the plain note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReplayShowsNoRowOfTheMessageAndAgreementOptions()
    {
        MatchTabModel model = MatchTabModel.Of(new MatchOptionsEdit(Plain(), 1), new MatchTabInput { Live = false, CanChange = true });

        string[] names = [.. model.Sections.SelectMany(section => section.Rows).Select(row => row.Name)];
        Assert.Equal(["GameSize", "StartMonth", "Rule", "TurnLimit", "AiOnlyBattles", "BeatLimit", "OriginBonus", "TechBonus", "TerrainBonus", "WeatherBonus", "Fog", "SightCues"], names);
        Assert.Equal("These are the settings in force.", model.Note);
        Assert.False(model.Editable);
        Assert.DoesNotContain(model.Sections.SelectMany(section => section.Rows), row => row.IsOpen);
    }

    /// <summary>Which fields are open for whom.</summary>
    /// <remarks>
    /// <para>Purpose: Everyone else sees every field locked, with the reason in the note.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The host seat sees open rows and no note; during a playback it sees the reference's note; another client sees who can change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheHostSeatWhilePlanningHasOpenFields()
    {
        var edit = new MatchOptionsEdit(Plain(), 3);

        MatchTabModel host = MatchTabModel.Of(edit, new MatchTabInput { CanChange = true });
        MatchTabModel busy = MatchTabModel.Of(edit, new MatchTabInput { CanChange = true, Locked = true });
        MatchTabModel other = MatchTabModel.Of(edit, new MatchTabInput());

        string[] open = ["Rule", "AiOnlyBattles", "OriginBonus", "TechBonus", "TerrainBonus", "WeatherBonus", "AgreementNonAggression", "AgreementCeasefireInPlace", "AgreementNoEntryZone", "AgreementJointAction", "AgreementInformationSharing", "SightCues", "AiMessages"];
        Assert.True(host.Editable);
        Assert.Null(host.Note);
        Assert.Equal(open, host.Sections.SelectMany(section => section.Rows).Where(row => row.IsOpen).Select(row => row.Name));
        Assert.False(busy.Editable);
        Assert.Equal("These are the settings in force. They can be changed while you plan a turn on the world map.", busy.Note);
        Assert.DoesNotContain(busy.Sections.SelectMany(section => section.Rows), row => row.IsOpen);
        Assert.Equal("These are the settings in force. Only the host seat can change them.", other.Note);
        Assert.DoesNotContain(other.Sections.SelectMany(section => section.Rows), row => row.IsOpen);
        Assert.DoesNotContain(host.Sections.SelectMany(section => section.Rows), row => row.IsOpen && row.Field is null);
        Assert.Equal(AgentWars.Presentation.Lobby.LobbyOptionTexts.AiOnlyBattlesTip, Row(host, "AiOnlyBattles").Tip);
        Assert.Equal(("None", "Unlimited"), (Row(host, "AiOnlyBattles").Value, Row(host, "BeatLimit").Value));
        Assert.Equal(AgentWars.Presentation.Lobby.LobbyOptionTexts.BeatLimitTip, Row(host, "BeatLimit").Tip);
        Assert.Equal(AgentWars.Presentation.Lobby.SightCuesFogRule.UsualTip, Row(host, "SightCues").Tip);
        Assert.True(Row(host, "SightCues").IsOn);
    }

    /// <summary>The battle options are open for the host seat, and the beat limit follows the mode.</summary>
    /// <remarks>
    /// <para>Purpose: AI-only battles and Beat limit change during a match, and Beat limit is locked under None as on the new-game screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Mode open with four entries; limit locked at Unlimited under None; open with six entries under another mode; a guest sees both locked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBattleRowsAreOpenForTheHostSeatAndTheLimitFollowsTheMode()
    {
        var edit = new MatchOptionsEdit(Plain(), 3);

        MatchTabRow mode = Row(Open(edit), "AiOnlyBattles");
        MatchTabRow locked = Row(Open(edit), "BeatLimit");
        edit.Set(MatchField.AiOnlyBattles, (int)AiOnlyBattles.Unbalanced);
        MatchTabRow limit = Row(Open(edit), "BeatLimit");
        MatchTabModel guest = MatchTabModel.Of(edit, new MatchTabInput());

        Assert.True(mode.IsOpen);
        Assert.Equal(["Default", "Unbalanced", "Random", "None"], mode.Choices.Select(choice => choice.Label));
        Assert.False(locked.IsOpen);
        Assert.Equal(["Unlimited"], locked.Choices.Select(choice => choice.Label));
        Assert.True(limit.IsOpen);
        Assert.Equal(["20 beats", "30 beats", "40 beats", "50 beats", "100 beats", "Unlimited"], limit.Choices.Select(choice => choice.Label));
        Assert.Equal("30 beats", limit.Value);
        Assert.False(Row(guest, "AiOnlyBattles").IsOpen);
        Assert.False(Row(guest, "BeatLimit").IsOpen);
    }

    /// <summary>A beat limit that the player never saw is no edit.</summary>
    /// <remarks>
    /// <para>Purpose: Under None the limit is locked, so changing it, or the mode to None and back, sends nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Not changed under None; changed once the mode is not None; both limits round-trip, with Unlimited as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBeatLimitUnderNoneIsNoEditAndTheLimitsRoundTrip()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);

        edit.Set(MatchField.BeatLimit, 50);
        Assert.False(edit.Changed);
        edit.Set(MatchField.AiOnlyBattles, (int)AiOnlyBattles.Random);
        Assert.True(edit.TalkChanged);
        Assert.False(edit.RulesChanged);
        edit.Set(MatchField.AiOnlyBattles, (int)AiOnlyBattles.None);
        Assert.False(edit.Changed);
        Assert.Equal(50, edit.Draft.BeatLimit);

        MatchOptionsDraft draft = edit.Live.With(MatchField.BeatLimit, 0).With(MatchField.HumanBeatLimit, 0);
        Assert.Null(draft.BeatLimit);
        Assert.Null(draft.HumanBeatLimit);
        Assert.Equal(0, draft.Value(MatchField.BeatLimit));
        Assert.Equal(0, draft.Value(MatchField.HumanBeatLimit));
        Assert.Equal(100, draft.With(MatchField.BeatLimit, 100).Value(MatchField.BeatLimit));
        Assert.Equal((int)HumanBattles.Every, draft.With(MatchField.HumanBattles, (int)HumanBattles.Every).Value(MatchField.HumanBattles));
        Assert.All([MatchField.AiOnlyBattles, MatchField.BeatLimit, MatchField.HumanBattles, MatchField.HumanBeatLimit], field => Assert.False(MatchOptionsEdit.IsRule(field)));
    }

    /// <summary>The beat limit between players counts only under every battle with a human.</summary>
    /// <remarks>
    /// <para>Purpose: The limit is hidden otherwise, so it must not count as an edit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No edit while Battles offered is not Every; an edit under Every.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHumanBeatLimitCountsOnlyUnderEveryBattle()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);

        edit.Set(MatchField.HumanBeatLimit, 20);
        Assert.False(edit.Changed);
        edit.Set(MatchField.HumanBattles, (int)HumanBattles.Every);
        Assert.True(edit.IsEdited(MatchField.HumanBattles));
        Assert.True(edit.IsEdited(MatchField.HumanBeatLimit));
    }

    /// <summary>A view that changes the mode marks an edited beat limit.</summary>
    /// <remarks>
    /// <para>Purpose: The battle options follow the same rule as the others for a change that arrives while the player edits.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The edited limit is marked, and an unedited field takes the new value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewThatChangesTheModeMarksAnEditedBeatLimit()
    {
        MatchSettings start = Plain() with { Battles = new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off) };
        var edit = new MatchOptionsEdit(start, 1);
        edit.Set(MatchField.BeatLimit, 50);

        edit.Meet(start with { Battles = new BattleSettings(AiOnlyBattles.Random, 100, HumanBattles.Off) }, 2);

        Assert.Equal(AiOnlyBattles.Random, edit.Draft.AiOnlyBattles);
        Assert.True(edit.IsMarked(MatchField.BeatLimit));
        Assert.Equal(50, edit.Draft.BeatLimit);
    }

    /// <summary>Sight cues are a real option with fog of war on, and locked off with it off.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the row follows the reference: a check that goes with the options for messages, and the fog sentence when fog is off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An edit of the row changes the talk part only; with fog off the row reads Off, is closed and carries the fog sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightCuesFollowFogOfWar()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        edit.Set(MatchField.SightCues, 0);
        MatchTabRow row = Row(Open(edit), "SightCues");
        Assert.False(row.IsOn);
        Assert.True(row.IsOpen);
        Assert.True(edit.TalkChanged);
        Assert.False(edit.RulesChanged);

        var foggless = new MatchOptionsEdit(Plain() with { FogOfWar = false }, 1);
        MatchTabRow locked = Row(Open(foggless), "SightCues");
        Assert.Equal("Off", locked.Value);
        Assert.False(locked.IsOpen);
        Assert.Equal("Sight cues need Fog of war. Check Fog of war to use them.", locked.Tip);
    }

    /// <summary>The limit list follows the rule.</summary>
    /// <remarks>
    /// <para>Purpose: Deathmatch has no limit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Unlimited and closed under Deathmatch; the five limits under the other rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTurnLimitIsOpenOnlyUnderTheLimitRule()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        Assert.False(Row(Open(edit), "TurnLimit").IsOpen);

        edit.Set(MatchField.Rule, (int)VictoryRule.MostCityHexesAtTurnLimit);
        MatchTabRow limit = Row(Open(edit), "TurnLimit");

        Assert.True(limit.IsOpen);
        Assert.Equal(["20 turns", "30 turns", "40 turns", "50 turns", "100 turns"], limit.Choices.Select(choice => choice.Label));
        Assert.Equal(50, limit.Selected);
    }

    /// <summary>Only limits that are not before the current turn are enabled.</summary>
    /// <remarks>
    /// <para>Purpose: The reference offers the limits of 20, 30, 40, 50 and 100 that are at least the current turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At turn 35 the first two are disabled, the default 50 stays chosen, and a limit equal to the turn is enabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LimitsBeforeTheCurrentTurnAreNotOffered()
    {
        var edit = new MatchOptionsEdit(Plain(), 35);
        edit.Set(MatchField.Rule, (int)VictoryRule.MostCityHexesAtTurnLimit);

        MatchTabRow limit = Row(Open(edit), "TurnLimit");

        Assert.Equal([false, false, true, true, true], limit.Choices.Select(choice => choice.Enabled));
        Assert.Equal(50, limit.Selected);
        Assert.Equal([40, 50, 100], new MatchOptionsEdit(Plain(), 40).OpenLimits);
        Assert.Equal([100], new MatchOptionsEdit(Plain(), 51).OpenLimits);
    }

    /// <summary>Past turn 100 the rule is not offered.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables it when no limit is left.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The second rule entry is disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLimitRuleIsDisabledWhenNoLimitIsLeft()
    {
        var edit = new MatchOptionsEdit(Plain(), 101);

        MatchTabRow rule = Row(Open(edit), "Rule");

        Assert.Equal([true, false], rule.Choices.Select(choice => choice.Enabled));
        Assert.Empty(edit.OpenLimits);
    }

    /// <summary>Choosing the limit rule late picks an offered limit.</summary>
    /// <remarks>
    /// <para>Purpose: The draft never holds a limit before the current turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At turn 60 the limit is 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALimitThatTheTurnHasPassedGivesWayToTheFirstOffered()
    {
        var edit = new MatchOptionsEdit(Plain(), 60);

        edit.Set(MatchField.Rule, (int)VictoryRule.MostCityHexesAtTurnLimit);

        Assert.Equal(100, edit.Draft.TurnLimit);
    }

    /// <summary>Agreement lists are disabled while the messages are off.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence is the tip then.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Closed lists with the sentence, and open ones again when the check is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAgreementListsNeedAiMessages()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);

        edit.Set(MatchField.AiMessages, 0);
        MatchTabRow off = Row(Open(edit), "AgreementJointAction");
        edit.Set(MatchField.AiMessages, 1);
        MatchTabRow on = Row(Open(edit), "AgreementJointAction");

        Assert.False(off.IsOpen);
        Assert.Equal("Agreements need AI-to-AI messages. Check AI-to-AI messages to use them.", off.Tip);
        Assert.True(on.IsOpen);
        Assert.EndsWith("A joint action always needs a third side to act against.", on.Tip, StringComparison.Ordinal);
        Assert.Equal(["Off", "Exclusive", "Default", "Unlimited"], on.Choices.Select(choice => choice.Label));
    }

    /// <summary>What Apply sends.</summary>
    /// <remarks>
    /// <para>Purpose: Only what changed goes out, in the request that carries it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Rules only, messages only, both, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ApplyIsSplitBetweenTheTwoRequests()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        Assert.False(edit.Changed);

        edit.Set(MatchField.Origin, (int)BonusLevel.High);
        Assert.True(edit.RulesChanged);
        Assert.False(edit.TalkChanged);

        edit.Reset();
        edit.Set(MatchField.NoEntryZone, (int)AgreementAllowance.Off);
        Assert.False(edit.RulesChanged);
        Assert.True(edit.TalkChanged);

        edit.Set(MatchField.Weather, (int)BonusLevel.Off);
        Assert.True(edit.RulesChanged);
        Assert.True(edit.TalkChanged);
        Assert.Equal(AgreementAllowance.Off, edit.Draft.Agreements.NoEntryZone);

        edit.Reset();
        Assert.False(edit.Changed);
    }

    /// <summary>A pick that restores the value is no change.</summary>
    /// <remarks>
    /// <para>Purpose: Apply must not send a request that changes nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Not changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PickingBackTheValueInForceChangesNothing()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);

        edit.Set(MatchField.Tech, (int)BonusLevel.High);
        edit.Set(MatchField.Tech, (int)BonusLevel.Low);

        Assert.False(edit.Changed);
    }

    /// <summary>A refusal.</summary>
    /// <remarks>
    /// <para>Purpose: The note line holds the reason and the fields go back to the values in force.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reason, or the fallback words when the host gave none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusalShowsInTheNoteAndPutsTheFieldsBack()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        edit.Set(MatchField.Rule, (int)VictoryRule.MostCityHexesAtTurnLimit);
        edit.BeginApply();

        edit.Refuse("The turn limit cannot be earlier than the current turn, 1.");
        MatchTabModel refused = Open(edit);

        Assert.Equal("The turn limit cannot be earlier than the current turn, 1.", refused.Note);
        Assert.False(refused.Applying);
        Assert.False(edit.Changed);
        Assert.Equal("Deathmatch", Row(refused, "Rule").Value);
        edit.Refuse(" ");
        Assert.Equal("The settings could not be saved.", edit.Refusal);
        edit.Set(MatchField.Origin, (int)BonusLevel.Off);
        Assert.Null(edit.Refusal);
    }

    /// <summary>Apply finishes when a view holds the draft.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog closes when the host has accepted.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A view that still differs does not finish it; a view that equals the draft does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheApplyThatTheHostAcceptedEndsWhenTheViewMatches()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        edit.Set(MatchField.Origin, (int)BonusLevel.High);
        edit.BeginApply();

        bool early = edit.Meet(Plain(), 1);
        MatchSettings changed = Plain() with { Bonuses = Plain().Bonuses with { Origin = BonusLevel.High } };
        bool done = edit.Meet(changed, 1);

        Assert.False(early);
        Assert.True(done);
        Assert.False(edit.Applying);
        Assert.False(edit.Changed);
        Assert.False(edit.Meet(changed, 1));
    }

    /// <summary>A new view meets an edit.</summary>
    /// <remarks>
    /// <para>Purpose: An untouched field takes the new value, an edited field keeps the draft, and an edited field whose value in force changed is marked.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Marked rows say what the value is now; the mark goes when the player picks again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewThatArrivesWhileEditingKeepsTheEditsAndMarksAChangedField()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        edit.Set(MatchField.Origin, (int)BonusLevel.High);
        edit.Set(MatchField.Weather, (int)BonusLevel.Off);
        MatchSettings elsewhere = Plain() with { Bonuses = Plain().Bonuses with { Origin = BonusLevel.Off, Terrain = BonusLevel.High }, Diplomacy = DiplomacySettings.Default with { AiMessages = false } };

        edit.Meet(elsewhere, 2);
        MatchTabModel model = Open(edit);

        Assert.Equal(BonusLevel.High, edit.Draft.Origin);
        Assert.Equal(BonusLevel.Off, edit.Draft.Weather);
        Assert.Equal(BonusLevel.High, edit.Draft.Terrain);
        Assert.False(edit.Draft.AiMessages);
        Assert.True(edit.IsMarked(MatchField.Origin));
        Assert.False(edit.IsMarked(MatchField.Weather));
        Assert.False(edit.IsMarked(MatchField.Terrain));
        Assert.True(Row(model, "OriginBonus").Marked);
        Assert.Contains("While you were editing, the value in force changed to Off.", Row(model, "OriginBonus").Tip, StringComparison.Ordinal);
        Assert.Equal("High", Row(model, "OriginBonus").Value);
        edit.Set(MatchField.Origin, (int)BonusLevel.Low);
        Assert.False(edit.IsMarked(MatchField.Origin));
    }

    /// <summary>The mark is dropped when it no longer matters.</summary>
    /// <remarks>
    /// <para>Purpose: A field whose draft equals the new value is not in conflict.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarkGoesWhenThePlayersValueBecomesTheValueInForce()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        edit.Set(MatchField.Origin, (int)BonusLevel.High);

        edit.Meet(Plain() with { Bonuses = Plain().Bonuses with { Origin = BonusLevel.High } }, 1);

        Assert.False(edit.IsMarked(MatchField.Origin));
        Assert.False(edit.Changed);
    }

    /// <summary>Reset on open.</summary>
    /// <remarks>
    /// <para>Purpose: The reference restores the controls when the dialog closes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The draft equals the settings in force and no mark remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpeningTheDialogAgainDropsTheEdits()
    {
        var edit = new MatchOptionsEdit(Plain(), 1);
        edit.Set(MatchField.Origin, (int)BonusLevel.High);
        edit.Meet(Plain() with { Bonuses = Plain().Bonuses with { Origin = BonusLevel.Off } }, 1);

        edit.Reset();

        Assert.Equal(edit.Live, edit.Draft);
        Assert.False(edit.IsMarked(MatchField.Origin));
    }

    /// <summary>Equal models for equal views.</summary>
    /// <remarks>
    /// <para>Purpose: The page rebuilds its controls only when something shown changed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows compare equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnchangedViewGivesAnEqualModel()
    {
        MatchTabModel one = Open(new MatchOptionsEdit(Odd(), 4));
        MatchTabModel two = Open(new MatchOptionsEdit(Odd(), 4));

        Assert.Equal(one.Sections.SelectMany(section => section.Rows), two.Sections.SelectMany(section => section.Rows));
        Assert.NotEqual(Row(one, "OriginBonus"), Row(Open(new MatchOptionsEdit(Plain(), 4)), "OriginBonus"));
    }

    /// <summary>The new-game choices reach the match settings.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby fills Diplomacy.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Settings that hold the choice of AI messages and the five allowances, and the defaults when untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMatchOpensWithTheNewGameScreensMessageOptions()
    {
        Assert.Equal(DiplomacySettings.Default, AgentWars.Presentation.Lobby.LobbyOptions.Default.ToMatchSettings().Diplomacy);

        MatchSettings settings = (AgentWars.Presentation.Lobby.LobbyOptions.Default with { AiMessages = false, Agreements = AgreementOptions.Default with { JointAction = AgreementAllowance.Exclusive } }).ToMatchSettings();

        Assert.False(settings.Diplomacy.AiMessages);
        Assert.Equal(AgreementAllowance.Exclusive, settings.Diplomacy.Agreements.JointAction);
        Assert.False(settings.Diplomacy.KnockedOutMayMessage);
        Assert.False(settings.Diplomacy.RevealDirectMessages);
    }
}
