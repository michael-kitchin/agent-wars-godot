using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Settings;

/// <summary>What the Match tab of Settings shows: the options of the match in play, locked.</summary>
/// <remarks>
/// <para>Purpose: Reads every option from the match's settings and words it with <see cref="LobbyOptionTexts"/>, so the new-game screen and this tab say the same. Only what the view really carries is shown: a replay's view holds the size, the rule, the turn limit, the fog and the bonuses of its recording and nothing else, and any option that a recording does not fill is left out of this tab.</para>
/// <para>When to use: When a view arrives, for the Settings dialog's Match tab.</para>
/// <para>Expected outcome: An immutable value. Nothing on it can be changed until options can be changed during a match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Note">The line under the tabs.</param>
/// <param name="Sections">The groups in order.</param>
public sealed record MatchTabModel(string Note, ImmutableArray<MatchTabSection> Sections)
{
    /// <summary>The line under the tabs while options cannot be changed.</summary>
    public const string InForce = "These are the settings in force.";

    /// <summary>The words of the tab when no match is in play.</summary>
    public const string NoMatch = "No match is in play.";

    /// <summary>Reads the settings of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the rows of Forces, Victory, Rules and Other from the settings.</para>
    /// <para>When to use: For every view, the model is equal while the settings are.</para>
    /// <para>Expected outcome: The values the match plays by. AI-only battles, Beat limit and Sight cues are listed with the reference's tip that they are not available in this version.</para>
    /// <para>Exceptions: An argument null exception when the settings are null.</para>
    /// </remarks>
    /// <param name="settings">The match's settings.</param>
    /// <returns>The model.</returns>
    public static MatchTabModel Of(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        MatchBonuses bonuses = settings.Bonuses;
        bool limited = settings.Victory.Rule == VictoryRule.MostCityHexesAtTurnLimit;
        ImmutableArray<MatchTabSection> sections =
        [
            new("FORCES",
            [
                new("GameSize", "Game size", LobbyOptionTexts.SizeLabel(settings.Size), LobbyOptionTexts.SizeTip),
                new("StartMonth", "Starting month", MonthName(bonuses.StartMonth), LobbyOptionTexts.MonthTip),
            ]),
            new("VICTORY",
            [
                new("Rule", "Rule", LobbyOptionTexts.RuleLabel(settings.Victory.Rule), LobbyOptionTexts.RuleTip),
                new("TurnLimit", "Turn limit", limited && settings.Victory.TurnLimit is { } turns ? LobbyOptionTexts.TurnLimitLabel(turns) : LobbyOptionTexts.Unlimited, LobbyOptionTexts.TurnLimitTip),
                new("AiOnlyBattles", "AI-only battles", "Default", ControlTips.Unavailable("AI-only battles")),
                new("BeatLimit", "Beat limit", "30 beats", ControlTips.Unavailable("Beat limit")),
            ]),
            new("RULES",
            [
                Level("Origin", bonuses.Origin),
                Level("Tech", bonuses.Tech),
                Level("Terrain", bonuses.Terrain),
                Level("Weather", bonuses.Weather),
            ]),
            new("OTHER",
            [
                new("Fog", "Fog of war", settings.FogOfWar ? "On" : "Off", LobbyOptionTexts.FogTip, true),
                new("SightCues", "Sight cues", "Off", ControlTips.Unavailable("Sight cues"), true),
            ]),
        ];
        return new MatchTabModel(InForce, sections);
    }

    /// <summary>Names a month.</summary>
    /// <remarks>
    /// <para>Purpose: The month the match started in, as the new-game screen's list words it.</para>
    /// <para>When to use: For the Starting month row.</para>
    /// <para>Expected outcome: The month's name. A number out of range reads as January.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="month">The month, 1 to 12.</param>
    private static string MonthName(int month) => LobbyOptionTexts.Months[month is >= 1 and <= 12 ? month - 1 : 0];

    /// <summary>Makes the row of one bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Each bonus is a dropdown of Off, Default or High, with its own tip.</para>
    /// <para>When to use: For each of the four bonuses.</para>
    /// <para>Expected outcome: A row named after the bonus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The bonus's name.</param>
    /// <param name="level">Its level.</param>
    private static MatchTabRow Level(string name, BonusLevel level) => new(name + "Bonus", name + " bonus", LobbyOptionTexts.LevelLabel(level), LobbyOptionTexts.BonusTip(name));
}
