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
    /// <summary>The header's title, such as <c>Battle at (E8)</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hex the battle is fought on by its map code, as the reference's header does.</para>
    /// <para>When to use: Set by <see cref="Create"/> from the input's map code, and drawn as the title label by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: <c>Battle at (</c> and the code <c>)</c>, or plain <c>Battle</c> when the hex has no code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The name of the battle's hex, shown beside the title.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player which place the battle is for, in words, next to the code of the title.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.Caption"/>, and drawn as the caption label by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: The place's caption text, or empty for a hex with no place name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Caption { get; init; }

    /// <summary>The start of the status line, up to the beats-left count, such as <c>Beat 2</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The status line is drawn in three labels so that the beats-left count between them can take its own color.</para>
    /// <para>When to use: Set by <see cref="Create"/>, and drawn as the first status label by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: <c>Beat</c> and the current beat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string BeforeBeatsLeft { get; init; }

    /// <summary>The beats-left count of the status line, such as <c> (4 left)</c>, or null when it is not shown.</summary>
    /// <remarks>
    /// <para>Purpose: Warns how close a battle with a beat limit is to its end.</para>
    /// <para>When to use: Set by <see cref="Create"/> for an AI-only battle seen by an observer or a battle between two humans, and drawn as the middle status label by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: The label from <see cref="AiOnlyBeatLimit.LeftLabel"/>, with its leading space. Null for any other battle or when the limit is unlimited, which leaves the label empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? BeatsLeft { get; init; }

    /// <summary>Whether the beats-left count is low enough to show in the attack color.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the eye to a battle that is about to reach its beat limit, as the reference does.</para>
    /// <para>When to use: Set by <see cref="Create"/> with <see cref="AiOnlyBeatLimit.IsUrgent"/>, and read by the Godot client's <c>BattleHeader</c> to color the count.</para>
    /// <para>Expected outcome: True at five beats left or fewer, which draws the count in the attack color. False draws it in the muted text color, and is always false when <see cref="BeatsLeft"/> is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool BeatsLeftUrgent { get; init; }

    /// <summary>The rest of the status line after the beats-left count: the phase, the quiet count, the date, the garrison note and the weather.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the part of the status that follows the countdown, each piece led by <c> · </c>.</para>
    /// <para>When to use: Set by <see cref="Create"/>, and drawn as the last status label by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: Always starts with <c> · Tactical planning</c> or <c> · Tactical resolution</c>. The other pieces are left out when they do not apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string AfterBeatsLeft { get; init; }

    /// <summary>The name of the weather icon of the battle's hex, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the header show the hex's weather as an icon beside its word.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.WeatherIcon"/>, and drawn by the Godot client's <c>BattleHeader</c> just before <see cref="WeatherWord"/>, as the reference does.</para>
    /// <para>Expected outcome: An icon name such as <c>rain</c>. Null when the match has weather off or the input has no weather word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherIcon { get; init; }

    /// <summary>The weather's word at the end of the status line, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client draw the weather's icon between <see cref="AfterBeforeWeather"/> and this word.</para>
    /// <para>When to use: Set by <see cref="Create"/>, and read by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: A word such as <c>Heat</c>. Null when the match has weather off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherWord { get; init; }

    /// <summary>The part of <see cref="AfterBeatsLeft"/> before the weather's icon.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="AfterBeatsLeft"/> with the weather's word taken off its end, and the <c> · </c> before the weather kept.</para>
    /// <para>When to use: Set by <see cref="Create"/>, and drawn by the Godot client's <c>BattleHeader</c>.</para>
    /// <para>Expected outcome: <see cref="AfterBeatsLeft"/> itself when <see cref="WeatherWord"/> is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string AfterBeforeWeather { get; init; }

    /// <summary>The caption of the force bar.</summary>
    /// <remarks>
    /// <para>Purpose: Labels the bar that compares the two parties' counts.</para>
    /// <para>When to use: Set by <see cref="Create"/>, always as <see cref="ForceBarCaption"/>. The Godot client's <c>BattleForceBar</c> reads the constant directly, so only the tests read this property.</para>
    /// <para>Expected outcome: <c>Sub-units in battle</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ForceCaption { get; init; }

    /// <summary>The party drawn on the left of the force bar.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the color of the bar's left fill and of its left count.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.Lead"/>, and read by the Godot client's <c>BattleForceBar</c> for the party's bar color.</para>
    /// <para>Expected outcome: The battle's lead party, or the seat's own party when the seat is the opposing party, so that a party always sees its own side on the left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Lead { get; init; }

    /// <summary>The party drawn on the right of the force bar.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the color of the bar's track, of its right count and of its dot.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.Opposing"/>, and read by the Godot client's <c>BattleForceBar</c> for the party's bar color.</para>
    /// <para>Expected outcome: The party facing <see cref="Lead"/>. An owner with no seat, such as Neutral, when a garrison defends the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Opposing { get; init; }

    /// <summary>The name of the side of <see cref="Lead"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Names the left party of the force bar.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.LeadName"/>, and drawn by the Godot client's <c>BattleForceBar</c>, which hides it in a narrow window.</para>
    /// <para>Expected outcome: The side's display name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string LeadName { get; init; }

    /// <summary>The name of the side of <see cref="Opposing"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Names the right party of the force bar.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.OpposingName"/>, and drawn by the Godot client's <c>BattleForceBar</c>, which hides it in a narrow window.</para>
    /// <para>Expected outcome: The side's display name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OpposingName { get; init; }

    /// <summary>The number of sub-units of <see cref="Lead"/> in the battle, as text with group separators.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the left party's strength on the force bar.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.LeadCount"/>, and drawn by the Godot client's <c>BattleForceBar</c>.</para>
    /// <para>Expected outcome: The count in the invariant culture's <c>N0</c> format, such as <c>1,250</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string LeadCount { get; init; }

    /// <summary>The number of sub-units of <see cref="Opposing"/> in the battle, as text with group separators.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the right party's strength on the force bar.</para>
    /// <para>When to use: Set by <see cref="Create"/> from <see cref="BattleHeaderInput.OpposingCount"/>, and drawn by the Godot client's <c>BattleForceBar</c>.</para>
    /// <para>Expected outcome: The count in the invariant culture's <c>N0</c> format, such as <c>1,250</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OpposingCount { get; init; }

    /// <summary>The share of all sub-units in the battle that belong to <see cref="Lead"/>, from 0 to 1.</summary>
    /// <remarks>
    /// <para>Purpose: Sets how much of the force bar the left party's fill covers.</para>
    /// <para>When to use: Set by <see cref="Create"/>, and read by the Godot client's <c>BattleForceBar</c> as the fraction of the track's width to fill.</para>
    /// <para>Expected outcome: The lead's count over both counts. 0.5 when both counts are zero, so an empty battle shows an even bar.</para>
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

        string? weather = input.WeatherWord is { Length: > 0 } word ? word : null;
        string beforeWeather = weather is null ? after : after + " · ";
        after = weather is null ? after : beforeWeather + weather;

        int total = input.LeadCount + input.OpposingCount;
        return new BattleHeaderModel
        {
            Title = string.IsNullOrEmpty(input.Code) ? "Battle" : $"Battle at ({input.Code})",
            Caption = input.Caption,
            BeforeBeatsLeft = string.Create(CultureInfo.InvariantCulture, $"Beat {input.Beat}"),
            BeatsLeft = left is { } remaining ? AiOnlyBeatLimit.LeftLabel(remaining) : null,
            BeatsLeftUrgent = left is { } count && AiOnlyBeatLimit.IsUrgent(count),
            AfterBeatsLeft = after,
            WeatherIcon = weather is null ? null : input.WeatherIcon,
            WeatherWord = weather,
            AfterBeforeWeather = beforeWeather,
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
