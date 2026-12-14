using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Memories;

/// <summary>The rules for the notes a commander keeps between consultations.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's memory store: what a consultation may read, and what expires or comes due.</para>
/// <para>When to use: Called by the commander's memory tool and when a consultation is prepared.</para>
/// <para>Expected outcome: Static methods on the entries of one seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MemoryBook
{
    /// <summary>Drops expired notes and marks the reminders that are due.</summary>
    /// <remarks>
    /// <para>Purpose: A note that expires on a turn is gone from that turn on, and a recurring note triggers and then waits its interval.</para>
    /// <para>When to use: Called when a consultation is prepared, before the prompt is written.</para>
    /// <para>Expected outcome: The entries as they stand on the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The seat's notes</param>
    /// <param name="turn">The current turn</param>
    public static ImmutableArray<MemoryEntry> ExpireAndTrigger(ImmutableArray<MemoryEntry> entries, int turn)
    {
        GameLog.Debug("Expiring notes on turn {0}", turn);
        ImmutableArray<MemoryEntry> source = entries.IsDefault ? [] : entries;
        return
        [
            .. source
                .Where(entry => entry.ExpiresTurn is not { } expires || expires > turn)
                .Select(entry => entry.RecurringInterval is { } interval && entry.NextTriggerTurn is { } next && next <= turn
                    ? entry with { LastTriggeredTurn = turn, NextTriggerTurn = turn + interval }
                    : entry),
        ];
    }

    /// <summary>Lists notes as the memory tool answers.</summary>
    /// <remarks>
    /// <para>Purpose: The tool answers with the notes in the order of their keys.</para>
    /// <para>When to use: Called by the memory tool.</para>
    /// <para>Expected outcome: The answer object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The seat's notes</param>
    /// <param name="key">The key asked for</param>
    /// <param name="tags">The tags asked for, or null</param>
    /// <param name="tier">The tier asked for, or null</param>
    /// <param name="all">Whether every note was asked for</param>
    public static JsonObject Read(ImmutableArray<MemoryEntry> entries, string? key, IReadOnlyList<JsonNode?>? tags, MemoryTier? tier, bool all)
    {
        GameLog.Trace("Reading notes");
        IEnumerable<MemoryEntry> sorted = (entries.IsDefault ? [] : entries).OrderBy(entry => entry.Key, StringComparer.Ordinal);
        if (!string.IsNullOrEmpty(key))
        {
            MemoryEntry? found = sorted.FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
            return found is null ? Error($"Memory not found: {key}") : Listing([found]);
        }

        if (tags is null && tier is null && !all)
        {
            return Error("memory_read requires at least one of: key, tags, tier, or all");
        }

        IEnumerable<MemoryEntry> rows = sorted;
        if (!all && tier is { } wanted && (tags is null || tags.Count == 0))
        {
            rows = sorted.Where(entry => entry.Tier == wanted);
        }
        else if (!all && tags is { Count: > 0 })
        {
            HashSet<string> tagSet = [.. tags.OfType<JsonValue>().Select(value => value.TryGetValue(out string? text) ? text : null).OfType<string>()];
            rows = sorted.Where(entry => (tier is null || entry.Tier == tier) && entry.Tags.Any(tagSet.Contains));
        }

        return Listing(rows);
    }

    /// <summary>Writes the answer that lists notes.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each note the reference's fields in the reference's order.</para>
    /// <para>When to use: Called by <c>Read</c>.</para>
    /// <para>Expected outcome: An ok answer with the notes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The notes</param>
    private static JsonObject Listing(IEnumerable<MemoryEntry> rows) => new() { ["status"] = "ok", ["memories"] = new JsonArray([.. rows.Select(Row)]) };

    /// <summary>Writes one note as the memory tool shows it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the recurring part only for a note that has both its interval and its next turn.</para>
    /// <para>When to use: Called by <c>Listing</c>.</para>
    /// <para>Expected outcome: The note's object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The note</param>
    private static JsonObject Row(MemoryEntry entry)
    {
        var row = new JsonObject
        {
            ["key"] = entry.Key,
            ["content"] = entry.Content,
            ["tier"] = entry.Tier == MemoryTier.Persistent ? "persistent" : "stored",
            ["createdOnTurn"] = entry.CreatedTurn,
            ["lastTriggered"] = entry.LastTriggeredTurn,
            ["tags"] = new JsonArray([.. entry.Tags.Select(tag => (JsonNode)JsonValue.Create(tag))]),
        };
        if (entry.RecurringInterval is { } interval && entry.NextTriggerTurn is { } next)
        {
            row["recurring"] = new JsonObject { ["intervalTurns"] = interval, ["nextTurn"] = next };
        }

        return row;
    }

    /// <summary>Writes the error answer of the memory tool.</summary>
    /// <remarks>
    /// <para>Purpose: Every failure has the same shape.</para>
    /// <para>When to use: Called by <c>Read</c>.</para>
    /// <para>Expected outcome: An error object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message</param>
    private static JsonObject Error(string message) => new() { ["status"] = "error", ["error"] = message };
}
