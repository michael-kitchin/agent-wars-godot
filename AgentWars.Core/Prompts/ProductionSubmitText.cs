using AgentWars.Core.Logging;
using AgentWars.Core.Production;

namespace AgentWars.Core.Prompts;

/// <summary>The clause of the answer format that teaches production orders.</summary>
/// <remarks>
/// <para>Purpose: Gives the exact forms of a set_build_queue row and the cap advice.</para>
/// <para>When to use: Read by the answer format.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionSubmitText
{
    /// <summary>The item types a queue accepts, in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the allowed unitType values.</para>
    /// <para>When to use: Read by the clause and the answer schema.</para>
    /// <para>Expected outcome: Seven names joined by a bar when quoted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string[] QueueItemTypes = ["infantry", "armor", "naval", "air", "missile", "fortification", "credits"];

    /// <summary>The condition under which a commander must queue something.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander when production orders are required.</para>
    /// <para>When to use: Part of the clause.</para>
    /// <para>Expected outcome: A phrase that starts with <c>when</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string RequirementBase = "when at least one controlled hex has availableUnitTypes and an empty queue, or a queue blocked at cap while another type can still be built";

    /// <summary>Writes the production clause.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the required form of a production order.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: Three paragraphs, or an empty string when production is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="productionEnabled">Whether the production tools are listed</param>
    public static string Clause(bool productionEnabled)
    {
        GameLog.Trace("Writing the production submit clause, enabled {0}", productionEnabled);
        if (!productionEnabled)
        {
            return string.Empty;
        }

        const string capBreak = ". A hex whose available types";
        string guidance = ProductionCaps.QueueGuidance;
        int capAt = guidance.IndexOf(capBreak, StringComparison.Ordinal);
        string first = capAt < 0 ? guidance : guidance[..(capAt + 1)];
        string second = capAt < 0 ? string.Empty : guidance[(capAt + 2)..];
        string tail = $"Each set_build_queue item fully replaces the chosen hex queue with one unit type/count. {MercenaryRuleText.EnvelopeRowsSentence}";
        string replacement = second.Length > 0 ? $"{second} {tail}" : tail;
        string types = string.Join('|', QueueItemTypes);
        return string.Join(
            "\n\n",
            $"\"productionOrders\" entries MUST include \"action\" on every item. Required forms: {{\"action\":\"set_build_queue\",\"hex\":\"<two-char code>\",\"unitType\":\"{types}\",\"count\":1..99}}. Any productionOrders item missing \"action\" or required fields is dropped. {RequirementBase}, include at least one set_build_queue this turn. Always send \"productionOrders\", as [] only when no queue should change.",
            first,
            replacement);
    }
}
