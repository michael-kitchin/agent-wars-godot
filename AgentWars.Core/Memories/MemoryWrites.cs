using System.Collections.Immutable;

namespace AgentWars.Core.Memories;

/// <summary>Writes and deletes the entries of a commander's strategic memory.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>write</c> and <c>deleteByKey</c> of the reference's memory tool. Reading is in <see cref="MemoryBook"/>.</para>
/// <para>When to use: When a reply's <c>memoryUpdates</c> are applied.</para>
/// <para>Expected outcome: The new entries, or the reason the change was refused. The entries passed in are never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MemoryWrites
{
    /// <summary>Writes an entry.</summary>
    /// <remarks>
    /// <para>Purpose: Content is 1 to 500 characters. The key is 1 to 64 letters, digits, underscores and hyphens. A full persistent tier gives up its oldest entry (by turn, then key) to make room, a full stored tier refuses. An entry that is written again takes the new content, tier and turn, and loses its expiry, recurrence and tags but keeps the turn it last triggered.</para>
    /// <para>When to use: For a <c>write</c> update.</para>
    /// <para>Expected outcome: The entries after the write, and no error, or the entries as they were and the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The entries now.</param>
    /// <param name="key">The key.</param>
    /// <param name="content">The content.</param>
    /// <param name="tier">The tier.</param>
    /// <param name="turn">The current turn.</param>
    public static (ImmutableArray<MemoryEntry> Entries, string? Error) Write(ImmutableArray<MemoryEntry> entries, string key, string content, MemoryTier tier, int turn)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0)
        {
            return (entries, "Content cannot be empty");
        }

        if (content.Length > MemoryLimits.ContentMaxLength)
        {
            return (entries, $"Content exceeds 500 character limit ({content.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)} characters provided)");
        }

        if (key.Length == 0 || key.Length > MemoryLimits.KeyMaxLength || !key.All(character => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '-'))
        {
            return (entries, "Key must be alphanumeric with underscores and hyphens only");
        }

        MemoryEntry? existing = entries.FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
        ImmutableArray<MemoryEntry> working = entries;
        if (existing is null || existing.Tier != tier)
        {
            int limit = tier == MemoryTier.Persistent ? MemoryLimits.PersistentLimit : MemoryLimits.StoredLimit;
            if (working.Count(entry => entry.Tier == tier) >= limit)
            {
                if (tier != MemoryTier.Persistent)
                {
                    return (entries, "Stored memory full (15/15). Delete a stored memory or promote an important one to 'persistent' tier.");
                }

                MemoryEntry? oldest = working.Where(entry => entry.Tier == MemoryTier.Persistent).OrderBy(entry => entry.CreatedTurn).ThenBy(entry => entry.Key, StringComparer.Ordinal).FirstOrDefault();
                if (oldest is null)
                {
                    return (entries, "Persistent memory full (5/5). Delete a persistent memory or use tier 'stored' instead.");
                }

                working = working.Remove(oldest);
            }
        }

        MemoryEntry written = new(key, content, tier, turn) { LastTriggeredTurn = existing?.LastTriggeredTurn };
        MemoryEntry? current = working.FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
        return (current is null ? working.Add(written) : working.Replace(current, written), null);
    }

    /// <summary>Deletes an entry by its key.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses a key that is not stored.</para>
    /// <para>When to use: For a <c>delete</c> update.</para>
    /// <para>Expected outcome: The entries without the key, or the entries and the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The entries now.</param>
    /// <param name="key">The key.</param>
    public static (ImmutableArray<MemoryEntry> Entries, string? Error) Delete(ImmutableArray<MemoryEntry> entries, string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        MemoryEntry? found = entries.FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.Ordinal));
        return found is null ? (entries, $"Memory not found: {key}") : (entries.Remove(found), null);
    }
}
