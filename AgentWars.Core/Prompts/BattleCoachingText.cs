using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The coaching text of a battle's system prompt.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>coachingTextTactical.ts</c>: the Battle Context block and the Orders Guidance sections of a battle.</para>
/// <para>When to use: By the system prompt of a battle consultation.</para>
/// <para>Expected outcome: Static text that equals the reference's byte for byte.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleCoachingText
{
    /// <summary>The priority line of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander what a battle is for.</para>
    /// <para>When to use: First in the Battle Context.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string PriorityBlock = "- Your priority is to engage enemy forces and inflict losses when advantageous";

    /// <summary>The bullet that says standing orders are inert in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit with no order is idle for the beat.</para>
    /// <para>When to use: In the Using the Briefing section.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string StandingOrdersInertBullet = "- Standing orders do not move sub-units in battle, so a sub-unit with a move option and no order is idle for the beat.";

    /// <summary>The bullet about the point budget of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Says how a destination beyond the budget is clamped.</para>
    /// <para>When to use: In the Using the Briefing section.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ReachBullet = "- A destination beyond this beat's point budget is clamped to the first reachable leg. When that shortened step is not the ordered cell and the sub-unit can already shoot, the move is dropped unless the step enters a cell that holds an enemy.";

    /// <summary>The bullet about sealift orders.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cargo orders of a battle.</para>
    /// <para>When to use: In the Air and Naval Units section of a battle with naval units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SealiftBullet = "- Sealift (when Naval Transport Status is present): issue embark / transport_move / disembark in orders[] as needed; while embarked, explicit_move and disembark both clear cargo and march in one action.";

    /// <summary>The bullet about callbacks.</summary>
    /// <remarks>
    /// <para>Purpose: Says that subscriptions name sub-units and end with the battle.</para>
    /// <para>When to use: In the Callbacks and Messages section.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string CallbackBullet = "- Unit-scoped callbacks use sub-unit ids; the response replaces the entire subscription list, so omit the array or send [] to clear every subscription this beat; all of them are also cleared when the battle ends. An empty Active Callbacks table means you have no self-chosen triggers; under event-driven policy only engine-forced consultations remain unless you subscribe now.";

    /// <summary>The bullet about a beat the model is not consulted for.</summary>
    /// <remarks>
    /// <para>Purpose: Says that sub-units issue nothing in an unconsulted beat.</para>
    /// <para>When to use: In the Callbacks and Messages section.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string UnconsultedBeatBullet = "- The model is consulted when a subscribed event fires or when the engine forces a consultation; a beat it is not consulted for is a beat in which its sub-units issued nothing.";

    /// <summary>Writes the Battle Context.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalContextCoaching</c>: the priority, the strategy and doctrine, and the rule block of messages.</para>
    /// <para>When to use: Once for each battle system prompt.</para>
    /// <para>Expected outcome: The bullets, joined by line feeds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates of the battle.</param>
    public static string Context(CoachingGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the battle context");
        string doctrine = DoctrineText.Battle(gates.Doctrine);
        string doctrineLine = doctrine.Length > 0 ? $"\n{doctrine}" : string.Empty;
        string messages = gates.Talk is { } talk ? SideMessageRuleText.Block(talk, gates.BattleTalk ?? new BattleTalkWording(false, true)) : string.Empty;
        return string.Join('\n', new[] { PriorityBlock, $"{StrategicCoachingText.StrategyBlock(true)}{doctrineLine}", messages }.Where(part => part.Length > 0));
    }

    /// <summary>Writes the Orders Guidance sections of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalCoachingSections</c>: Using the Briefing, Air and Naval Units, and Callbacks and Messages.</para>
    /// <para>When to use: Once for each battle system prompt.</para>
    /// <para>Expected outcome: The sections that have bullets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates of the battle.</param>
    public static ImmutableArray<CoachingSection> Sections(CoachingGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the battle coaching sections");
        List<string> airAndNaval = [];
        if (gates.HasAirUnits)
        {
            airAndNaval.Add(AirStrikeBullet());
        }

        if (gates.HasNavalUnits)
        {
            airAndNaval.Add(SealiftBullet);
        }

        List<string> callbacks = [CallbackBullet, UnconsultedBeatBullet];
        if (gates.IncludeExitBattle)
        {
            callbacks.Add(ExitBattleBullet(gates.BattleTalk?.Truce == true, gates.StepLosses));
        }

        CoachingSection[] sections =
        [
            new(SubsectionHeadings.UsingTheBriefing, [TempoBullet(gates.HasAirUnits), StandingOrdersInertBullet, OptionCopyText.CopyOrRoutingBullet(gates, true), ReachBullet]),
            new(SubsectionHeadings.AirAndNavalUnits, [.. airAndNaval]),
            new(SubsectionHeadings.CallbacksAndMessages, [.. callbacks]),
        ];
        return [.. sections.Where(section => !section.Bullets.IsEmpty)];
    }

    /// <summary>Writes the bullet about taking a listed shot.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander to copy a listed shot unless the odds are bad.</para>
    /// <para>When to use: First in the Using the Briefing section.</para>
    /// <para>Expected outcome: One bullet, which names the air-strike row when the side has air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAirUnits">Whether the side has an air sub-unit.</param>
    private static string TempoBullet(bool hasAirUnits)
    {
        string listed = hasAirUnits ? "Copy a listed shot, including an air-strike row, from Best Options" : "Copy a listed shot from Best Options";
        return $"- {listed} unless its Odds show Kill below 50% and Loss at least 50%. An em dash is not that case. A shot resolves before movement and does not use the move. Do not invent a target.";
    }

    /// <summary>Writes the bullet about air sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: Says where an air sub-unit may strike, drop and ferry.</para>
    /// <para>When to use: In the Air and Naval Units section of a battle with air units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string AirStrikeBullet() => string.Create(CultureInfo.InvariantCulture, $"- An air sub-unit may strike or drop anywhere in the footprint, or ferry one hop to an intact airport cell. It carries up to {OptionCopyText.AirliftInfantryCapacity} infantry sub-units, and a drop lands all of them. A drop onto a cell fortified by the other side is illegal. It cannot strike and drop, or drop and ferry, in the same beat.");

    /// <summary>Writes the bullet about leaving the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches when to set exitBattle and what ends a battle.</para>
    /// <para>When to use: In the Callbacks and Messages section of a battle whose answer has the field.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="talkEnabled">Whether the commanders may agree to stop fighting.</param>
    /// <param name="stepLosses">Whether the match plays with step losses, which wear units down at the end instead of removing the weakened ones.</param>
    private static string ExitBattleBullet(bool talkEnabled, bool stepLosses)
    {
        string agreed = talkEnabled ? "when you and the other commander have agreed to stop fighting, " : string.Empty;
        string ending = stepLosses
            ? "Either ending keeps every world-map unit that still has a sub-unit standing: it loses hits to match the hits its sub-units lost, but it is not removed."
            : "Either ending still destroys every world-map unit, on both sides, that has fewer than half of its sub-units left, so holding fire until the battle ends does not save a unit that has already lost more than half.";
        return string.Create(CultureInfo.InvariantCulture, $"- Set exitBattle to true {agreed}when your side has an overwhelming numerical advantage, or when you have no order you can legally give. Set it to false otherwise. The battle ends after a beat in which both commanders set it. It also ends on its own after {QuietBeats.ToEnd} beats in a row with no shots, no melee, and no unit moving closer to the enemy. A battle that ends in either way leaves both sides' units in the same world-map hex, where they fight again next turn unless one side moves out. {ending} Orders in this reply still resolve for this beat.");
    }
}
