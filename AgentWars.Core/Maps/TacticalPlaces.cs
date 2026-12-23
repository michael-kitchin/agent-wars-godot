using System.Collections.Concurrent;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Gives the place name of a tactical cell, worked out when it is asked for.</summary>
/// <remarks>
/// <para>Purpose: A battle's hex tip names the place of its cell as the reference's tactical naming caption does. The pack holds a record for every cell of the map, so the captions are built one cell at a time for the cells of an open battle and kept, never for the whole map.</para>
/// <para>When to use: By the battle's hex tip, through <see cref="GameMap.TacticalPlaces"/>.</para>
/// <para>Expected outcome: The place of a cell that has naming rows, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TacticalPlaces
{
    /// <summary>The naming records by cell, indexed when first asked.</summary>
    private readonly Lazy<Dictionary<HexCell, NamingRecordJson>> _records;
    /// <summary>The captions already worked out, with null for a cell that has none.</summary>
    private readonly ConcurrentDictionary<HexCell, HexPlace?> _places = new();

    /// <summary>An empty lookup, for a map built without a tactical naming pack.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a map built in a test have no tactical captions.</para>
    /// <para>When to use: As the default of <see cref="GameMap.TacticalPlaces"/>.</para>
    /// <para>Expected outcome: A lookup that answers null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TacticalPlaces Empty { get; } = new(null);

    /// <summary>Makes the lookup over a pack.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the pack and indexes it only on the first question.</para>
    /// <para>When to use: By the map loader.</para>
    /// <para>Expected outcome: A lookup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pack">The tactical naming pack, or null for none.</param>
    internal TacticalPlaces(NamingPackJson? pack)
    {
        _records = new Lazy<Dictionary<HexCell, NamingRecordJson>>(() => Index(pack));
    }

    /// <summary>Gives the place of one tactical cell.</summary>
    /// <remarks>
    /// <para>Purpose: Works the caption out once and answers from the cache after that.</para>
    /// <para>When to use: When a battle's hex tip shows a cell.</para>
    /// <para>Expected outcome: The place, or null when the cell has no caption and no continent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The tactical cell.</param>
    public HexPlace? Of(HexCell cell) =>
        _places.GetOrAdd(cell, key => _records.Value.TryGetValue(key, out NamingRecordJson? record) ? HexPlaces.OfTactical(record) : null);

    /// <summary>Indexes a pack by cell.</summary>
    /// <remarks>
    /// <para>Purpose: One pass over the records.</para>
    /// <para>When to use: By the lazy index.</para>
    /// <para>Expected outcome: The records by cell. A record with a cell that does not parse is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pack">The pack, or null.</param>
    private static Dictionary<HexCell, NamingRecordJson> Index(NamingPackJson? pack)
    {
        Dictionary<HexCell, NamingRecordJson> records = [];
        foreach (NamingRecordJson record in pack?.Records ?? [])
        {
            if (HexCell.ParseQuietly(record.H3Index) is { } cell)
            {
                records[cell] = record;
            }
        }

        return records;
    }
}
