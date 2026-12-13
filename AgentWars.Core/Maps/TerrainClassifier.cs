using AgentWars.Core.Terrain;

namespace AgentWars.Core.Maps;

/// <summary>Decides the terrain of one cell from its metadata record.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's classifier. The first row of the table that fits wins.</para>
/// <para>When to use: By the loader for every strategic and tactical record.</para>
/// <para>Expected outcome: The terrain kind, or whether a cell is urban or has an airport or seaport.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TerrainClassifier
{
    /// <summary>The share of arctic cover from which a cell is arctic.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>arctic_dominant_min</c>.</para>
    /// <para>When to use: By <see cref="Classify"/>.</para>
    /// <para>Expected outcome: 26.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double ArcticMin = 26;

    /// <summary>The share of forest cover from which a cell is forest.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>forest_dominant_min</c>.</para>
    /// <para>When to use: By <see cref="Classify"/>.</para>
    /// <para>Expected outcome: 38.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double ForestMin = 38;

    /// <summary>The share of barren cover from which a cell is desert.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>desert_barren_min</c>.</para>
    /// <para>When to use: By <see cref="Classify"/>.</para>
    /// <para>Expected outcome: 28.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double DesertMin = 28;

    /// <summary>The mean ruggedness from which a cell is mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>mountain_tri_mean_min</c>.</para>
    /// <para>When to use: By <see cref="IsMountain"/>.</para>
    /// <para>Expected outcome: 24.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MountainTriMin = 24;

    /// <summary>The mean slope that makes a high cell mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>mountain_slope_mean_min</c>.</para>
    /// <para>When to use: By <see cref="IsMountain"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MountainSlopeMin = 5;

    /// <summary>The elevation that makes a steep cell mountain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>mountain_elevation_max_min</c>.</para>
    /// <para>When to use: By <see cref="IsMountain"/>.</para>
    /// <para>Expected outcome: 700.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MountainElevationMin = 700;

    /// <summary>The most water edges of a cell that is only wetlands.</summary>
    /// <remarks>
    /// <para>Purpose: A cell touching water on this many edges or fewer is wetlands.</para>
    /// <para>When to use: By <see cref="Classify"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int WetlandsMaxWaterEdges = 2;

    /// <summary>Gives the terrain kind of a record.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the first row that fits: no land cover is the fallback, all water is water, touching water is wetlands or coastal, then arctic, forest, mountain, desert, plains.</para>
    /// <para>When to use: By the loader.</para>
    /// <para>Expected outcome: The kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The metadata record.</param>
    /// <param name="noDataFallback">The kind for a record with no land cover data. The reference uses water.</param>
    public static TerrainKind Classify(MetadataRecordJson record, TerrainKind noDataFallback)
    {
        if (record.ArcticMean is null && record.ForestMean is null && record.DesertMean is null)
        {
            return noDataFallback;
        }

        if (record.AllWater)
        {
            return TerrainKind.Water;
        }

        if (record.IntersectsWater)
        {
            return record.WaterEdges <= WetlandsMaxWaterEdges ? TerrainKind.Wetlands : TerrainKind.Coastal;
        }

        return (record.ArcticMean ?? 0) >= ArcticMin ? TerrainKind.Arctic
            : (record.ForestMean ?? 0) >= ForestMin ? TerrainKind.Forest
            : IsMountain(record) ? TerrainKind.Mountain
            : (record.DesertMean ?? 0) >= DesertMin ? TerrainKind.Desert
            : TerrainKind.Plains;
    }

    /// <summary>Tells whether a cell is rugged, or steep and high.</summary>
    /// <remarks>
    /// <para>Purpose: A null value fails its own test.</para>
    /// <para>When to use: By <see cref="Classify"/>.</para>
    /// <para>Expected outcome: True when the ruggedness is high, or both the slope and the elevation are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The metadata record.</param>
    internal static bool IsMountain(MetadataRecordJson record) =>
        (record.TriMean is { } tri && tri >= MountainTriMin)
        || (record.SlopeMean is { } slope && slope >= MountainSlopeMin && record.ElevationMax is { } elevation && elevation >= MountainElevationMin);

    /// <summary>Tells whether an urban overlay of a counted scalerank covers a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A row counts when its scalerank is from 0 to the map's limit and it intersects or fills the cell.</para>
    /// <para>When to use: By the loader for tactical records.</para>
    /// <para>Expected outcome: True when a counted row says urban.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The tactical record.</param>
    /// <param name="maxScalerank">The map's urban overlay scalerank limit.</param>
    public static bool IsUrban(MetadataRecordJson record, int maxScalerank) =>
        (record.UrbanByScalerank ?? []).Any(row => row.Scalerank >= 0 && row.Scalerank <= maxScalerank && (row.IntersectsUrban || row.AllUrban));

    /// <summary>Tells whether a cell has a major airport.</summary>
    /// <remarks>
    /// <para>Purpose: A row counts when its count is above 0 and its scalerank is from 0 to the map's limit.</para>
    /// <para>When to use: By the loader.</para>
    /// <para>Expected outcome: True when a counted row says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    /// <param name="maxScalerank">The map's airport scalerank limit.</param>
    public static bool HasMajorAirport(MetadataRecordJson record, int maxScalerank) => HasMajor(record.AirportCountByScalerank, maxScalerank);

    /// <summary>Tells whether a cell has a major seaport.</summary>
    /// <remarks>
    /// <para>Purpose: A row counts when its count is above 0 and its scalerank is from 0 to the map's limit.</para>
    /// <para>When to use: By the loader.</para>
    /// <para>Expected outcome: True when a counted row says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    /// <param name="maxScalerank">The map's seaport scalerank limit.</param>
    public static bool HasMajorSeaport(MetadataRecordJson record, int maxScalerank) => HasMajor(record.SeaportCountByScalerank, maxScalerank);

    /// <summary>Checks a list of scalerank counts.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the airport and seaport rule.</para>
    /// <para>When to use: By the two methods above.</para>
    /// <para>Expected outcome: True when a row has a count above 0 and a scalerank in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows, or null.</param>
    /// <param name="maxScalerank">The scalerank limit.</param>
    private static bool HasMajor(System.Collections.Immutable.ImmutableArray<ScalerankCountJson>? rows, int maxScalerank) =>
        (rows ?? []).Any(row => row.Count > 0 && row.Scalerank >= 0 && row.Scalerank <= maxScalerank);
}
