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
    /// <summary>The code of the battle's world hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the header its title, which names the hex where the battle is fought.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the map's hex codes; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: The hex's code; null or empty when the hex has no code, and the title is then plain Battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Code { get; init; }

    /// <summary>The name of the battle's hex as the world map's place texts write it.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the viewer where the battle is, under the title.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the map's places; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: The place caption; an empty string for a hex with no place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Caption { get; init; }

    /// <summary>The number of the beat that the header shows.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how far the battle has gone and counts down the beats that are left.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the battle moment; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: A beat number from 1; during a playback it is the number of the next beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Beat { get; init; }

    /// <summary>The most beats that a battle of this kind may last in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the header show how many beats remain before the battle ends on the limit.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the match settings, the limit between humans for a battle of two people; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: A number of beats; null for no limit, and the countdown is then left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? BeatLimit { get; init; }

    /// <summary>Whether the battle is between two parties that are not both people.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the countdown of beats for an observer of such a battle.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/>, true for a battle of two parties that are not both human seats; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: False for a battle with Neutral, and for one between two people, whose countdown comes from <see cref="BetweenHumans"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool AiOnly { get; init; }

    /// <summary>Whether a beat is being played back.</summary>
    /// <remarks>
    /// <para>Purpose: Switches the phase text of the status line between planning and resolution.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the battle moment; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: True shows Tactical resolution, false Tactical planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Playing { get; init; }

    /// <summary>The number of quiet beats in a row in a battle with no human party.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the Holding fire count, which ends the battle when it reaches the limit.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the battle view; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: A count from 0, always 0 unless <see cref="AiOnly"/> is on; the note shows from 1 until the battle ends, and never to a party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int QuietStreak { get; init; }

    /// <summary>Whether the battle has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the Holding fire count once the battle is over.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/>, true when the battle view has an end reason; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: True once the battle has an end reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Ended { get; init; }

    /// <summary>The date of the match on the current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the match's date to the status line, as the top bar shows it.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from <see cref="AgentWars.Presentation.Panels.TopBarModel.DateText"/>; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: The date text; an empty string leaves it out of the status line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string DateText { get; init; }

    /// <summary>Whether the opposing party is Neutral's garrison.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the note that the garrison defends in place to the status line.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/>, true when the opposing party has no seat; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: True for a battle against Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool GarrisonDefends { get; init; }

    /// <summary>The word for the weather on the battle's hex.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the weather to the status line, and decides whether the weather icon shows.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the weather rules when the weather bonus is on; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: The weather's name; null when the weather bonus is off, and the weather and its icon are then left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherWord { get; init; }

    /// <summary>The name of the icon for the weather on the battle's hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client draw the weather beside its word.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> with <see cref="WeatherWord"/>; read by <see cref="BattleHeaderModel.Create"/>, which keeps it only when the word is shown.</para>
    /// <para>Expected outcome: An icon name; null when the weather bonus is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? WeatherIcon { get; init; }

    /// <summary>The party shown first in the header and on the left of the force bar.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the viewer's own party first when the viewer fights in the battle.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/>, the viewer's party when it is one of the two, else the battle's lead party; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: One of the two parties of the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Lead { get; init; }

    /// <summary>The party shown second in the header and on the right of the force bar.</summary>
    /// <remarks>
    /// <para>Purpose: Names the other side of the battle, and Neutral there makes the garrison note.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/>, the party that is not <see cref="Lead"/>; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: One of the two parties of the battle; Neutral for a battle against the garrison.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Opposing { get; init; }

    /// <summary>The display name of the lead party.</summary>
    /// <remarks>
    /// <para>Purpose: Names the lead party in the header.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the side names of the map and match; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: The name that the map and the match give the side, Neutral's included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string LeadName { get; init; }

    /// <summary>The display name of the opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: Names the opposing party in the header.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the side names of the map and match; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: The name that the map and the match give the side, Neutral's included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OpposingName { get; init; }

    /// <summary>The number of the lead party's sub-units in the battle, carried ones included.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the force bar its number and its share for the lead party.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the units of the battle view, which the viewer sees; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: A count from 0; during a playback it is the count from before the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int LeadCount { get; init; }

    /// <summary>The number of the opposing party's sub-units in the battle, carried ones included.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the force bar its number and its share for the opposing party.</para>
    /// <para>When to use: Set by <see cref="BattleHeaderFacts.Of"/> from the units of the battle view, which the viewer sees; read by <see cref="BattleHeaderModel.Create"/>.</para>
    /// <para>Expected outcome: A count from 0; when both counts are 0 the bar is split in half.</para>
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
