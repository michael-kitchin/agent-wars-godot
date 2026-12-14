using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Reads the <c>productionOrders</c> list.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>normalizeProductionOrders</c>: a build queue, a mercenary raise, a rehire or a dismissal, each with the reason it is refused. The reasons name the row by its place in the list.</para>
/// <para>When to use: By <see cref="ReplyReader"/>, when the production group is on.</para>
/// <para>Expected outcome: The rows and the reasons in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplyProductionRows
{
    /// <summary>Reads the list.</summary>
    /// <remarks>
    /// <para>Purpose: A missing or null field is nothing. A field that is not a list is one reason.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The rows that can be applied, and the reasons for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field as written.</param>
    /// <param name="context">The match facts.</param>
    public static (ImmutableArray<ProductionEntry> Rows, ImmutableArray<string> Drops) Read(JsonNode? raw, ReplyContext context)
    {
        if (raw is null)
        {
            return ([], []);
        }

        if (raw is not JsonArray array)
        {
            return ([], ["productionOrders must be an array when present."]);
        }

        ImmutableArray<ProductionEntry>.Builder rows = ImmutableArray.CreateBuilder<ProductionEntry>();
        ImmutableArray<string>.Builder drops = ImmutableArray.CreateBuilder<string>();
        for (int index = 0; index < array.Count; index++)
        {
            string prefix = $"productionOrders[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (array[index] is not JsonObject row)
            {
                drops.Add($"{prefix}: entry must be an object.");
            }
            else if (ReadRow(row, prefix, context, out ProductionEntry? entry, out string? reason))
            {
                rows.Add(entry!);
            }
            else
            {
                drops.Add(reason!);
            }
        }

        return (rows.ToImmutable(), drops.ToImmutable());
    }

    /// <summary>Reads one object of the <c>productionOrders</c> list.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the row by its action. A mercenary rehire or dismissal needs only a unit ID, and a build queue or a mercenary raise also needs a hex that exists on this map.</para>
    /// <para>When to use: For each row of the list that is an object.</para>
    /// <para>Expected outcome: True with the entry, or false with the reason the row is dropped. The reason starts with the row's place in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="prefix">The row's place in the list, such as <c>productionOrders[2]</c>, which starts every reason.</param>
    /// <param name="context">The match facts, which resolve the hex code.</param>
    /// <param name="entry">The entry that was read, or null when the row is dropped.</param>
    /// <param name="reason">Why the row is dropped, or null when it is kept.</param>
    private static bool ReadRow(JsonObject row, string prefix, ReplyContext context, out ProductionEntry? entry, out string? reason)
    {
        entry = null;
        reason = null;
        string? action = JsValues.Text(row["action"]);
        if (action is "rehire_mercenary" or "dismiss_mercenary")
        {
            string unit = JsValues.Trimmed(row["unitId"]);
            if (unit.Length == 0)
            {
                reason = $"{prefix}: {action} requires unitId.";
                return false;
            }

            entry = action == "rehire_mercenary" ? new ProductionEntry.Rehire(unit) : new ProductionEntry.Dismiss(unit);
            return true;
        }

        if (action is not ("set_build_queue" or "raise_mercenaries"))
        {
            reason = $"{prefix}: unknown action.";
            return false;
        }

        string? hexText = JsValues.Text(row["hex"]);
        if (hexText is null || !Briefings.MapCodes.HasCodeShape(hexText))
        {
            reason = $"{prefix}: hex must be a 2-character briefing code.";
            return false;
        }

        if (context.Codes.TryCell(hexText) is not { } hex)
        {
            reason = $"{prefix}: unknown hex code for active context.";
            return false;
        }

        return action == "raise_mercenaries" ? Raise(row, prefix, hex, out entry, out reason) : Build(row, prefix, hex, out entry, out reason);
    }

    /// <summary>Reads the rest of a <c>raise_mercenaries</c> row once its hex is known.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the unit type is one that can be hired and that the count is a whole number in the allowed range.</para>
    /// <para>When to use: By <c>ReadRow</c>, after the hex of the row resolved.</para>
    /// <para>Expected outcome: True with a mercenary raise entry, or false with the reason the row is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="prefix">The row's place in the list, which starts every reason.</param>
    /// <param name="hex">The hex the mercenaries are raised on.</param>
    /// <param name="entry">The entry that was read, or null when the row is dropped.</param>
    /// <param name="reason">Why the row is dropped, or null when it is kept.</param>
    private static bool Raise(JsonObject row, string prefix, Geometry.HexCell hex, out ProductionEntry? entry, out string? reason)
    {
        entry = null;
        UnitType? type = Enum.GetValues<UnitType>().Cast<UnitType?>().FirstOrDefault(candidate => candidate is { } found && MercenaryPrices.IsHireable(found) && string.Equals(StoredText.Of(found), JsValues.Text(row["unitType"]), StringComparison.Ordinal));
        if (type is not { } kind)
        {
            reason = $"{prefix}: raise_mercenaries requires unitType.";
            return false;
        }

        if (Count(row["count"]) is not { } count)
        {
            reason = $"{prefix}: raise_mercenaries count must be an integer from {MercenaryPrices.MinCount.ToString(CultureInfo.InvariantCulture)} to {MercenaryPrices.MaxCount.ToString(CultureInfo.InvariantCulture)}.";
            return false;
        }

        entry = new ProductionEntry.RaiseMercenaries(hex, kind, count);
        reason = null;
        return true;
    }

    /// <summary>Reads the rest of a <c>set_build_queue</c> row once its hex is known.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the unit type names an item that can be queued and that the count is a whole number in the allowed range.</para>
    /// <para>When to use: By <c>ReadRow</c>, after the hex of the row resolved.</para>
    /// <para>Expected outcome: True with a build order entry that keeps the item as written, or false with the reason the row is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="prefix">The row's place in the list, which starts every reason.</param>
    /// <param name="hex">The hex that builds the item.</param>
    /// <param name="entry">The entry that was read, or null when the row is dropped.</param>
    /// <param name="reason">Why the row is dropped, or null when it is kept.</param>
    private static bool Build(JsonObject row, string prefix, Geometry.HexCell hex, out ProductionEntry? entry, out string? reason)
    {
        entry = null;
        string? item = JsValues.Text(row["unitType"]);
        if (item is null || !Enum.GetValues<QueueItem>().Any(candidate => string.Equals(StoredText.Of(candidate), item, StringComparison.Ordinal)))
        {
            reason = $"{prefix}: set_build_queue requires unitType.";
            return false;
        }

        if (Count(row["count"]) is not { } count)
        {
            reason = $"{prefix}: set_build_queue count must be an integer from {MercenaryPrices.MinCount.ToString(CultureInfo.InvariantCulture)} to {MercenaryPrices.MaxCount.ToString(CultureInfo.InvariantCulture)}.";
            return false;
        }

        entry = new ProductionEntry.BuildOrder(hex, item, count);
        reason = null;
        return true;
    }

    /// <summary>Reads the <c>count</c> field of a production row.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the build and raise rows, which allow the same counts.</para>
    /// <para>When to use: When a row needs a count.</para>
    /// <para>Expected outcome: The count when the field is a number with no fraction between the minimum and the maximum count of a mercenary order, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The field as written.</param>
    private static int? Count(JsonNode? node) =>
        JsValues.Number(node) is { } number && Math.Floor(number) == number && number >= MercenaryPrices.MinCount && number <= MercenaryPrices.MaxCount ? (int)number : null;
}
