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
public sealed record BattleHeaderModel
{
    /// <summary>The title, such as <c>Battle at (E8)</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the title, such as <c>Battle at (E8)</c>.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The hex's name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex's name.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Caption { get; init; }

    /// <summary>The status up to the beats left, such as <c>Beat 2</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the status up to the beats left, such as <c>Beat 2</c>.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string BeforeBeatsLeft { get; init; }

    /// <summary>The beats left label such as <c> (4 left)</c>, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the beats left label such as <c> (4 left)</c>, or null.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? BeatsLeft { get; init; }

    /// <summary>Whether the beats left are few enough to show in the attack color.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the beats left are few enough to show in the attack color.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool BeatsLeftUrgent { get; init; }

    /// <summary>The rest of the status line.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the rest of the status line.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string AfterBeatsLeft { get; init; }

    /// <summary>The weather icon's name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the weather icon's name, or null.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherIcon { get; init; }

    /// <summary>The caption of the force bar.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the caption of the force bar.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ForceCaption { get; init; }

    /// <summary>The lead party.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the lead party.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Lead { get; init; }

    /// <summary>The opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the opposing party.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Opposing { get; init; }

    /// <summary>The lead party's name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the lead party's name.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string LeadName { get; init; }

    /// <summary>The opposing party's name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the opposing party's name.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OpposingName { get; init; }

    /// <summary>The lead party's count, grouped as text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the lead party's count, grouped as text.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string LeadCount { get; init; }

    /// <summary>The opposing party's count, grouped as text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the opposing party's count, grouped as text.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OpposingCount { get; init; }

    /// <summary>The lead party's share of both counts, from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the lead party's share of both counts, from 0 to 1.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderModel"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double LeadShare { get; init; }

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
        return new BattleHeaderModel
        {
            Title = string.IsNullOrEmpty(input.Code) ? "Battle" : $"Battle at ({input.Code})",
            Caption = input.Caption,
            BeforeBeatsLeft = string.Create(CultureInfo.InvariantCulture, $"Beat {input.Beat}"),
            BeatsLeft = left is { } remaining ? AiOnlyBeatLimit.LeftLabel(remaining) : null,
            BeatsLeftUrgent = left is { } count && AiOnlyBeatLimit.IsUrgent(count),
            AfterBeatsLeft = after,
            WeatherIcon = input.WeatherWord is { Length: > 0 } ? input.WeatherIcon : null,
            ForceCaption = ForceBarCaption,
            Lead = input.Lead,
            Opposing = input.Opposing,
            LeadName = input.LeadName,
            OpposingName = input.OpposingName,
            LeadCount = input.LeadCount.ToString("N0", CultureInfo.InvariantCulture),
            OpposingCount = input.OpposingCount.ToString("N0", CultureInfo.InvariantCulture),
            LeadShare = total == 0 ? 0.5 : (double)input.LeadCount / total,
            ExitTip = input.Watching ? BattleWatchText.ExitTip : input.IsParty ? Tooltips.BattleControlTips.HumanExit : Tooltips.BattleControlTips.ObserverExit,
            WatchTag = input.Watching ? BattleWatchText.Tag : null,
            ExitLabel = input.Watching ? BattleWatchText.ExitLabel : BattleWatchText.PartyExitLabel,
            Note = input.Watching ? BattleWatchText.Note : null,
            CaptionFlagCodes = input.CaptionFlagCodes,
            Flags = input.Flags,
        };
    }
}
