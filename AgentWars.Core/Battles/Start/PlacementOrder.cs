using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;

namespace AgentWars.Core.Battles.Start;

/// <summary>Puts the core cells of a battle in the order its sub-units are placed.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>orderTacticalCellsForPlacement</c>. A unit that came from another hex starts on the side it came from. Each cell gets a score, the cells are sorted by it, and the score has a little jitter from a stream of its own.</para>
/// <para>When to use: Once for the battle, and once more for each parent that has a previous hex other than the battle's hex.</para>
/// <para>Expected outcome: The cells in score order, best first. The draws are made through <see cref="IRandomSources"/> with the placement purpose.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlacementOrder
{
    /// <summary>Orders the cells for one stream of placement.</summary>
    /// <remarks>
    /// <para>Purpose: With no previous hex the score is 2 for an urban cell, and the jitter. With one, it is how much the cell lies toward the previous hex, plus 0.15 to 0.2 for an urban cell, plus the jitter. An urban cell draws before its jitter, and every cell draws a jitter, even when its score does not use the urban draw.</para>
    /// <para>When to use: By the start of a battle.</para>
    /// <para>Expected outcome: The cells sorted by score, descending, with ties in their order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enclosing">The battle's hex.</param>
    /// <param name="children">The core cells, in the area's order.</param>
    /// <param name="previous">The hex the unit came from, or null.</param>
    /// <param name="urban">The urban cells.</param>
    /// <param name="battleId">The text that seeds the stream: the id, and for a parent its unit.</param>
    /// <param name="random">The random sources.</param>
    public static List<HexCell> Cells(HexCell enclosing, IReadOnlyList<HexCell> children, HexCell? previous, IReadOnlySet<HexCell> urban, string battleId, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(children);
        ArgumentNullException.ThrowIfNull(urban);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Ordering {0} cells for the placement of {1}", children.Count, battleId);
        LatLng center = HexGrid.Center(enclosing);
        (double lat, double lng) entry = (0, 1);
        bool arrives = previous is { } from && from != enclosing;
        if (previous is { } origin && arrives)
        {
            LatLng at = HexGrid.Center(origin);
            entry = Normalize(at.Latitude - center.Latitude, at.Longitude - center.Longitude);
        }

        IRandomSource stream = random.Open(new RandomSequence(RandomPurpose.BattlePlacement, StableHash.Of(battleId)));
        List<(HexCell Cell, double Score)> scored = [];
        foreach (HexCell cell in children)
        {
            LatLng at = HexGrid.Center(cell);
            (double lat, double lng) direction = Normalize(at.Latitude - center.Latitude, at.Longitude - center.Longitude);
            double toward = (direction.lat * entry.lat) + (direction.lng * entry.lng);
            double urbanDraw = urban.Contains(cell) ? 0.15 + (stream.NextDouble() * 0.05) : 0;
            double jitter = stream.NextDouble() * 0.001;
            scored.Add((cell, arrives ? toward + urbanDraw + jitter : (urban.Contains(cell) ? 2.0 : 0) + jitter));
        }

        return [.. scored.OrderByDescending(row => row.Score).Select(row => row.Cell)];
    }

    /// <summary>Scales a vector to length one.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>normalizeVec</c>: a vector that is nearly zero becomes (0, 1).</para>
    /// <para>When to use: By <see cref="Cells"/> only.</para>
    /// <para>Expected outcome: A unit vector.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lat">The latitude part.</param>
    /// <param name="lng">The longitude part.</param>
    private static (double Lat, double Lng) Normalize(double lat, double lng)
    {
        double length = Math.Sqrt((lat * lat) + (lng * lng));
        return length < 1e-9 ? (0, 1) : (lat / length, lng / length);
    }
}
