using AgentWars.Core.Mercenaries;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Build;

/// <summary>The words of the hire panel.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>mercenaryRules.ts</c> and <c>hireTooltipText.ts</c>: titles, tips, and the compact price spellings.</para>
/// <para>When to use: By <see cref="HirePanelModel"/> and the panel.</para>
/// <para>Expected outcome: Constant texts and pure formatters.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireTexts
{
    /// <summary>The label of the hire button and the tab.</summary>
    public const string Hire = "Hire";

    /// <summary>The title of the section of Neutral units.</summary>
    public const string RehireTitle = "Neutral Units";

    /// <summary>The title of the section of pending orders.</summary>
    public const string QueueTitle = "Hire Queue";

    /// <summary>The label of the capacity line.</summary>
    public const string CapacityLabel = "Production (Hire)";

    /// <summary>The note when the panel cannot be loaded.</summary>
    public const string ViewFailed = "Hiring information could not be loaded.";

    /// <summary>The tip of the marker of a hex that only hires.</summary>
    public const string MarkerTip = "Hire Units";

    /// <summary>The tip of the marker of a hex that builds and hires.</summary>
    public const string BuildAndHireTip = "Build/Hire Units";

    /// <summary>The tip of the type list.</summary>
    public const string TypeTip = "Choose the unit type this order raises.";

    /// <summary>The tip of the count field.</summary>
    public const string CountTip = "How many of that type to raise, from 1 to 99.";

    /// <summary>The tip of the hire button.</summary>
    public const string SubmitTip = "Place this hire order. It is charged at the end of the turn if it can be filled.";

    /// <summary>The tip of an order's remove button.</summary>
    public const string RemoveTip = "Remove this hire order.";

    /// <summary>Writes the price of one hired unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCompactHireCost</c>: the one-time extra, then the upkeep.</para>
    /// <para>When to use: For a rehire line, and inside <see cref="RaiseCost"/>.</para>
    /// <para>Expected outcome: "¤3/turn", or "¤3 + ¤3/turn" when the fee exceeds the upkeep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fee">The one-time fee.</param>
    /// <param name="upkeep">The credits each turn.</param>
    public static string HireCost(int fee, int upkeep)
    {
        string perTurn = $"{BuildPopupTexts.CreditsSign}{upkeep}/turn";
        int extra = fee - upkeep;
        return extra > 0 ? $"{BuildPopupTexts.CreditsSign}{extra} + {perTurn}" : perTurn;
    }

    /// <summary>Writes the price of one raised unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCompactRaiseCost</c>: production, then the hire price.</para>
    /// <para>When to use: In the type list and in an order's line.</para>
    /// <para>Expected outcome: "⚒20 + ¤3/turn".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unitCost">The production cost.</param>
    /// <param name="fee">The one-time fee.</param>
    /// <param name="upkeep">The credits each turn.</param>
    public static string RaiseCost(int unitCost, int fee, int upkeep) => $"{BuildPopupTexts.ProductionSign}{unitCost} + {HireCost(fee, upkeep)}";

    /// <summary>Writes a unit type with a capital.</summary>
    /// <remarks>
    /// <para>Purpose: The reference capitalizes the type's word.</para>
    /// <para>When to use: In every line.</para>
    /// <para>Expected outcome: "Infantry", "Armor", "Naval" or "Air".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    public static string TypeName(UnitType type)
    {
        string word = type.ToString();
        return string.Concat(word[..1].ToUpperInvariant(), word[1..].ToLowerInvariant());
    }

    /// <summary>Writes the line of a Neutral unit offered for rehire.</summary>
    /// <remarks>
    /// <para>Purpose: The unit's name and its price, as <c>formatHireOrderLabel</c> writes a rehire.</para>
    /// <para>When to use: In the section of Neutral units and in a pending rehire.</para>
    /// <para>Expected outcome: "1st Infantry (¤6 + ¤3/turn)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The unit's name.</param>
    /// <param name="fee">The one-time fee, which is twice the upkeep.</param>
    public static string RehireLine(string name, int fee) => $"{name} ({HireCost(fee, fee / 2)})";

    /// <summary>Writes the line of a pending raise.</summary>
    /// <remarks>
    /// <para>Purpose: The count, the type and the price of one unit.</para>
    /// <para>When to use: In the section of pending orders.</para>
    /// <para>Expected outcome: "2 Infantry (⚒20 + ¤3/turn)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order.</param>
    /// <param name="unitCost">The production cost of one unit.</param>
    /// <param name="fee">The fee of the whole order.</param>
    public static string RaiseLine(HireOrder order, int unitCost, int fee)
    {
        ArgumentNullException.ThrowIfNull(order);
        int each = fee / Math.Max(1, order.Count);
        return $"{order.Count} {TypeName(order.Type)} ({RaiseCost(unitCost, each, each)})";
    }
}
