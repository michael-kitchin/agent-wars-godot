namespace AgentWars.Presentation.Commanders;

/// <summary>Keeps the key that a row's player typed, so that a lagging flag cannot lose it.</summary>
/// <remarks>
/// <para>Purpose: In the host's lobby the popover accepts a key before the row's "has a key" flag follows. A redraw in between drops a key that the flag does not yet claim, and a first-time player's key was lost that way. The host's lobby keeps its own copy and gives a lost key back.</para>
/// <para>When to use: By the host's lobby driver. Note each key that the popover accepted, and ask for the lost one when the flag says that the row has a key but the shared store has none.</para>
/// <para>Expected outcome: A key comes back only for a row that was noted with a key, whose flag is set and whose store is empty. A row that was noted without a key forgets the old one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TKey">The type of the key. It is never logged or shown.</typeparam>
public sealed class HeldKeys<TKey>
    where TKey : class
{
    /// <summary>The keys by row.</summary>
    private readonly Dictionary<int, TKey> _held = [];

    /// <summary>Notes what the popover accepted for a row.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the key that the row holds now.</para>
    /// <para>When to use: After the popover took a key, or took the key away.</para>
    /// <para>Expected outcome: A key is kept for the row, or the row's old key is forgotten when none is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="key">The key now held for the row, or null for none.</param>
    public void Note(int row, TKey? key)
    {
        if (key is null)
        {
            _held.Remove(row);
        }
        else
        {
            _held[row] = key;
        }
    }

    /// <summary>Gives back the key of a row whose store lost it.</summary>
    /// <remarks>
    /// <para>Purpose: Repairs the store after a redraw cleared a key that the flag had not claimed yet.</para>
    /// <para>When to use: Each time the lobby's commanders changed or were shown.</para>
    /// <para>Expected outcome: The noted key when the flag is set and the store holds none, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="flagged">Whether the row's choice says that it has a key.</param>
    /// <param name="stored">Whether the shared store holds a key for the row.</param>
    public TKey? Lost(int row, bool flagged, bool stored) => flagged && !stored && _held.TryGetValue(row, out TKey? key) ? key : null;

    /// <summary>Forgets every key.</summary>
    /// <remarks>
    /// <para>Purpose: A new lobby starts with no keys held.</para>
    /// <para>When to use: When the lobby is left or replaced.</para>
    /// <para>Expected outcome: Nothing is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear() => _held.Clear();
}
