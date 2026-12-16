using System.Collections.Immutable;

namespace AgentWars.Core.State;

/// <summary>The rules for a list of records that is sorted by a key, where a record with the same key replaces the old one.</summary>
/// <remarks>
/// <para>Purpose: The relations history and the statistics history keep their lists the same way, so the logic lives once.</para>
/// <para>When to use: By the histories that the match keeps turn by turn.</para>
/// <para>Expected outcome: Every result is a new sorted list, and a default list counts as empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class KeyedRecords
{
    /// <summary>Unites two lists, the later record winning for a key.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule for merging.</para>
    /// <para>When to use: When a history merges a part.</para>
    /// <para>Expected outcome: A new sorted list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The records so far.</param>
    /// <param name="second">The records to add.</param>
    /// <param name="key">Reads an item's key.</param>
    /// <returns>The new list.</returns>
    public static ImmutableArray<T> Union<T, TKey>(ImmutableArray<T> first, ImmutableArray<T> second, Func<T, TKey> key)
        where TKey : IComparable<TKey>
    {
        IEnumerable<T> all = (first.IsDefault ? [] : first).Concat(second.IsDefault ? [] : second);
        return [.. all.GroupBy(key).Select(group => group.Last()).OrderBy(key)];
    }

    /// <summary>Counts a list.</summary>
    /// <remarks>
    /// <para>Purpose: A default list counts as empty.</para>
    /// <para>When to use: When a history counts its records.</para>
    /// <para>Expected outcome: The length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The list.</param>
    /// <returns>The length.</returns>
    public static int Length<T>(ImmutableArray<T> items) => items.IsDefault ? 0 : items.Length;

    /// <summary>Puts an item in a sorted list, in place of the one with the same key.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule for every list.</para>
    /// <para>When to use: By the Put methods of a history.</para>
    /// <para>Expected outcome: A new sorted list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The list.</param>
    /// <param name="item">The item.</param>
    /// <param name="key">Reads an item's key.</param>
    /// <returns>The new list.</returns>
    public static ImmutableArray<T> Replace<T, TKey>(ImmutableArray<T> items, T item, Func<T, TKey> key)
        where TKey : IComparable<TKey>
    {
        TKey added = key(item);
        IEnumerable<T> rest = items.IsDefault ? [] : items.Where(known => key(known).CompareTo(added) != 0);
        return [.. rest.Append(item).OrderBy(key)];
    }
}
