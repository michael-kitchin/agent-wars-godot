using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Options;

/// <summary>Splits and orders the hexes of the options table.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>partitionHomelandNearestOther</c> and the latitude and longitude sort of the rows.</para>
/// <para>When to use: By <see cref="OptionRows"/>.</para>
/// <para>Expected outcome: Hexes split by their place against the enemy home regions, and sorted from south to north and from west to east.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexPartition
{
    /// <summary>Splits hexes into those in an enemy home region, those nearest to one, and the rest.</summary>
    /// <param name="legal">The hexes.</param>
    /// <param name="homeland">The cells of the home regions of the enemies still in the match.</param>
    public static (List<HexCell> Homeland, List<HexCell> Nearest, List<HexCell> Other) Split(IEnumerable<HexCell> legal, HashSet<HexCell> homeland)
    {
        List<HexCell> unique = [.. legal.Distinct()];
        if (homeland.Count == 0)
        {
            return ([], [], Sorted(unique));
        }

        List<HexCell> inside = [.. unique.Where(homeland.Contains)];
        if (inside.Count > 0)
        {
            return (Sorted(inside), [], Sorted(unique.Where(cell => !homeland.Contains(cell))));
        }

        List<(HexCell Cell, int Distance)> measured = [];
        List<HexCell> unmeasurable = [];
        foreach (HexCell cell in unique)
        {
            int? nearest = null;
            foreach (HexCell home in homeland)
            {
                if (HexRange.Distance(cell, home) is int distance && (nearest is null || distance < nearest))
                {
                    nearest = distance;
                }
            }

            if (nearest is int found)
            {
                measured.Add((cell, found));
            }
            else
            {
                unmeasurable.Add(cell);
            }
        }

        if (measured.Count == 0)
        {
            return ([], [], Sorted(unique));
        }

        int minimum = measured.Min(pair => pair.Distance);
        return ([], Sorted(measured.Where(pair => pair.Distance == minimum).Select(pair => pair.Cell)), Sorted(measured.Where(pair => pair.Distance > minimum).Select(pair => pair.Cell).Concat(unmeasurable)));
    }

    /// <summary>Sorts hexes by latitude, then longitude, then by their text.</summary>
    /// <param name="cells">The hexes.</param>
    public static List<HexCell> SortByLocation(IEnumerable<HexCell> cells) => [.. cells.OrderBy(cell => cell, Comparer<HexCell>.Create(CompareLocation))];

    /// <summary>Compares two hexes by latitude, then longitude, then by their text.</summary>
    /// <param name="left">The first hex.</param>
    /// <param name="right">The second hex.</param>
    public static int CompareLocation(HexCell left, HexCell right)
    {
        LatLng a = HexGrid.Center(left);
        LatLng b = HexGrid.Center(right);
        if (a.Latitude != b.Latitude)
        {
            return a.Latitude < b.Latitude ? -1 : 1;
        }

        if (a.Longitude != b.Longitude)
        {
            return a.Longitude < b.Longitude ? -1 : 1;
        }

        return string.CompareOrdinal(left.ToString(), right.ToString());
    }

    /// <summary>Sorts hexes by their text.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the three groups of <see cref="Split"/> a stable order that does not depend on the order the hexes came in.</para>
    /// <para>When to use: By <see cref="Split"/> for each group it returns.</para>
    /// <para>Expected outcome: A new list in ordinal order of the hex names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes to sort.</param>
    private static List<HexCell> Sorted(IEnumerable<HexCell> cells) => [.. cells.OrderBy(cell => cell.ToString(), StringComparer.Ordinal)];
}
