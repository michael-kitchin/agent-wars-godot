using System.Text.Json.Nodes;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Production;

/// <summary>One controlled hex that can build but is not building.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>IdleProductionHex</c>: the hex's code, whether its queue is empty or blocked at a cap, and what it could build.</para>
/// <para>When to use: Built by <see cref="ProductionAttention.FindIdle"/> and written into an attention bullet.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HexText">The hex code, or the text <c>[unknown]</c>.</param>
/// <param name="Blocked">True when the queue holds an item that is at its cap, false when the queue is empty.</param>
/// <param name="BuildableTypes">The item names the hex could queue now.</param>
public sealed record IdleProductionHex(string HexText, bool Blocked, IReadOnlyList<string> BuildableTypes);

/// <summary>Finds idle production hexes and writes the attention bullet for them.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>productionAttention.ts</c>. A hex with something to build and nothing building is a wasted turn.</para>
/// <para>When to use: Once for each briefing, over the rows of query_production.</para>
/// <para>Expected outcome: The idle hexes and one bullet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionAttention
{
    /// <summary>The hexes named in the bullet.</summary>
    public const int ListedHexes = 60;

    /// <summary>The queue item name of credits.</summary>
    public const string Credits = "credits";

    /// <summary>The queue item name of a fortification.</summary>
    public const string Fortification = "fortification";

    /// <summary>The queue item names that are unit types.</summary>
    /// <remarks>
    /// <para>Purpose: Tells unit types apart from fortifications and credits in the names that query_production returns.</para>
    /// <para>When to use: By <see cref="IsUnitType"/> only.</para>
    /// <para>Expected outcome: A set of the five unit type names, compared by ordinal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> UnitTypes = new(StringComparer.Ordinal) { "infantry", "armor", "naval", "air", "missile" };

    /// <summary>Reports whether an item name is a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isBuildUnitType</c>.</para>
    /// <para>When to use: By the production sections.</para>
    /// <para>Expected outcome: True for infantry, armor, naval, air and missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item name.</param>
    public static bool IsUnitType(string item) => UnitTypes.Contains(item);

    /// <summary>Reports whether an item name can be queued.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isBuildQueueItemType</c>: the unit types, fortifications and credits.</para>
    /// <para>When to use: By the production sections.</para>
    /// <para>Expected outcome: True for a queueable item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item name.</param>
    public static bool IsQueueItem(string item) => IsUnitType(item) || item is Fortification or Credits;

    /// <summary>Picks the entry that builds next.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>selectNextQueueEntry</c>: the lowest queue index, then the lowest entry ID.</para>
    /// <para>When to use: By the production sections.</para>
    /// <para>Expected outcome: The entry, or null for an empty queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The queue's entries.</param>
    public static JsonObject? NextEntry(IReadOnlyList<JsonObject> entries) =>
        entries.OrderBy(entry => JsonFields.Number(entry, "queueIndex")).ThenBy(entry => JsonFields.Number(entry, "entryId")).FirstOrDefault();

    /// <summary>Finds the hexes that can build but are not building.</summary>
    /// <remarks>
    /// <para>Purpose: A hex counts when it could queue something not at a cap and its next entry is missing or at a cap. Fortifications count only in an exposed city.</para>
    /// <para>When to use: By the production briefing.</para>
    /// <para>Expected outcome: The idle hexes in the order of the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The controlled hex rows of query_production.</param>
    /// <param name="maxed">The unit types at their cap.</param>
    /// <param name="isExposed">Tells whether a row's hex is an exposed city.</param>
    public static IReadOnlyList<IdleProductionHex> FindIdle(IReadOnlyList<JsonObject> rows, IReadOnlySet<string> maxed, Func<JsonObject, bool> isExposed)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(maxed);
        ArgumentNullException.ThrowIfNull(isExposed);
        List<IdleProductionHex> idle = [];
        foreach (JsonObject row in rows)
        {
            IReadOnlyList<string> available = JsonFields.Texts(row, "availableUnitTypes");
            string[] extras = [.. available.Where(item => IsQueueItem(item) && !IsUnitType(item))];
            string[] buildable =
            [
                .. available.Where(item => IsUnitType(item) && !maxed.Contains(item)),
                .. extras.Where(item => item == Credits),
                .. extras.Where(item => item == Fortification && isExposed(row)),
                .. extras.Where(item => item != Credits && item != Fortification),
            ];
            if (buildable.Length == 0)
            {
                continue;
            }

            JsonObject? next = NextEntry(JsonFields.Objects(row, "entries"));
            if (next is not null && !maxed.Contains(JsonFields.Text(next, "unitType") ?? string.Empty))
            {
                continue;
            }

            idle.Add(new IdleProductionHex(JsonFields.Text(row, "hexCode") ?? "[unknown]", next is not null, buildable));
        }

        return idle;
    }

    /// <summary>Writes the attention bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatProductionAttentionBullet</c>: the first 60 hexes grouped by state and buildable types.</para>
    /// <para>When to use: By the briefing, to add a bullet to the attention flags.</para>
    /// <para>Expected outcome: The bullet without its dash, or null when no hex is idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="idle">The idle hexes.</param>
    public static string? Bullet(IReadOnlyList<IdleProductionHex> idle)
    {
        ArgumentNullException.ThrowIfNull(idle);
        if (idle.Count == 0)
        {
            return null;
        }

        string noun = Counted.Word(idle.Count, "hex", "hexes");
        string verb = Counted.Word(idle.Count, "is", "are");
        List<IdleProductionHex> listed = [.. idle.Take(ListedHexes)];
        List<(bool Blocked, IReadOnlyList<string> Types, List<string> Hexes)> groups = [];
        Dictionary<string, int> seen = new(StringComparer.Ordinal);
        foreach (IdleProductionHex hex in listed)
        {
            string key = $"{(hex.Blocked ? "blocked" : "empty")}|{string.Join(',', hex.BuildableTypes.Order(StringComparer.Ordinal))}";
            if (seen.TryGetValue(key, out int at))
            {
                groups[at].Hexes.Add(hex.HexText);
            }
            else
            {
                seen[key] = groups.Count;
                groups.Add((hex.Blocked, hex.BuildableTypes, [hex.HexText]));
            }
        }

        string text = string.Join("; ", groups.Select(group => $"{(group.Blocked ? "blocked at cap" : "empty queue")}, can build {string.Join(", ", group.Types)}: {string.Join(", ", group.Hexes)}"));
        int extra = idle.Count - listed.Count;
        string more = extra > 0 ? $"; {extra} more not listed (query_production lists every hex)" : string.Empty;
        string closing = extra > 0 ? "Add a set_build_queue row to productionOrders for each listed hex." : "Add a set_build_queue row to productionOrders for each.";
        return $"Production: {idle.Count} controlled {noun} can build but {verb} not building — {text}{more}. {closing}";
    }

    /// <summary>Adds a bullet to the attention flags.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>appendProductionAttentionBullet</c>. The word None. is replaced, and any other text gets a new line.</para>
    /// <para>When to use: By the briefing, for each added bullet.</para>
    /// <para>Expected outcome: The new flags text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The flags so far.</param>
    /// <param name="bullet">The bullet without its dash, or null for none.</param>
    public static string Append(string flags, string? bullet) => bullet is null ? flags : flags == "None." ? $"- {bullet}" : $"{flags}\n- {bullet}";
}
