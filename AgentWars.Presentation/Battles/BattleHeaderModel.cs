using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Battles;

/// <summary>The words and numbers of the battle header.</summary>
/// <remarks>
/// <para>Purpose: The battle header replaces the top bar's match status. Its texts come from the reference's header text and force counts.</para>
/// <para>When to use: Made by <see cref="Create"/> and drawn by the header control.</para>
/// <para>Expected outcome: A title, a caption, the status in its pieces and joined, and the force bar's two sides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title, such as <c>Battle at (E8)</c>.</param>
/// <param name="Caption">The hex's name.</param>
/// <param name="BeforeBeatsLeft">The status up to the beats left, such as <c>Beat 2</c>.</param>
/// <param name="BeatsLeft">The beats left label such as <c> (4 left)</c>, or null.</param>
/// <param name="BeatsLeftUrgent">Whether the beats left are few enough to show in the attack color.</param>
/// <param name="AfterBeatsLeft">The rest of the status line.</param>
/// <param name="WeatherIcon">The weather icon's name, or null.</param>
/// <param name="ForceCaption">The caption of the force bar.</param>
/// <param name="Lead">The lead party.</param>
/// <param name="Opposing">The opposing party.</param>
/// <param name="LeadName">The lead party's name.</param>
/// <param name="OpposingName">The opposing party's name.</param>
/// <param name="LeadCount">The lead party's count, grouped as text.</param>
/// <param name="OpposingCount">The opposing party's count, grouped as text.</param>
/// <param name="LeadShare">The lead party's share of both counts, from 0 to 1.</param>
public sealed record BattleHeaderModel(
    string Title,
    string Caption,
    string BeforeBeatsLeft,
    string? BeatsLeft,
    bool BeatsLeftUrgent,
    string AfterBeatsLeft,
    string? WeatherIcon,
    string ForceCaption,
    Owner Lead,
    Owner Opposing,
    string LeadName,
    string OpposingName,
    string LeadCount,
    string OpposingCount,
    double LeadShare)
{
    /// <summary>The tip of the header's Exit button.</summary>
    /// <remarks>
    /// <para>Purpose: A party's Exit leaves its own battle and brings the world map's orders back, so it has the reference's own sentence.</para>
    /// <para>When to use: When the header is drawn.</para>
    /// <para>Expected outcome: The observer's sentence, or <see cref="Tooltips.BattleControlTips.HumanExit"/> for a party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ExitTip { get; init; } = Tooltips.BattleControlTips.ObserverExit;

    /// <summary>The tag that marks a header as a watcher's, or null for a party.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher must see at once that they cannot give orders.</para>
    /// <para>When to use: When the header is drawn.</para>
    /// <para>Expected outcome: "Watching" for a watcher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? WatchTag { get; init; }

    /// <summary>The words of the button that leaves the battle screen.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher goes back to the world map and sends nothing to the host.</para>
    /// <para>When to use: When the header is drawn.</para>
    /// <para>Expected outcome: "Exit Battle" for a party and "World map (view only)" for a watcher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ExitLabel { get; init; } = BattleWatchText.PartyExitLabel;

    /// <summary>A note for a watcher, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Says that a watcher sees only their own sight and gives no orders.</para>
    /// <para>When to use: When the header is drawn.</para>
    /// <para>Expected outcome: Null for a party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Note { get; init; }

    /// <summary>The flag codes of the caption's countries, in order, each once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws the country flags in the place name. The header draws them before the name.</para>
    /// <para>When to use: Set from the hex's caption.</para>
    /// <para>Expected outcome: Empty for a hex with no flagged caption.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> CaptionFlagCodes { get; init; } = [];

    /// <summary>The atlas that picks the flag of each code, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client draw the flags.</para>
    /// <para>When to use: Set with <see cref="CaptionFlagCodes"/>.</para>
    /// <para>Expected outcome: Null when the facts were made with no map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Presentation.Style.FlagAtlas? Flags { get; init; }

    /// <summary>The caption of the force bar.</summary>
    public const string ForceBarCaption = "Sub-units in battle";

    /// <summary>The whole status line.</summary>
    public string Status => string.Concat(BeforeBeatsLeft, BeatsLeft, AfterBeatsLeft);

    /// <summary>Builds the header of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the status as the reference does, with the countdown first, then the phase, the quiet count, the date, the garrison note and the weather.</para>
    /// <para>When to use: Whenever the input changes.</para>
    /// <para>Expected outcome: A model whose share is 0.5 when both counts are zero.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the input is null.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static BattleHeaderModel Create(BattleHeaderInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        int? left = (input.AiOnly && !input.IsParty) || input.BetweenHumans ? AiOnlyBeatLimit.BeatsLeft(input.Beat, input.BeatLimit) : null;
        string after = input.Playing ? " · Tactical resolution" : " · Tactical planning";
        if (input.QuietStreak >= 1 && !input.Ended && !input.IsParty)
        {
            after += string.Create(CultureInfo.InvariantCulture, $" · Holding fire ({input.QuietStreak} of {QuietBeats.ToEnd} quiet beats)");
        }

        if (input.DateText.Length > 0)
        {
            after += " · " + input.DateText;
        }

        if (input.GarrisonDefends)
        {
            after += " · The garrison defends in place";
        }

        if (input.WeatherWord is { Length: > 0 } weather)
        {
            after += " · " + weather;
        }

        int total = input.LeadCount + input.OpposingCount;
        return new BattleHeaderModel(
            string.IsNullOrEmpty(input.Code) ? "Battle" : $"Battle at ({input.Code})",
            input.Caption,
            string.Create(CultureInfo.InvariantCulture, $"Beat {input.Beat}"),
            left is { } remaining ? AiOnlyBeatLimit.LeftLabel(remaining) : null,
            left is { } count && AiOnlyBeatLimit.IsUrgent(count),
            after,
            input.WeatherWord is { Length: > 0 } ? input.WeatherIcon : null,
            ForceBarCaption,
            input.Lead,
            input.Opposing,
            input.LeadName,
            input.OpposingName,
            input.LeadCount.ToString("N0", CultureInfo.InvariantCulture),
            input.OpposingCount.ToString("N0", CultureInfo.InvariantCulture),
            total == 0 ? 0.5 : (double)input.LeadCount / total)
        {
            ExitTip = input.Watching ? BattleWatchText.ExitTip : input.IsParty ? Tooltips.BattleControlTips.HumanExit : Tooltips.BattleControlTips.ObserverExit,
            WatchTag = input.Watching ? BattleWatchText.Tag : null,
            ExitLabel = input.Watching ? BattleWatchText.ExitLabel : BattleWatchText.PartyExitLabel,
            Note = input.Watching ? BattleWatchText.Note : null,
            CaptionFlagCodes = input.CaptionFlagCodes,
            Flags = input.Flags,
        };
    }
}
