using System.Collections.Frozen;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Finds the area that most tactical cells of each strategic hex belong to.</summary>
/// <remarks>
/// <para>Purpose: The origin bonus compares a unit's area with the area of the hex it fights in.</para>
/// <para>When to use: When a map is built.</para>
/// <para>Expected outcome: One area name or ID for each strategic hex that has tactical cells with an area.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MajorityAreas
{
    /// <summary>Counts the areas of every strategic hex and keeps the largest.</summary>
    /// <remarks>
    /// <para>Purpose: A regional map counts origin areas by ID, and the global map counts birth countries by name. A tie goes to the lowest text.</para>
    /// <para>When to use: Once for each map.</para>
    /// <para>Expected outcome: The winner of each strategic hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="profile">The map's profile.</param>
    /// <param name="countries">The birth country of each tactical cell.</param>
    /// <param name="areas">The origin area of each tactical cell.</param>
    public static FrozenDictionary<HexCell, string> Build(
        MapProfile profile, IReadOnlyDictionary<HexCell, BirthCountry> countries, IReadOnlyDictionary<HexCell, OriginArea> areas)
    {
        bool isGlobal = string.Equals(profile.Id, MapCatalog.GlobalId, StringComparison.Ordinal);
        return Majority(profile, isGlobal
            ? countries.Select(pair => (pair.Key, pair.Value.Name))
            : areas.Select(pair => (pair.Key, pair.Value.Id)));
    }

    /// <summary>Counts names by strategic hex and takes the most common.</summary>
    /// <remarks>
    /// <para>Purpose: The body of the builder. Test support calls it with country names to rebuild the table that the reference compared.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: One entry for each hex with a named cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="profile">The map profile.</param>
    /// <param name="named">Each tactical cell with its name.</param>
    internal static FrozenDictionary<HexCell, string> Majority(MapProfile profile, IEnumerable<(HexCell Cell, string Name)> named)
    {
        Dictionary<HexCell, Dictionary<string, int>> counts = [];
        foreach ((HexCell cell, string name) in named)
        {
            HexCell parent = profile.Resolutions.StrategicParentCell(cell);
            if (!counts.TryGetValue(parent, out Dictionary<string, int>? inParent))
            {
                counts[parent] = inParent = new Dictionary<string, int>(StringComparer.Ordinal);
            }

            inParent[name] = inParent.GetValueOrDefault(name) + 1;
        }

        return counts.ToFrozenDictionary(
            pair => pair.Key,
            pair => pair.Value.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key, StringComparer.Ordinal).First().Key);
    }
}
