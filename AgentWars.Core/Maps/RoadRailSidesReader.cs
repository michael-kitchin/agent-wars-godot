using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Maps;

/// <summary>Reads the optional pack of road and railway sides.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>terrainRoadRailSidesLoad</c>, which treats the pack as optional. A missing or unreadable pack gives no sides and the match goes on.</para>
/// <para>When to use: By <see cref="GameMapLoader"/> once for each map.</para>
/// <para>Expected outcome: Two dictionaries with the same cells, one of road flags and one of railway flags.</para>
/// <para>Exceptions: None. A damaged pack is logged as an error and gives no sides, as in the reference.</para>
/// </remarks>
internal static class RoadRailSidesReader
{
    /// <summary>The road and railway flags of every cell that the pack covers.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the two dictionaries from the reader to the map.</para>
    /// <para>When to use: By <see cref="Read"/> and the map builder.</para>
    /// <para>Expected outcome: Both dictionaries hold the same cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Road">The road flags by cell.</param>
    /// <param name="Rail">The railway flags by cell.</param>
    public sealed record Sides(FrozenDictionary<HexCell, RoadRailSides> Road, FrozenDictionary<HexCell, RoadRailSides> Rail)
    {
        /// <summary>The value for a map without the pack.</summary>
        /// <remarks>
        /// <para>Purpose: Gives the sample maps and the missing pack the same empty value.</para>
        /// <para>When to use: Wherever no pack was read.</para>
        /// <para>Expected outcome: Two empty dictionaries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public static Sides Empty { get; } = new(FrozenDictionary<HexCell, RoadRailSides>.Empty, FrozenDictionary<HexCell, RoadRailSides>.Empty);
    }

    /// <summary>Reads the pack of one map, or returns an empty value.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the sides when the file is there.</para>
    /// <para>When to use: By <see cref="GameMapLoader.Load"/>.</para>
    /// <para>Expected outcome: The sides of every record. Logs once at <c>Info</c> when the file is missing, and once as an error when it cannot be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packFolder">The folder of the map packs.</param>
    /// <param name="mapId">The map's catalog ID.</param>
    /// <param name="tacticalResolution">The H3 resolution that the pack must have.</param>
    public static Sides Read(string packFolder, string mapId, int tacticalResolution)
    {
        string path = PackPaths.TacticalRoadRailSides(packFolder, mapId);
        if (!File.Exists(path))
        {
            GameLog.Info("Map {0} has no road and railway side pack, so its battles have no road or railway links", mapId);
            return Sides.Empty;
        }

        try
        {
            RoadRailSidesPackJson pack = PackReader.Read<RoadRailSidesPackJson>(path);
            return Build(pack, $"{mapId} road and railway sides", tacticalResolution);
        }
        catch (InvalidDataException exception)
        {
            GameLog.Error(exception, "Map {0}: the road and railway side pack could not be used, so its battles have no road or railway links", mapId);
            return Sides.Empty;
        }
    }

    /// <summary>Checks a parsed pack and turns it into dictionaries.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reference's checks: a schema version, the tactical resolution, and two masks of the same length of 5 or 6.</para>
    /// <para>When to use: By <see cref="Read"/>, and by tests that hold a pack in memory.</para>
    /// <para>Expected outcome: One entry for each record.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when a check fails.</para>
    /// </remarks>
    /// <param name="pack">The parsed pack.</param>
    /// <param name="label">The text that names the pack in an error.</param>
    /// <param name="tacticalResolution">The H3 resolution that the pack must have.</param>
    internal static Sides Build(RoadRailSidesPackJson pack, string label, int tacticalResolution)
    {
        if (string.IsNullOrEmpty(pack.SchemaVersion))
        {
            throw new InvalidDataException($"{label}: the schema version is empty.");
        }

        if (pack.Resolution != tacticalResolution)
        {
            throw new InvalidDataException($"{label}: the resolution is {pack.Resolution}, not {tacticalResolution}.");
        }

        var road = new Dictionary<HexCell, RoadRailSides>(pack.Records.Length);
        var rail = new Dictionary<HexCell, RoadRailSides>(pack.Records.Length);
        foreach (RoadRailSidesRecordJson record in pack.Records)
        {
            HexCell cell = PackChecks.Cell(label, record.H3Index, tacticalResolution);
            if (record.RoadSides.Length is not (5 or 6) || record.RoadSides.Length != record.RailSides.Length)
            {
                throw new InvalidDataException($"{label}: the cell {cell} has masks of {record.RoadSides.Length} and {record.RailSides.Length} sides.");
            }

            road[cell] = new RoadRailSides(record.RoadSides);
            rail[cell] = new RoadRailSides(record.RailSides);
        }

        return new Sides(road.ToFrozenDictionary(), rail.ToFrozenDictionary());
    }
}
