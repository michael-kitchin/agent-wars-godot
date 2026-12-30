using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>The options chosen when a match was created.</summary>
/// <remarks>
/// <para>Purpose: Holds the unit cap size, the win rule and whether fog of war applies.</para>
/// <para>When to use: In the match state.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Size">The match size, which sets the unit caps.</param>
/// <param name="Victory">The win rule and its limit.</param>
/// <param name="FogOfWar">Whether sides see only what their units see. It is stored now and used when the host plays this match.</param>
public sealed record MatchSettings(GameSize Size, VictorySettings Victory, bool FogOfWar)
{
    /// <summary>The four optional bonuses and the start month.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every rule read the levels that the host chose for this match.</para>
    /// <para>When to use: By the weather, tech and origin rules.</para>
    /// <para>Expected outcome: <see cref="MatchBonuses.Off"/> when the match named none, so older results stay as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchBonuses Bonuses { get; init; } = MatchBonuses.Off;

    /// <summary>Whether the lines of what the AI commanders could see are worked out and drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's Sight cues option. It works only while fog of war is on.</para>
    /// <para>When to use: At the start of resolving each turn, and when the option is shown or changed.</para>
    /// <para>Expected outcome: On for a new match. A match file that has no row for it reads as off, as the reference's does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool SightCues { get; init; } = true;

    /// <summary>Whether units take more than one hit to destroy.</summary>
    /// <remarks>
    /// <para>Purpose: The Step losses option, which is fixed when the match is created. It also turns on repair, weather attrition and the adjusted prices.</para>
    /// <para>When to use: By every rule that depends on how many hits a unit takes, through <see cref="Strength.UnitStrength"/>.</para>
    /// <para>Expected outcome: Off unless the creator of the match turned it on, and off for a match file that has no key for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool StepLosses { get; init; }

    /// <summary>The options for messages and agreements between sides.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the six choices that control talk and the two that are fixed at the start. The settings are part of every view, so every player sees all eight values.</para>
    /// <para>When to use: By the gates, the talk stage and the checks of messages.</para>
    /// <para>Expected outcome: <see cref="DiplomacySettings.Default"/> when the match named none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DiplomacySettings Diplomacy { get; init; } = DiplomacySettings.Default;

    /// <summary>The options that decide whether and how battles are fought.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the three battle options with the other options of the match.</para>
    /// <para>When to use: When the host decides to offer or run a battle.</para>
    /// <para>Expected outcome: <see cref="BattleSettings.Off"/> for a match that names none, which leaves every match as it is without battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleSettings Battles { get; init; } = BattleSettings.Off;

    /// <summary>The options that matter when several people play.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the turn timer, what happens when a player drops, when the match pauses and what a knocked-out player sees with the other options of the match.</para>
    /// <para>When to use: By the host when it decides a timer, a drop, a pause or a view.</para>
    /// <para>Expected outcome: <see cref="HumanSettings.Default"/> for a match that names none, which changes nothing for a match with one person.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HumanSettings Humans { get; init; } = HumanSettings.Default;
}
