using AgentWars.Core.Memories;
using AgentWars.Core.Prompts;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Orders;

/// <summary>Writes the commander's own memory for the briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>getInjectionText</c> of <c>tools/memory.ts</c>: the persistent notes, the reminders that fire this turn, the slot counts and a summary of the stored notes held back.</para>
/// <para>When to use: Once for each briefing when the memory group is on.</para>
/// <para>Expected outcome: Text that starts with a first level heading, which the briefing shifts down one level.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicMemorySection
{
    /// <summary>Writes the section.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the persistent notes by key, then the notes that triggered this turn, and counts both tiers. Notes are read as they stand, so expiry and triggering must have run already.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text without a final line feed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="memory">The seat's memory.</param>
    /// <param name="turn">The current turn.</param>
    public static string Build(CommanderMemory memory, int turn)
    {
        ArgumentNullException.ThrowIfNull(memory);
        MemoryEntry[] persistent = [.. memory.Entries.Where(entry => entry.Tier == MemoryTier.Persistent).OrderBy(entry => entry.Key, StringComparer.Ordinal)];
        MemoryEntry[] triggered = [.. memory.Entries.Where(entry => entry.LastTriggeredTurn == turn).OrderBy(entry => entry.Key, StringComparer.Ordinal)];
        MemoryEntry[] held = [.. memory.Entries.Where(entry => entry.Tier == MemoryTier.Stored && entry.LastTriggeredTurn != turn)];
        int stored = memory.Entries.Count(entry => entry.Tier == MemoryTier.Stored);
        string[] tags = [.. held.SelectMany(entry => entry.Tags).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        List<string> lines = [HeadingText.TopLevel(SectionHeadings.StrategicMemory), string.Empty, "## Persistent (Active Strategic Context)", string.Empty];
        lines.AddRange(MarkdownTables.Lines(["Key", "Updated Turn", "Content"], [.. persistent.Select(entry => (IReadOnlyList<object?>)[entry.Key, entry.CreatedTurn, entry.Content])], ["—", "—", "—"]));
        lines.AddRange([string.Empty, "## Reminders Triggered This Turn", string.Empty]);
        lines.AddRange(MarkdownTables.Lines(
            ["Key", "Tier", "Recurring", "Content"],
            [.. triggered.Select(entry => (IReadOnlyList<object?>)[entry.Key, entry.Tier == MemoryTier.Persistent ? "also persistent" : "stored", entry.RecurringInterval is { } every ? $"every {every} turns" : "—", entry.Content])],
            ["—", "—", "—", "—"]));
        lines.AddRange([string.Empty, $"Persistent: {persistent.Length} of {MemoryLimits.PersistentLimit} slots used. Stored: {stored} of {MemoryLimits.StoredLimit} slots used."]);
        if (held.Length > 0)
        {
            lines.AddRange([string.Empty, $"Stored memories not shown this turn: {held.Length} (tags: {(tags.Length > 0 ? string.Join(", ", tags) : "none")}). These are withheld until their reminder triggers; use memory_read to retrieve by key or tag."]);
        }

        return string.Join('\n', lines);
    }
}
