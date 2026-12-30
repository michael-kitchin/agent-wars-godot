using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Storage;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the mercenary and credits rules of a prompt.</summary>
/// <remarks>
/// <para>Purpose: States hiring, upkeep, firing and the price of credits.</para>
/// <para>When to use: Called by the rules sections, the rules tool and the briefing builders.</para>
/// <para>Expected outcome: Static text and constants that equal the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MercenaryRuleText
{
    /// <summary>The header of the build status column.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the column.</para>
    /// <para>When to use: Used by the production tables.</para>
    /// <para>Expected outcome: <c>Building</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BuildStatusColumnHeader = "Building";

    /// <summary>The most rows that the mercenary briefing prints in a table.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the briefing short.</para>
    /// <para>When to use: Used by the mercenary briefing.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int BriefingMaxRows = 10;

    /// <summary>The warning that follows a funds line when the treasury cannot pay upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the warning.</para>
    /// <para>When to use: Used by the mercenary briefing.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FundsWarning = "Warning: unless more credits come in this turn, random mercenaries desert to Neutral at the end of it.";

    /// <summary>The advice that follows the funds warning.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the advice.</para>
    /// <para>When to use: Used by the mercenary briefing.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FundsWarningAction = "Queue more credits, and do not raise or rehire mercenaries this turn. Firing a mercenary you can spare also stops its upkeep.";

    /// <summary>The line for a briefing with no unit to rehire.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for an empty table.</para>
    /// <para>When to use: Used by the mercenary briefing.</para>
    /// <para>Expected outcome: The reference's line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoRehireCandidatesLine = "No Neutral unit you can see can be rehired.";

    /// <summary>The line for a briefing with no cell to raise units in.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for an empty table.</para>
    /// <para>When to use: Used by the mercenary briefing.</para>
    /// <para>Expected outcome: The reference's line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoRaiseOptionsLine = "No explored cell can raise mercenaries for you now.";

    /// <summary>The note about the id prefix of a rehired unit.</summary>
    /// <remarks>
    /// <para>Purpose: Stops a model from reading ownership out of an id.</para>
    /// <para>When to use: Used by the mercenary briefing.</para>
    /// <para>Expected outcome: The reference's note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string IdPrefixNote = "A rehired unit keeps the id prefix of the side that first created it. Who owns a unit comes from your roster and the enemy lists, not from its prefix.";

    /// <summary>The sentence that shows the production rows for hiring.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for the reply format.</para>
    /// <para>When to use: Used by the answer format text.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EnvelopeRowsSentence = "To hire, add {\"action\":\"raise_mercenaries\",\"hex\":\"<code>\",\"unitType\":\"infantry\",\"count\":1} or {\"action\":\"rehire_mercenary\",\"unitId\":\"<id>\"} rows to productionOrders. To fire a mercenary, add {\"action\":\"dismiss_mercenary\",\"unitId\":\"<id>\"}.";

    /// <summary>Finds the production points of one credits item.</summary>
    /// <remarks>
    /// <para>Purpose: The credits rules quote it. A credits item keeps the map's unadjusted infantry price on purpose, also with step losses.</para>
    /// <para>When to use: Called by the credits texts.</para>
    /// <para>Expected outcome: The infantry cost of the loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The rules of the loaded map.</param>
    private static int CreditsItemCost(MapRules rules) => rules.InfantryCost;

    /// <summary>Lists the upkeep of each hireable type.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the upkeep in the mercenary rules.</para>
    /// <para>When to use: Called by the two mercenary rules.</para>
    /// <para>Expected outcome: Text such as <c>infantry 1 (Advanced 1), armor 2 (4), naval 4 (8), air 8 (16)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match, which set the prices.</param>
    private static string UpkeepList(MatchSettings settings) => string.Join(", ", new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air }.Select(type =>
    {
        int basic = MercenaryPrices.Upkeep(settings, type, false);
        int advanced = MercenaryPrices.Upkeep(settings, type, true);
        string name = StoredText.Of(type);
        return type == UnitType.Infantry ? $"{name} {basic} (Advanced {advanced})" : $"{name} {basic} ({advanced})";
    }));

    /// <summary>Writes the credits part of the production cost line.</summary>
    /// <remarks>
    /// <para>Purpose: States what a credits item costs and gives.</para>
    /// <para>When to use: Called when the production rules are written.</para>
    /// <para>Expected outcome: The part, such as <c>a credits item costs 5 production points and adds 5 credits to your treasury (queue unitType "credits")</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that give the loaded map's costs.</param>
    public static string CreditsProductionPart(RuleTextGates gates)
    {
        GameLog.Trace("Writing the credits production part");
        return string.Create(CultureInfo.InvariantCulture, $"a credits item costs {CreditsItemCost(gates.Rules)} production points and adds {BuildRules.CreditsPerItem} credits to your treasury (queue unitType \"credits\")");
    }

    /// <summary>Writes the advice on how many credits to queue.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the credits count.</para>
    /// <para>When to use: Called when the production submit text is written.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that give the loaded map's costs.</param>
    public static string CreditsCountGuidance(RuleTextGates gates) => CreditsCountGuidance(gates.Rules);

    /// <summary>Teaches a seat what a credits row adds, from a map's rules alone.</summary>
    /// <remarks>
    /// <para>Purpose: A credits item keeps the map's unadjusted infantry price on purpose, so no match option changes this text.</para>
    /// <para>When to use: By the coaching text, which holds no match settings.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The rules of the loaded map.</param>
    public static string CreditsCountGuidance(MapRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        int cost = CreditsItemCost(rules);
        GameLog.Trace("Writing the credits count guidance, cost {0}", cost);
        return string.Create(CultureInfo.InvariantCulture, $"A credits row adds {BuildRules.CreditsPerItem} credits for each {cost} production points it spends, and it stops when its count runs out. For steady income, give it a larger count, unless the {SectionHeadings.Mercenaries} section says your credits are more than you need. A city makes one production point per city cell each turn, so a count of 10 in a city with {cost} city cells lasts about 10 turns.");
    }

    /// <summary>Writes the rule about where a seat may build.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that queues pause away from home.</para>
    /// <para>When to use: Called when the production rules are written.</para>
    /// <para>Expected outcome: Two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string Buildability()
    {
        GameLog.Trace("Writing the buildability rule");
        return "You can build only in your home region and in cells that hold one of your units or fortifications at the end of the turn.\n\n" +
            "Elsewhere a queue pauses, and its points are lost at the end of each turn until you end a turn with a unit there or raise a mercenary there.";
    }

    /// <summary>Writes the full mercenary rules.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches hiring, upkeep, desertion and firing to a seat that can hire.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: Five paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match, which set the prices.</param>
    public static string Full(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        GameLog.Trace("Writing the full mercenary rules");
        return string.Join(
            "\n\n",
            $"Credits hire mercenaries. Raise new units in an explored cell outside other sides' home regions that holds no units but yours and no fortifications but yours, up to {(StrengthPrices.RaiseCapacityMultiplier(settings) == 2 ? "twice" : "three times")} the cell's production in unit cost each turn, or rehire a Neutral unit you can see.",
            "Hired units arrive at the end of the turn and take orders the next turn. A raise costs one turn of upkeep and a rehire costs two. That fee is taken when the order is placed, returned when the order is removed, and returned for any count the end of the turn does not fill.",
            $"After that each mercenary costs its upkeep every turn: {UpkeepList(settings)} credits per turn. The Advanced figure applies when tech bonuses are on. Credits produced this turn arrive before upkeep is paid. If your treasury cannot pay, random mercenaries desert to Neutral. A rehired unit that shares its cell with other sides' units, Neutral included, fights them at the next resolution, and so does a deserter that shares a cell with your units. Mercenaries do not count toward unit caps.",
            "To fire a mercenary, add a dismiss_mercenary row to productionOrders. It turns Neutral at once, in its cell, with a defend order. Its upkeep stops, and any order you gave it this turn is dropped. You cannot fire a mercenary aboard a ship, or a ship with units aboard. While you can see a fired unit, you can rehire it for two turns of its upkeep.",
            "A fired unit left alone in a cell takes the cell for Neutral at the end of the turn unless the cell is fortified. One that shares a cell with your units fights them at the next resolution. Neutral-held home hexes count toward your knockout, and a city Neutral takes no longer counts as yours. A fire that would knock you out is refused. When a Firing Risk table appears under Mercenaries in your briefing, it names the home hexes where firing is dangerous.");
    }

    /// <summary>Writes the upkeep paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches upkeep to a seat that holds mercenaries but cannot hire.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match, which set the prices.</param>
    public static string UpkeepOnly(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        GameLog.Trace("Writing the mercenary upkeep rule");
        return $"Your mercenaries cost upkeep every turn: {UpkeepList(settings)} credits per turn. The Advanced figure applies when tech bonuses are on. Credits produced this turn arrive before upkeep is paid. If your treasury cannot pay, random mercenaries desert to Neutral. A deserter that shares a cell with your units fights them at the next resolution.";
    }

    /// <summary>Writes the line about the treasury and its upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the funds part of the mercenary briefing.</para>
    /// <para>When to use: Called by the mercenary briefing.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="credits">The credits in the treasury.</param>
    /// <param name="upkeepPerTurn">The upkeep owed each turn.</param>
    /// <param name="mercenaryCount">The mercenaries held.</param>
    /// <param name="pendingHireFees">The fees of hire orders already taken from the treasury.</param>
    public static string FundsLine(int credits, int upkeepPerTurn, int mercenaryCount, int pendingHireFees)
    {
        GameLog.Trace("Writing the funds line for {0} mercenaries", mercenaryCount);
        string word = Counted.Word(mercenaryCount, "mercenary", "mercenaries");
        return string.Create(CultureInfo.InvariantCulture, $"Treasury: {credits} credits. Mercenary upkeep: {upkeepPerTurn} credits per turn for {mercenaryCount} {word}. Hire orders already taken from the treasury this turn: {pendingHireFees} credits.");
    }
}
