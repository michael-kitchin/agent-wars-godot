using System.Globalization;
using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>The words of the build popup.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildQueueItemLabels.ts</c>, <c>queueItemTooltipText.ts</c>, <c>popupControlTooltipText.ts</c>, the build sentences of <c>controlTooltipText.ts</c>, <c>economySymbols.ts</c> and the count sanitizer of <c>buildQueuePopupFormatting.ts</c>, so the popup, its multi-hex form and the hire panel share one spelling.</para>
/// <para>When to use: Whenever a build or hire control needs a label, a tip, a production amount or a credit amount.</para>
/// <para>Expected outcome: The reference's sentences, unchanged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildPopupTexts
{
    /// <summary>The mark of production points, with the text variation selector so it takes the text colour.</summary>
    public const string ProductionSign = "⚒︎";

    /// <summary>The mark of credits.</summary>
    public const string CreditsSign = "¤";

    /// <summary>The tip of the control that closes a build or hire popup.</summary>
    public const string Close = "Close this popup.";

    /// <summary>The tip of the control that removes a row of one hex's queue.</summary>
    public const string RemoveRow = "Remove this row from the queue.";

    /// <summary>The tip of the control that adds a row.</summary>
    public const string AddRow = "Add a queue row. It starts as the first unit type this hex can build.";

    /// <summary>The tip of a row's type list.</summary>
    public const string TypeList = "Change what this row builds. Only types this hex can produce are listed, and a change the game rejects is restored.";

    /// <summary>The tip of a row's count field.</summary>
    public const string CountField = "Enter how many to build, from 1 to 99, digits only. Other values are corrected, and a count the game rejects is restored.";

    /// <summary>The tip of the control that removes a row on every selected hex.</summary>
    public const string RemoveMultiRow = "Remove this row on every selected hex.";

    /// <summary>The tip of the control that adds a row to every selected hex.</summary>
    public const string AddMultiRow = "Add a row and copy it onto every selected hex. A hex that cannot build that type skips the row.";

    /// <summary>The tip of a type list of the multi-hex popup.</summary>
    public const string MultiTypeList = "Change the unit type for this row on every selected hex. A hex that cannot build the type skips it.";

    /// <summary>The tip of a count field of the multi-hex popup.</summary>
    public const string MultiCountField = "Set how many to build on each selected hex, from 1 to 99, digits only. Other values are corrected, and a count the game rejects is restored.";

    /// <summary>The tip of the Keep building box of the multi-hex popup.</summary>
    public const string MultiKeepBuilding = "After each selected hex finishes its queue, keep building that hex's last unit type. You can change this only when every selected hex can, and it is checked only when every selected hex is already set to keep building. " + KeepNote;

    /// <summary>The tip of the Build tab.</summary>
    public const string BuildTab = "Show the build queue for this hex.";

    /// <summary>The tip of the Hire tab.</summary>
    public const string HireTab = "Show hiring for this hex.";

    /// <summary>The sentence that both Keep building tips end with.</summary>
    public const string KeepNote = "A fortification row keeps fortifying city cells until every one is fortified, then the queue pauses.";

    /// <summary>The label of the Keep building box.</summary>
    public const string KeepLabel = "Keep building";

    /// <summary>The title of the queue.</summary>
    public const string QueueTitle = "Build Queue";

    /// <summary>The tip of the Keep building box of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Says the last row repeats once the queue is spent.</para>
    /// <para>When to use: On the single-hex popup's box.</para>
    /// <para>Expected outcome: The sentence with <see cref="KeepNote"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string KeepBuilding => "Repeat this queue's last row every turn once the queue is spent. " + KeepNote;

    /// <summary>The label of an item in a type list.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatBuildQueueItemLabel</c>.</para>
    /// <para>When to use: For each option and for the pending rows.</para>
    /// <para>Expected outcome: Fortification, Credits, or the unit type with a capital.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    public static string ItemLabel(QueueItem item)
    {
        string name = BuildRules.ItemName(item);
        return string.Concat(name[..1].ToUpperInvariant(), name.AsSpan(1));
    }

    /// <summary>The sentence of one queue item.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>queueItemTooltipText</c>: the closed list describes the chosen item.</para>
    /// <para>When to use: When a row's type list is built or changes.</para>
    /// <para>Expected outcome: One sentence for each item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    public static string ItemTip(QueueItem item) => item switch
    {
        QueueItem.Infantry => "The cheapest unit. It cannot shoot on the world map, and it can shoot in a battle.",
        QueueItem.Armor => "Costs more than infantry, shoots one hex on the world map, and cannot enter mountains, wetlands, or arctic.",
        QueueItem.Naval => "Needs a seaport, shoots two hexes on the world map, and can carry land units.",
        QueueItem.Air => "Strikes from an airport and does not march. A hex needs an airport to build it.",
        QueueItem.Missile => "Launches once on the world map and is then gone. It cannot fire in a battle.",
        QueueItem.Fortification => "Protects one city cell. It is not a unit, and a hit removes it before a unit.",
        QueueItem.Credits => "Adds 20 credits to the treasury. It is not a unit and does not count toward a unit cap.",
        _ => throw new ArgumentOutOfRangeException(nameof(item), item, "Not a queue item."),
    };

    /// <summary>Writes a production amount.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatProductionCapacityAmount</c>, with the thousands separators of the reference.</para>
    /// <para>When to use: For any amount of production points.</para>
    /// <para>Expected outcome: The mark and the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="amount">The points.</param>
    public static string Production(int amount) => ProductionSign + amount.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Writes a credit amount.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCreditsAmount</c>.</para>
    /// <para>When to use: For any amount of credits.</para>
    /// <para>Expected outcome: The mark and the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="amount">The credits.</param>
    public static string Credits(int amount) => CreditsSign + amount.ToString(CultureInfo.InvariantCulture);

    /// <summary>Joins parts with a serial comma.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>joinWithSerialComma</c>.</para>
    /// <para>When to use: For the pause note.</para>
    /// <para>Expected outcome: A, A and B, or A, B, and C.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The parts.</param>
    public static string JoinList(IEnumerable<string> parts)
    {
        string[] list = [.. parts];
        return list.Length <= 1 ? string.Concat(list) : list.Length == 2 ? $"{list[0]} and {list[1]}" : $"{string.Join(", ", list[..^1])}, and {list[^1]}";
    }

    /// <summary>Corrects the text of a count field.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sanitizeBuildCountInputText</c>: digits only, two at most, from 1 to 99.</para>
    /// <para>When to use: Before a count is shown or sent.</para>
    /// <para>Expected outcome: A number from 1 to 99 as text. Empty or no digits becomes 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">What the field holds.</param>
    public static string SanitizeCount(string? raw)
    {
        string digits = new([.. (raw ?? string.Empty).Where(char.IsAsciiDigit)]);
        if (digits.Length > 2)
        {
            digits = digits[..2];
        }

        if (digits.Length == 0 || !int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) || parsed <= 0)
        {
            return "1";
        }

        return Math.Min(parsed, BuildRules.MaxEntryCount).ToString(CultureInfo.InvariantCulture);
    }
}
