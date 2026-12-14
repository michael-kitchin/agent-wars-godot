using System.Text.Json.Nodes;
using AgentWars.Core.Production;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Briefings.Production;

/// <summary>One controlled hex whose queue is paused.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PausedProductionHex</c>.</para>
/// <para>When to use: Built by <see cref="PausedProduction.Find"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HexText">The hex code, or null when the row has none.</param>
/// <param name="Reasons">The reasons the queue is paused.</param>
public sealed record PausedProductionHex(string? HexText, IReadOnlyList<QueuePauseReason> Reasons);

/// <summary>Writes the Paused Queues part of the production section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>pausedProductionAttention.ts</c> and the line grouping of <c>queuePauseReasons.ts</c>.</para>
/// <para>When to use: Once for each briefing, over the rows of query_production.</para>
/// <para>Expected outcome: The paused hexes, their paragraphs and a pointer for the attention flags.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PausedProduction
{
    /// <summary>The sentence that says a paused queue loses its points.</summary>
    public const string PointsLost = "A paused queue loses its production points at the end of each turn.";

    /// <summary>The remedy for a queue that waits for an occupier.</summary>
    public static readonly string OccupationRemedy = $"To clear \"{QueuePauseText.Of(QueuePauseReason.Occupation)}\", end a turn with one of your units in the cell, or raise a mercenary there (Raise Options shows yes under Resumes building).";

    /// <summary>The remedy for a queue of fortifications with no cell left.</summary>
    public static readonly string FortificationRemedy = $"To clear \"{QueuePauseText.Of(QueuePauseReason.AllCellsFortified)}\", replace that cell's queue with set_build_queue.";

    /// <summary>The pause reasons that this part of the briefing knows, in the order it names them.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the order of the reasons on a line and gives each reason an index for grouping hexes that share the same reasons.</para>
    /// <para>When to use: By <c>ReasonOf</c> to read the reason texts of a row, and by the line writer to order and group the reasons.</para>
    /// <para>Expected outcome: Occupation, all cells fortified and unit cap, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly QueuePauseReason[] Order = [QueuePauseReason.Occupation, QueuePauseReason.AllCellsFortified, QueuePauseReason.UnitCap];

    /// <summary>Finds the hexes with a queue that waits for an occupier or has no cell to fortify.</summary>
    /// <remarks>
    /// <para>Purpose: A unit cap alone does not count as a paused hex here.</para>
    /// <para>When to use: By the production briefing.</para>
    /// <para>Expected outcome: The paused hexes in the order of the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The controlled hex rows of query_production.</param>
    public static IReadOnlyList<PausedProductionHex> Find(IReadOnlyList<JsonObject> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        List<PausedProductionHex> paused = [];
        foreach (JsonObject row in rows)
        {
            QueuePauseReason[] reasons = [.. JsonFields.Texts(row, "pausedReasons").Select(ReasonOf).OfType<QueuePauseReason>()];
            if (reasons.Contains(QueuePauseReason.Occupation) || reasons.Contains(QueuePauseReason.AllCellsFortified))
            {
                paused.Add(new PausedProductionHex(JsonFields.Text(row, "hexCode"), reasons));
            }
        }

        return paused;
    }

    /// <summary>Writes the paragraphs under the Paused Queues heading.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatPausedQueuesSection</c>: one line for each group of hexes that share their reasons, the loss of points and the remedies that apply.</para>
    /// <para>When to use: By the production briefing.</para>
    /// <para>Expected outcome: The paragraphs joined by blank lines, or null when no hex is paused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="paused">The paused hexes.</param>
    public static string? Section(IReadOnlyList<PausedProductionHex> paused)
    {
        ArgumentNullException.ThrowIfNull(paused);
        if (paused.Count == 0)
        {
            return null;
        }

        List<string> paragraphs = [.. Lines(paused), PointsLost];
        if (paused.Any(hex => hex.Reasons.Contains(QueuePauseReason.Occupation)))
        {
            paragraphs.Add(OccupationRemedy);
        }

        if (paused.Any(hex => hex.Reasons.Contains(QueuePauseReason.AllCellsFortified)))
        {
            paragraphs.Add(FortificationRemedy);
        }

        return string.Join("\n\n", paragraphs);
    }

    /// <summary>Writes the attention pointer to the Paused Queues part.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatPausedProductionPointer</c>.</para>
    /// <para>When to use: By the briefing, as an attention bullet.</para>
    /// <para>Expected outcome: The sentence, or null when no hex is paused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="paused">The paused hexes.</param>
    public static string? SeeAlso(IReadOnlyList<PausedProductionHex> paused) =>
        paused.Count == 0 ? null : $"Paused queues: see {SectionHeadings.PausedQueues} under {SectionHeadings.ProductionStatus}.";

    /// <summary>Finds the reason that a text names.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>queuePauseReasonForText</c>.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: The reason, or null for an unknown text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The reason text.</param>
    private static QueuePauseReason? ReasonOf(string text) => Order.Cast<QueuePauseReason?>().FirstOrDefault(reason => QueuePauseText.Of(reason!.Value) == text.Trim());

    /// <summary>Writes one line for each group of hexes with the same reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatQueuePausedLines</c>. Groups sort by the text of their reason indexes.</para>
    /// <para>When to use: By <see cref="Section"/>.</para>
    /// <para>Expected outcome: The lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="paused">The paused hexes.</param>
    private static IEnumerable<string> Lines(IReadOnlyList<PausedProductionHex> paused)
    {
        Dictionary<string, (QueuePauseReason[] Reasons, List<string?> Codes)> groups = new(StringComparer.Ordinal);
        foreach (PausedProductionHex hex in paused)
        {
            QueuePauseReason[] reasons = [.. Order.Where(hex.Reasons.Contains)];
            if (reasons.Length == 0)
            {
                continue;
            }

            string key = string.Join(',', reasons.Select(reason => Array.IndexOf(Order, reason)));
            if (!groups.TryGetValue(key, out var group))
            {
                group = (reasons, []);
                groups[key] = group;
            }

            group.Codes.Add(hex.HexText);
        }

        return groups.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{(pair.Value.Codes.Count == 1 ? "Queue" : "Queues")} paused at {HexList(pair.Value.Codes)}: {Join(pair.Value.Reasons.Select(QueuePauseText.Of))}.");
    }

    /// <summary>Writes a list of hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTurnReportHexList</c>: the distinct codes in code unit order, then the words for an unknown hex.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: The list with a serial comma.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The codes, with null for an unknown hex.</param>
    private static string HexList(IEnumerable<string?> codes)
    {
        List<string> known = [.. codes.Select(code => code?.Trim() ?? string.Empty).Where(code => code.Length > 0).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        if (codes.Any(code => (code?.Trim() ?? string.Empty).Length == 0))
        {
            known.Add("an unidentified hex");
        }

        return Join(known);
    }

    /// <summary>Joins parts with a serial comma.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>joinWithSerialComma</c>.</para>
    /// <para>When to use: By the line writers.</para>
    /// <para>Expected outcome: A, A and B, or A, B, and C.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The parts.</param>
    private static string Join(IEnumerable<string> parts)
    {
        string[] list = [.. parts];
        return list.Length <= 1 ? string.Concat(list) : list.Length == 2 ? $"{list[0]} and {list[1]}" : $"{string.Join(", ", list[..^1])}, and {list[^1]}";
    }
}
