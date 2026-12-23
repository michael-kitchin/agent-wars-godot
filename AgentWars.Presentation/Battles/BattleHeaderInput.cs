using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Battles;

/// <summary>What the battle header is told.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts of the header, taken from the newest battle view and from the newest world view, so that the model has no source of its own and keeps no state from the opening.</para>
/// <para>When to use: Built by the screen each time a beat, the stage or the world view changes.</para>
/// <para>Expected outcome: Plain values. The counts are what the viewer sees, and during a playback they are those from before the beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattleHeaderInput
{
    /// <summary>The world hex's code, or null when unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the world hex's code, or null when unknown.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Code { get; init; }

    /// <summary>The hex's name as the world map's texts build it, or empty.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex's name as the world map's texts build it, or empty.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Caption { get; init; }

    /// <summary>The beat number. During a playback it is the next beat's.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the beat number. During a playback it is the next beat's.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Beat { get; init; }

    /// <summary>The beat limit of the match, or null for unlimited.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the beat limit of the match, or null for unlimited.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? BeatLimit { get; init; }

    /// <summary>Whether the battle is between AI seats only.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the battle is between AI seats only.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool AiOnly { get; init; }

    /// <summary>Whether a beat plays back.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a beat plays back.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Playing { get; init; }

    /// <summary>The quiet beats in a row.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the quiet beats in a row.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int QuietStreak { get; init; }

    /// <summary>Whether the battle has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the battle has ended.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Ended { get; init; }

    /// <summary>The date of the match, or empty.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the date of the match, or empty.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string DateText { get; init; }

    /// <summary>Whether the opposing side is Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the opposing side is Neutral.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool GarrisonDefends { get; init; }

    /// <summary>The weather word, or null when the weather bonus is off or the weather is unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the weather word, or null when the weather bonus is off or the weather is unknown.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherWord { get; init; }

    /// <summary>The weather icon's name, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the weather icon's name, or null.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherIcon { get; init; }

    /// <summary>The lead party.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the lead party.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Lead { get; init; }

    /// <summary>The opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the opposing party.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Opposing { get; init; }

    /// <summary>The display name of the lead party.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the display name of the lead party.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string LeadName { get; init; }

    /// <summary>The display name of the opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the display name of the opposing party.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OpposingName { get; init; }

    /// <summary>The lead party's sub-units, carried ones included.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the lead party's sub-units, carried ones included.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int LeadCount { get; init; }

    /// <summary>The opposing party's sub-units, carried ones included.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the opposing party's sub-units, carried ones included.</para>
    /// <para>When to use: Set it when a <see cref="BattleHeaderInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int OpposingCount { get; init; }

    /// <summary>Whether this client plays one of the battle's two parties.</summary>
    /// <remarks>
    /// <para>Purpose: A party's header has no beats left, no "Holding fire", and its own Exit tip.</para>
    /// <para>When to use: Fill it from <see cref="Planning.BattleParty.Of"/> with the newest view.</para>
    /// <para>Expected outcome: False for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsParty { get; init; }

    /// <summary>Whether this seat looks on at a battle that two other sides fight.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher's header carries the Watching tag and a way back to the world map in place of Exit Battle.</para>
    /// <para>When to use: Set from <see cref="BattleViewer.Watches"/>.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Watching { get; init; }

    /// <summary>Whether both parties are people, so the limit between humans applies and quiet beats end nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The header names the beats that remain for a battle between two people, for the parties and for watchers.</para>
    /// <para>When to use: Set from the seat kinds of the match view.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BetweenHumans { get; init; }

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
}
