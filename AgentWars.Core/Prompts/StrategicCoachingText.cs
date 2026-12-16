using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Production;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>One titled group of coaching bullets.</summary>
/// <remarks>
/// <para>Purpose: Carries a heading and the bullets under it.</para>
/// <para>When to use: Built by the coaching builders.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The sub heading</param>
/// <param name="Bullets">The bullets in order</param>
public sealed record CoachingSection(string Title, ImmutableArray<string> Bullets);

/// <summary>The coaching text of a strategic turn.</summary>
/// <remarks>
/// <para>Purpose: Gives the goals, strategy, tools and doctrine of the context and the bullets of the orders guidance.</para>
/// <para>When to use: Read by the system prompt.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicCoachingText
{
    /// <summary>The scouting bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches to regain contact when no enemy is seen.</para>
    /// <para>When to use: Part of using the briefing.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ScoutingBullet = "- When the briefing shows no observed enemy unit, move to regain contact along plausible approaches rather than holding position.";

    /// <summary>The win bullet for a match without a share.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the knockout rule.</para>
    /// <para>When to use: Part of winning.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string WinPathsBullet = "- Win by being the last side standing: an enemy is knocked out when other sides and Neutral together hold every hex of its home region, when its home cities are destroyed, or when it holds no city hex anywhere. Those are the cells that matter. A side with only a few city hexes left is close to being knocked out.";

    /// <summary>The free for all bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that every side is an enemy.</para>
    /// <para>When to use: Part of winning.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FreeForAllBullet = "- Every other side is your enemy, and they are enemies of each other. A side busy fighting a third side is exposed; a side about to knock out another may become the strongest. Neutral garrisons hold their hexes and fire on anything in range. A loaded ship sails to a landing, unloads, and then holds.";

    /// <summary>The turn limit sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Says that the most city hexes wins at the limit.</para>
    /// <para>When to use: Appended to the win bullet.</para>
    /// <para>Expected outcome: A sentence that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TurnLimitWinSentence = " If the turn limit arrives first, the most city hexes wins.";

    /// <summary>The bullet about firing and moving.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that a shot does not use the move.</para>
    /// <para>When to use: Part of using the briefing.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FireStillMovesBullet = "- A unit that fires can still move, and a ferried air unit arrives after ground movement.";

    /// <summary>The bullet about orderless units.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches to give each one a standing order.</para>
    /// <para>When to use: Part of standing orders.</para>
    /// <para>Expected outcome: Three paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OrderlessBullet = "- For every unit listed in the Units Without Standing Orders table, add an orders[] entry with action assign_order. When Suggested Destination is a bare hex, march there. That hex may be the enemy-occupied hex. When an enemy is observed, it is a legal destination that closes on the nearest enemy. When no enemy is observed, that hex may lie beyond this turn's movement budget; it is still the march destination. Use pursue only when you supply an enemy unit id, not in place of that hex."
        + "\n\n  When Suggested Destination starts with defend, assign defend on that hex, including when no enemy is observed. Do not march an air unit. When the cell is —, do not invent a march and do not invent a defend. Never march to the unit's current Hex; that order is ignored as already arrived and the unit holds. An explicit_move to the unit's current Hex is ignored as already arrived and the unit holds."
        + "\n\n  Copy a Suggested Destination hex into explicit_move only when Best Options lists that same hex for that unit this turn. Otherwise, when you need a one-step explicit_move this turn, copy a Best Options approach, advance, or move/melee Target Hex for that unit. That hex is already inside this turn's movement budget, including weather. Do not copy a farther hex from the printed nearest-enemy path.";

    /// <summary>The bullet about units that have orders.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches when to override a mission.</para>
    /// <para>When to use: Part of standing orders.</para>
    /// <para>Expected outcome: Four paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string LeaveMissionsBullet = "- Units with a healthy standing order do not need explicit orders from you unless you want to override their current mission this turn; the attention column marks stalled orders, and marches or defend orders whose next move recedes from the nearest enemy."
        + "\n\n  A defend order with status en_route walks the unit back to its defend post; to keep the unit where it is, assign defend on its current hex."
        + "\n\n  An explicit_move that takes a unit off its defend post moves the post to that destination."
        + "\n\n  A this-turn move/melee Target Hex is such an override — copy it even when the unit is already marching. After a unit fires, do not leave it on a standing march that recedes from that enemy: assign defend to hold contact, cancel the march, or remarch toward the enemy.";

    /// <summary>The bullet about idle air units.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches to ferry or drop.</para>
    /// <para>When to use: Part of air and naval units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string IdleAirBullet = "- For every air unit with no strike and no drop, ferry along owned airports toward the fighting, but only when Air Operations Status shows that unit's Base Intact and Base Controlled columns as yes. Air-drop embarked infantry onto the fight when the target is within 3 and a land march cannot reach it this turn. An air unit cannot strike and drop, or drop and ferry, on the same turn.";

    /// <summary>The bullet about ship routes.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that ships stay on water.</para>
    /// <para>When to use: Part of air and naval units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NavalRoutingBullet = "- Naval units cannot enter land cells; to engage a land target, move to the nearest water or coastal cell within range.";

    /// <summary>The bullet about sealift.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how to carry land force over water.</para>
    /// <para>When to use: Part of air and naval units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SealiftBullet = "- When land force must cross water, embark at a legal cell, move the transport, then disembark; loading requires a coastal cell, a land seaport with water or coast next to it, or a controlled seaport on transit water. Use the Naval Transport Status section for each naval unit (capacity, cargo already aboard, nearest embark hex). While embarked, explicit_move and disembark both clear cargo and march in one action.";

    /// <summary>The bullet about launching missiles.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that an unlaunched missile does nothing.</para>
    /// <para>When to use: Part of air and naval units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MissileLaunchBullet = "- Launch every missile that Missile Forces lists a target for. Copy the first target row that names the missile into missileLaunches. A missile that is never launched destroys nothing.";

    /// <summary>The airlift bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches to prefer an airport chain to a longer sea trip.</para>
    /// <para>When to use: Part of air and naval units.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AirliftPreferenceBullet = "- Prefer airlift when an airport chain reaches and a ship would take longer.";

    /// <summary>The shared home bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that shared cells count for each side.</para>
    /// <para>When to use: Part of winning.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SharedHomeBullet = "- When more than one home region lists the same cells, the listed shared cells count toward each of those sides, so holding them serves defence and attack at once.";

    /// <summary>The callback bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that the reply replaces the subscription list.</para>
    /// <para>When to use: Part of memory and callbacks.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string CallbackBullet = "- Subscribe only to events from the engine's event vocabulary; the response replaces the entire subscription list, so repeat every subscription you still want. Omit the array or send [] to clear every subscription. An empty Active Callbacks table means you have no self-chosen triggers; under event-driven policy only engine-forced consultations remain unless you subscribe now.";

    /// <summary>The bullet about turns without a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that an unconsulted turn issues nothing.</para>
    /// <para>When to use: Part of memory and callbacks.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string UnconsultedTurnBullet = "- The model is consulted when a subscribed event fires or when the engine forces a consultation; a turn it is not consulted for is a turn in which it issued nothing.";

    /// <summary>The tool budget bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that rounds are limited.</para>
    /// <para>When to use: Part of messages and rounds.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ToolBudgetBullet = "- Rounds are limited. After the last round, tools are withdrawn and you get one reply to submit orders; once destinations are chosen, submit.";

    /// <summary>Writes the strategic context.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the goals, strategy, tools, doctrine and the rule texts of the campaign, operations and posture.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: Blocks joined by line breaks and blank lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    public static string Context(CoachingGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the strategic context, campaign {0}", gates.CampaignEnabled);
        string doctrine = DoctrineText.Strategic(gates.Doctrine, gates.CampaignEnabled);
        string tools = ToolsBlock(gates);
        string toolsLine = tools.Length > 0 ? $"\n{tools}" : string.Empty;
        string doctrineLine = doctrine.Length > 0 ? $"\n{doctrine}" : string.Empty;
        string messages = gates.Talk is { } talk ? SideMessageRuleText.Block(talk) : string.Empty;
        string message = string.Join('\n', new[] { GoalsBlock(gates), $"{StrategyBlock()}{toolsLine}{doctrineLine}", messages }.Where(part => part.Length > 0));
        string withCampaign = gates.CampaignEnabled ? $"{message}\n\n{CampaignRuleText.Build(gates.OperationsEnabled, gates.Talk)}" : message;
        string withOperations = gates.OperationsEnabled ? $"{withCampaign}\n\n{OperationRuleText.Build(gates.OperationsEnabled, gates.CampaignEnabled, gates.Talk)}" : withCampaign;
        return gates.PostureEnabled ? $"{withOperations}\n\n{PostureRuleText.Build(gates.CampaignEnabled)}" : withOperations;
    }

    /// <summary>Writes the sections of the orders guidance.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the bullets under their headings and drops empty groups.</para>
    /// <para>When to use: Called when the orders guidance is written.</para>
    /// <para>Expected outcome: The sections that have bullets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    public static ImmutableArray<CoachingSection> Sections(CoachingGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Debug("Writing the strategic coaching sections");
        var winning = new List<string>();
        if (gates.IncludeScenarioWinPaths)
        {
            string winPaths = gates.ControlWinMinUrbanShare is { } share ? ScenarioGoalText.RegionalWinPathsBullet(share) : WinPathsBullet;
            winning.Add(gates.TurnLimitVictory ? $"{winPaths}{TurnLimitWinSentence}" : winPaths);
        }

        if (gates.SeatCount >= 3)
        {
            winning.Add(FreeForAllBullet);
        }

        if (gates.IncludeScenarioWinPaths && gates.HomeRegionsOverlap)
        {
            winning.Add(SharedHomeBullet);
        }

        List<string> usingTheBriefing = [OptionCopyText.CopyOrRoutingBullet(gates), ScoutingBullet, FireStillMovesBullet, TempoBullet(gates.HasAirUnits)];
        var standing = new List<string>();
        if (gates.OrdersEnabled)
        {
            standing.AddRange([OrderlessBullet, LeaveMissionsBullet]);
        }

        var airAndNaval = new List<string>();
        if (gates.HasAirUnits)
        {
            airAndNaval.AddRange([IdleAirBullet, AirliftPreferenceBullet]);
        }

        if (gates.HasNavalUnits)
        {
            airAndNaval.AddRange([NavalRoutingBullet, SealiftBullet]);
        }

        if (gates.HasMissileUnits)
        {
            airAndNaval.Add(MissileLaunchBullet);
        }

        List<string> production = gates.ProductionEnabled ? [ProductionBullet(gates)] : [];
        var memoryAndCallbacks = new List<string>();
        if (gates.MemoryEnabled)
        {
            memoryAndCallbacks.Add(MemoryBullet(gates.CampaignEnabled));
        }

        memoryAndCallbacks.AddRange([CallbackBullet, UnconsultedTurnBullet]);
        CoachingSection[] all =
        [
            new(SubsectionHeadings.Winning, [.. winning]),
            new(SubsectionHeadings.UsingTheBriefing, [.. usingTheBriefing]),
            new(SubsectionHeadings.StandingOrdersGuidance, [.. standing]),
            new(SubsectionHeadings.AirAndNavalUnits, [.. airAndNaval]),
            new(SubsectionHeadings.ProductionQueues, [.. production]),
            new(SubsectionHeadings.MemoryAndCallbacks, [.. memoryAndCallbacks]),
            new(SubsectionHeadings.MessagesAndRounds, [ToolBudgetBullet]),
        ];
        return [.. all.Where(section => !section.Bullets.IsEmpty)];
    }

    /// <summary>Writes the tools block of the context.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the missile, ship, air and mercenary tools the seat has or could build.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: A bullet with numbered lines, or an empty string when no tool applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    public static string ToolsBlock(CoachingGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        CultureInfo c = CultureInfo.InvariantCulture;
        string objective = gates.CampaignEnabled ? "the campaign target" : "your objective";
        var kept = new List<string>();
        if (gates.HasMissileUnits || gates.CanBuildMissile)
        {
            kept.Add(string.Create(c, $"Missiles destroy city cells, airports, and seaports up to {gates.Rules.MissileRangeHexes} hexes away, beyond the reach of aircraft. Build one in a city that reaches a large enemy city, then launch it."));
        }

        if (gates.HasNavalUnits || gates.CanBuildNaval)
        {
            kept.Add(string.Create(c, $"Naval units shell any hex within {CombatValues.WeaponRange(UnitType.Naval)} of them, and carry ground units to a coast the enemy has left open."));
        }

        if (gates.HasAirUnits)
        {
            kept.Add(string.Create(c, $"Air units strike within {CombatValues.AirStrikeRange} hexes of their airport, carry up to {OptionCopyText.AirliftInfantryCapacity} infantry units between airports, and drop them within {CombatValues.AirStrikeRange} hexes."));
        }

        if (gates.MercenariesAvailable)
        {
            kept.Add($"Mercenaries are raised for credits in any explored city outside an enemy home region that holds no enemy unit. They do not count toward unit caps. Raise them beside {objective}, or behind the enemy to split its force.");
        }

        if (kept.Count == 0)
        {
            return string.Empty;
        }

        return "- Your tools are:\n" + string.Join('\n', kept.Select((text, index) => string.Create(c, $"    ({index + 1}) {text}")));
    }

    /// <summary>Writes the goals block.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the priorities of the seat.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: One bullet with numbered lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    private static string GoalsBlock(CoachingGates gates)
    {
        if (gates.IncludeScenarioWinPaths)
        {
            return "- Your goals are, in priority order:\n    (1) Take and hold enemy cities. Taking cities is how you knock sides out.\n    (2) Bring more force to each fight than the enemy can. Mass your ground units before an attack, and use ships, aircraft, and mercenaries to put units where the enemy is weak.\n    (3) Stop the enemy doing the same. Destroy the city cells, airports, and seaports that build and move its units.\n    (4) Keep enough units at home to stop a raid on your cities.\n    (5) Keep every city building, and keep credits coming in for mercenaries.\n    (6) Scout with a few units, not your main force.";
        }

        return "- Your goals are, in priority order:\n    (1) Destroy enemy forces where you outnumber them.\n    (2) Mass your ground units before each attack. Units that arrive one at a time are destroyed one at a time.\n    (3) Destroy the city cells, airports, and seaports that build and move enemy units.\n    (4) Keep every city building.";
    }

    /// <summary>Writes the strategy block.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the three rules of the seat's strategy.</para>
    /// <para>When to use: Called when the strategic context is written.</para>
    /// <para>Expected outcome: One bullet with numbered lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">True to say beat in place of turn.</param>
    internal static string StrategyBlock(bool battle = false) => $"- Your strategy is:\n    (1) Attack where you outnumber the defenders, and avoid fights where you do not.\n    (2) Strike gaps the enemy cannot reinforce quickly.\n    (3) Keep the initiative: move toward your objective every {(battle ? "beat" : "turn")}.";

    /// <summary>Writes the tempo bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches to copy a listed shot unless its odds are bad.</para>
    /// <para>When to use: Part of using the briefing.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasAirUnits">Whether the seat has an air unit</param>
    private static string TempoBullet(bool hasAirUnits)
    {
        string listed = hasAirUnits ? "Copy a listed shot, including an air-strike row, from Best Options" : "Copy a listed shot from Best Options";
        return $"- {listed} unless its Odds show Kill below 50% and Loss at least 50%. An em dash is not that case. A shot resolves before movement and does not use the move. Do not invent a target.";
    }

    /// <summary>Writes the production bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches what to queue and when to leave a queue alone.</para>
    /// <para>When to use: Part of production queues.</para>
    /// <para>Expected outcome: One bullet of several paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    private static string ProductionBullet(CoachingGates gates)
    {
        string guidance = ProductionCaps.QueueGuidance.Replace(". A hex whose available types", ".\n\n  A hex whose available types", StringComparison.Ordinal);
        return "- When a controlled cell can build and its queue is empty, queue something."
            + $"\n\n  Keep enough credits coming in to pay your mercenaries; the {SectionHeadings.Mercenaries} section says how long your treasury lasts. Credits are the only way to raise mercenaries, and mercenaries are the only units you can place away from your own cities."
            + $"\n\n  {MercenaryRuleText.CreditsCountGuidance(new RuleTextGates(gates.Rules, MatchBonuses.Off))}"
            + $"\n\n  {SectionHeadings.ProductionPriorities}, under {SectionHeadings.ProductionStatus}, names a city for a missile, a naval unit, or credits when one is worth building. Queue what it names before filling the other cities.\n\n  "
            + guidance
            + "\n\n  When every unit type for that cell is capped and it lists neither fortification nor credits, leave the queue alone so it resumes when the cap frees."
            + "\n\n  When the Production attention flag is present, it names the hexes to queue and the types they can still build."
            + $"\n\n  When an attention bullet names paused queues, apply the fix in {SectionHeadings.PausedQueues} under {SectionHeadings.ProductionStatus}."
            + string.Create(CultureInfo.InvariantCulture, $"\n\n  A city is exposed when an enemy unit you can see or remember is within {ProductionExposure.ExposedRadius} hexes.");
    }

    /// <summary>Writes the memory bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the turn objectives note.</para>
    /// <para>When to use: Part of memory and callbacks.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="campaignEnabled">Whether the seat has a campaign</param>
    private static string MemoryBullet(bool campaignEnabled)
    {
        string note = campaignEnabled ? " Do not persist the campaign target either; the Campaign Objective section supplies it." : string.Empty;
        return "- Write a short persistent note under the key turn_objectives, naming this turn's objectives and the units assigned to them. Overwrite that same key every strategic turn. Never put the turn number in a key. When all 5 persistent slots are full, a new key replaces the oldest persistent note. Do not persist enemy positions or rosters, which the briefing already supplies fresh each turn." + note;
    }
}
