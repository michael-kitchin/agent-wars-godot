using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Maps;

/// <summary>Loads a map from the committed packs.</summary>
/// <remarks>
/// <para>Purpose: Reads the zips directly, checks them, classifies every cell and returns an immutable <see cref="GameMap"/>. A map is a value that its user receives as a parameter, and nothing here holds a current map.</para>
/// <para>When to use: Call <see cref="Load"/> once for each map that a match or a test needs.</para>
/// <para>Expected outcome: A map equal to the reference's loaded map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GameMapLoader
{
    /// <summary>The schema of the metadata and land mass packs.</summary>
    /// <remarks>
    /// <para>Purpose: The loader reads only this version.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: 2.0.0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string DataSchema = "2.0.0";

    /// <summary>The most water that a hex may have and still hold land units.</summary>
    /// <remarks>
    /// <para>Purpose: From this share a hex stays water, whatever its land mass IDs.</para>
    /// <para>When to use: By <see cref="StoredKind"/> and by the land step rule in movement.</para>
    /// <para>Expected outcome: 85.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const double LandMaxWaterPercent = 85;

    /// <summary>The terrain of a record that has no land cover data.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's no-data fallback.</para>
    /// <para>When to use: By the classifier calls.</para>
    /// <para>Expected outcome: Water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const TerrainKind NoDataFallback = TerrainKind.Water;

    /// <summary>Reads how many sides a map takes, without loading the map.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a program refuse a seat list that is too long before it reads any large pack. The global map takes six sides. A region's limit is in its manifest, which is small.</para>
    /// <para>When to use: Before <see cref="Load"/>, when the number of seats is known.</para>
    /// <para>Expected outcome: The most sides a match on the map may have.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The ID is not a map in the catalog, raised before any file is touched.</exception>
    /// <exception cref="InvalidDataException">The manifest is missing or damaged.</exception>
    /// <param name="packFolder">The folder that holds the global packs and a <c>regions</c> folder.</param>
    /// <param name="mapId">The map ID.</param>
    public static int ReadMaxSides(string packFolder, string mapId)
    {
        if (!MapCatalog.Exists(mapId))
        {
            throw new ArgumentException($"'{mapId}' is not a map.", nameof(mapId));
        }

        GameLog.Debug("Reading the number of sides of {0}", mapId);
        return string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal)
            ? MapCatalog.Global.MaxSides
            : RegionManifestReader.Read(PackPaths.Manifest(packFolder, mapId)).ToProfile().MaxSides;
    }


    /// <summary>Reads what the new-game screen needs about a map, without loading it.</summary>
    /// <remarks>
    /// <para>Purpose: Reads only the region's manifest, or only the strategic naming pack for the global map, so the screen can list every map and its homes quickly.</para>
    /// <para>When to use: Before a map is chosen.</para>
    /// <para>Expected outcome: The same homes in the same order as the loaded map's.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the ID is not a map. <see cref="InvalidDataException"/> when the pack is missing, damaged or fails a check.</para>
    /// </remarks>
    /// <param name="packFolder">The folder that holds the global packs and a <c>regions</c> folder.</param>
    /// <param name="mapId">The map ID.</param>
    public static MapSummary ReadSummary(string packFolder, string mapId)
    {
        MapResolutions resolutions = MapCatalog.TryGetResolutions(mapId)
            ?? throw new ArgumentException($"'{mapId}' is not a map.", nameof(mapId));
        GameLog.Debug("Reading the summary of {0}", mapId);
        if (string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal))
        {
            NamingPackJson naming = ReadNaming(PackPaths.StrategicNaming(packFolder, mapId), $"{mapId} strategic naming", resolutions.Strategic);
            return Summary(MapCatalog.Global, HomeRegions.ForGlobal(naming));
        }

        RegionManifest manifest = RegionManifestReader.Read(PackPaths.Manifest(packFolder, mapId));
        return Summary(manifest.ToProfile(), HomeRegions.ForRegion(manifest));
    }

    /// <summary>Makes a summary from a profile and its homes.</summary>
    /// <remarks>
    /// <para>Purpose: The global map and a region build their summaries the same way once their homes are read.</para>
    /// <para>When to use: By <see cref="ReadSummary"/>.</para>
    /// <para>Expected outcome: The summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="profile">The map's profile.</param>
    /// <param name="homes">The homes, in order.</param>
    private static MapSummary Summary(MapProfile profile, ImmutableArray<HomeRegion> homes) =>
        new(profile.Id, profile.DisplayName, profile.MaxSides, [.. homes.Select(home => new HomeSummary(home.Id, home.DisplayName))]) { Rules = profile.Rules };

    /// <summary>Loads a map by ID.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the packs under the pack folder, checks them, and builds the map.</para>
    /// <para>When to use: Once for each map that is needed.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The ID is not a map in the catalog, raised before any file is touched.</exception>
    /// <exception cref="InvalidDataException">A pack is missing, damaged or fails a check.</exception>
    /// <param name="packFolder">The folder that holds the global packs and a <c>regions</c> folder.</param>
    /// <param name="mapId">The map ID.</param>
    public static GameMap Load(string packFolder, string mapId)
    {
        MapResolutions resolutions = MapCatalog.TryGetResolutions(mapId)
            ?? throw new ArgumentException($"'{mapId}' is not a map.", nameof(mapId));
        GameLog.Debug("Loading map {0} from {1}", mapId, packFolder);
        bool isGlobal = string.Equals(mapId, MapCatalog.GlobalId, StringComparison.Ordinal);
        MapProfile profile = MapCatalog.Global;
        ImmutableArray<RegionHex> hexes;
        ImmutableArray<HomeRegion> homes;
        ImmutableHashSet<HexCell> passages = [];
        ImmutableArray<OriginArea> originCatalog = [];
        OriginUnitsPackJson? originUnits = null;
        NamingPackJson strategicNaming = ReadNaming(PackPaths.StrategicNaming(packFolder, mapId), $"{mapId} strategic naming", resolutions.Strategic);
        NamingPackJson tacticalNaming = ReadNaming(PackPaths.TacticalNaming(packFolder, mapId), $"{mapId} tactical naming", resolutions.Tactical);
        if (isGlobal)
        {
            hexes = [.. resolutions.AllStrategicCells().Select(cell => new RegionHex(cell, HexRole.None, null))];
            homes = HomeRegions.ForGlobal(strategicNaming);
        }
        else
        {
            RegionManifest manifest = RegionManifestReader.Read(PackPaths.Manifest(packFolder, mapId));
            if (!string.Equals(manifest.Id, mapId, StringComparison.Ordinal) || manifest.Resolutions != resolutions)
            {
                throw new InvalidDataException($"{mapId}: the manifest says {manifest.Id} at {manifest.Resolutions}, which is not the catalog's.");
            }

            profile = manifest.ToProfile();
            hexes = manifest.Hexes;
            homes = HomeRegions.ForRegion(manifest);
            passages = [.. manifest.NavalPassages.SelectMany(passage => passage.Hexes)];
            originCatalog = manifest.OriginAreas;
            originUnits = PackReader.Read<OriginUnitsPackJson>(PackPaths.OriginUnits(packFolder, mapId));
            PackChecks.Envelope($"{mapId} origin units", new PackHeader(originUnits.SchemaVersion, originUnits.Resolution, originUnits.RecordCount, originUnits.Records.Length), "1.0.0", resolutions.Tactical);
            PackChecks.DistinctCells($"{mapId} origin units", originUnits.Records.Select(record => record.H3Index), resolutions.Tactical);
        }

        var sources = new MapSources
        {
            Profile = profile,
            Hexes = hexes,
            Strategic = PackReader.Read<MetadataPackJson>(PackPaths.StrategicMetadata(packFolder, mapId)),
            Tactical = PackReader.Read<MetadataPackJson>(PackPaths.TacticalMetadata(packFolder, mapId)),
            LandMass = PackReader.Read<LandMassPackJson>(PackPaths.StrategicLandMass(packFolder, mapId)),
            PassageCells = passages,
            StrategicNaming = strategicNaming,
            TacticalNaming = tacticalNaming,
            OriginUnits = originUnits,
            OriginCatalog = originCatalog,
            Weather = PackReader.Read<WeatherPackJson>(PackPaths.StrategicWeather(packFolder, mapId)),
            RoadRail = RoadRailSidesReader.Read(packFolder, mapId, resolutions.Tactical),
        };
        return Build(sources, homes);
    }

    /// <summary>Builds a map from parsed packs.</summary>
    /// <remarks>
    /// <para>Purpose: Checks each pack, classifies every tactical cell, counts the terrain and features for each parent, and gives each strategic hex its stored terrain.</para>
    /// <para>When to use: By <see cref="Load"/> and by tests that write small packs in code.</para>
    /// <para>Expected outcome: The map.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A pack fails a check, a cell is repeated or a record is missing.</exception>
    /// <param name="sources">The parsed packs.</param>
    /// <param name="homes">The home regions.</param>
    internal static GameMap Build(MapSources sources, ImmutableArray<HomeRegion> homes)
    {
        MapProfile profile = sources.Profile;
        string label = profile.Id;
        CheckPacks(sources);
        ImmutableArray<HexCell> strategicCells = [.. sources.Hexes.Select(hex => hex.Cell)];
        Dictionary<HexCell, Accumulator> parents = strategicCells.ToDictionary(cell => cell, _ => new Accumulator());
        var tactical = new Dictionary<HexCell, TacticalCell>(sources.Tactical.Records.Length);
        foreach (MetadataRecordJson record in sources.Tactical.Records)
        {
            HexCell cell = PackChecks.Cell($"{label} tactical metadata", record.H3Index, profile.Resolutions.Tactical);
            HexCell parent = profile.Resolutions.StrategicParentCell(cell);
            if (!parents.TryGetValue(parent, out Accumulator? accumulator))
            {
                throw new InvalidDataException($"{label}: the tactical cell {cell} belongs to {parent}, which is not on the map.");
            }

            var found = new TacticalCell(
                TerrainClassifier.Classify(record, NoDataFallback),
                TerrainClassifier.IsUrban(record, profile.Scaleranks.UrbanOverlay),
                TerrainClassifier.HasMajorAirport(record, profile.Scaleranks.Airport),
                TerrainClassifier.HasMajorSeaport(record, profile.Scaleranks.Seaport));
            if (!tactical.TryAdd(cell, found))
            {
                throw new InvalidDataException($"{label}: the tactical cell {cell} appears twice.");
            }

            accumulator.Add(found, TerrainClassifier.IsMountain(record));
        }

        Dictionary<HexCell, MetadataRecordJson> strategicRecords = sources.Strategic.Records.ToDictionary(record => PackChecks.Cell(label, record.H3Index, profile.Resolutions.Strategic));
        Dictionary<HexCell, LandMassRecordJson> landMassRecords = sources.LandMass.Records.ToDictionary(record => PackChecks.Cell(label, record.H3Index, profile.Resolutions.Strategic));
        ImmutableSortedDictionary<HexCell, StrategicHex>.Builder hexMap = ImmutableSortedDictionary.CreateBuilder<HexCell, StrategicHex>();
        foreach (RegionHex hex in sources.Hexes)
        {
            Accumulator parent = parents[hex.Cell];
            LandMassRecordJson landRecord = landMassRecords[hex.Cell];
            var landMass = new LandMass(landRecord.WaterPct, landRecord.ContinentIds, landRecord.IslandIds);
            TerrainKind classified = parent.Total == 0 ? TerrainClassifier.Classify(strategicRecords[hex.Cell], NoDataFallback) : parent.Dominant();
            hexMap.Add(hex.Cell, new StrategicHex(hex.Cell, StoredKind(classified, landMass, sources.PassageCells.Contains(hex.Cell)), hex.Role, landMass, parent.Infrastructure())
            {
                Traits = parent.Traits(),
            });
        }

        ImmutableSortedDictionary<HexCell, StrategicHex> withSea = WithSeaAccess(hexMap.ToImmutable());

        FrozenDictionary<HexCell, BirthCountry> countries = sources.StrategicNaming is { } strategicNames && sources.TacticalNaming is { } tacticalNames
            ? BirthCountries.Build(strategicNames, tacticalNames)
            : FrozenDictionary<HexCell, BirthCountry>.Empty;
        FrozenDictionary<HexCell, OriginArea> areas = OriginAreas.Build(sources.OriginUnits, sources.OriginCatalog);
        return new GameMap(profile, homes, withSea, tactical.ToFrozenDictionary(), countries, areas)
        {
            Weather = WeatherYears.Build(sources.Weather, label, profile.Resolutions.Strategic),
            Places = sources.StrategicNaming is { } placeNames ? HexPlaces.Build(placeNames) : FrozenDictionary<HexCell, HexPlace>.Empty,
            MajorityAreas = MajorityAreas.Build(profile, countries, areas),
            MajorityCountries = MajorityAreas.BuildCountries(profile, countries),
            FeatureCells = FeatureCellIndex.Build(tactical, profile.Resolutions),
            RoadSides = sources.RoadRail.Road,
            RailSides = sources.RoadRail.Rail,
            CityNames = sources.TacticalNaming is { } namedCells ? Maps.CityNames.Build(namedCells, profile.Scaleranks.CityLabel) : FrozenDictionary<HexCell, string>.Empty,
        };
    }

    /// <summary>Checks the headers, the water shares and that the packs cover exactly the map's hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the same header checks to the strategic metadata, tactical metadata and land mass packs.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Returns when the packs fit.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">A header is wrong, a water share is outside 0 to 100, or a pack misses or repeats a hex.</exception>
    /// <param name="sources">The parsed packs.</param>
    private static void CheckPacks(MapSources sources)
    {
        MapResolutions resolutions = sources.Profile.Resolutions;
        string id = sources.Profile.Id;
        PackChecks.Envelope($"{id} strategic metadata", new PackHeader(sources.Strategic.SchemaVersion, sources.Strategic.Resolution, sources.Strategic.RecordCount, sources.Strategic.Records.Length), DataSchema, resolutions.Strategic);
        PackChecks.Envelope($"{id} tactical metadata", new PackHeader(sources.Tactical.SchemaVersion, sources.Tactical.Resolution, sources.Tactical.RecordCount, sources.Tactical.Records.Length), DataSchema, resolutions.Tactical);
        PackChecks.Envelope($"{id} land mass", new PackHeader(sources.LandMass.SchemaVersion, sources.LandMass.Resolution, sources.LandMass.RecordCount, sources.LandMass.Records.Length), DataSchema, resolutions.Strategic);
        HashSet<HexCell> expected = [.. sources.Hexes.Select(hex => hex.Cell)];
        if (expected.Count != sources.Hexes.Length)
        {
            throw new InvalidDataException($"{id}: the map lists a hex twice.");
        }

        CheckCover($"{id} strategic metadata", expected, PackChecks.DistinctCells($"{id} strategic metadata", sources.Strategic.Records.Select(record => record.H3Index), resolutions.Strategic));
        CheckCover($"{id} land mass", expected, PackChecks.DistinctCells($"{id} land mass", sources.LandMass.Records.Select(record => record.H3Index), resolutions.Strategic));
        foreach (LandMassRecordJson record in sources.LandMass.Records.Where(record => record.WaterPct is < 0 or > 100 || double.IsNaN(record.WaterPct)))
        {
            throw new InvalidDataException($"{id} land mass: water_pct {record.WaterPct} of {record.H3Index} is outside 0 to 100.");
        }
    }

    /// <summary>Checks that a pack's cells are exactly the map's.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a cell that is not on the map, and a hex that the pack misses.</para>
    /// <para>When to use: By <see cref="CheckPacks"/>.</para>
    /// <para>Expected outcome: Returns when the cells match.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The cells differ.</exception>
    /// <param name="label">The map and pack, for messages.</param>
    /// <param name="expected">The map's strategic cells.</param>
    /// <param name="cells">The cells in the pack.</param>
    private static void CheckCover(string label, HashSet<HexCell> expected, HashSet<HexCell> cells)
    {
        HexCell[] extra = [.. cells.Except(expected).Order()];
        if (extra.Length > 0)
        {
            throw new InvalidDataException($"{label}: {extra[0]} is not on the map.");
        }

        if (cells.Count != expected.Count)
        {
            throw new InvalidDataException($"{label}: {expected.Count - cells.Count} hexes of the map are missing.");
        }
    }

    /// <summary>Reads a naming pack and checks its header and cells.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the zip and applies the header checks for schema 1.2.0, and refuses a cell that appears twice.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: The parsed pack.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The pack is unreadable or fails a check.</exception>
    /// <param name="path">The path of the zip.</param>
    /// <param name="label">The pack name for messages.</param>
    /// <param name="resolution">The grid resolution of the pack.</param>
    internal static NamingPackJson ReadNaming(string path, string label, int resolution)
    {
        NamingPackJson pack = PackReader.Read<NamingPackJson>(path);
        PackChecks.Envelope(label, new PackHeader(pack.SchemaVersion, pack.Resolution, pack.RecordCount, pack.Records.Length), "1.2.0", resolution);
        PackChecks.DistinctCells(label, pack.Records.Select(record => record.H3Index), resolution);
        return pack;
    }

    /// <summary>Marks every hex that has water or coast in it or next to it.</summary>
    /// <remarks>
    /// <para>Purpose: A hex has sea access when it, or a neighbor on the map, has the stored kind water or coastal. This needs the kinds of all hexes, so it runs after them.</para>
    /// <para>When to use: By <see cref="Build"/>, once the hexes exist.</para>
    /// <para>Expected outcome: The same hexes with <see cref="StrategicHex.HasSeaAccess"/> set where it applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes before the pass.</param>
    private static ImmutableSortedDictionary<HexCell, StrategicHex> WithSeaAccess(ImmutableSortedDictionary<HexCell, StrategicHex> hexes)
    {
        ImmutableSortedDictionary<HexCell, StrategicHex>.Builder result = hexes.ToBuilder();
        foreach (StrategicHex hex in hexes.Values)
        {
            if (HexTraitRules.HasSeaAccess(hex.Cell, other => hexes.TryGetValue(other, out StrategicHex? near) ? near.Terrain : null))
            {
                result[hex.Cell] = hex with { HasSeaAccess = true };
            }
        }

        return result.ToImmutable();
    }

    /// <summary>Gives the terrain that a strategic hex is stored with.</summary>
    /// <remarks>
    /// <para>Purpose: A water hex becomes coastal when it has a continent or island and less than 85 percent water. Then a naval passage hex that is neither water nor coastal becomes coastal.</para>
    /// <para>When to use: By <see cref="Build"/> for each hex.</para>
    /// <para>Expected outcome: The stored kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="classified">The dominant kind of the hex's tactical cells.</param>
    /// <param name="landMass">The hex's land mass data.</param>
    /// <param name="isPassage">Whether the hex is in a naval passage.</param>
    internal static TerrainKind StoredKind(TerrainKind classified, LandMass landMass, bool isPassage)
    {
        TerrainKind stored = classified;
        bool occupiable = !landMass.ContinentIds.IsEmpty || !landMass.IslandIds.IsEmpty;
        if (classified == TerrainKind.Water && occupiable && landMass.WaterPercent < LandMaxWaterPercent)
        {
            stored = TerrainKind.Coastal;
        }

        return isPassage && stored is not (TerrainKind.Water or TerrainKind.Coastal) ? TerrainKind.Coastal : stored;
    }

    /// <summary>Counts the tactical cells of one strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Holds a count for each terrain kind and for each kind of feature.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The dominant kind and the infrastructure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Accumulator
    {
        /// <summary>The number of cells of each terrain kind.</summary>
        /// <remarks>
        /// <para>Purpose: Indexed by the kind's number, and the kinds are in alphabetical order.</para>
        /// <para>When to use: By <see cref="Add"/> and <see cref="Dominant"/>.</para>
        /// <para>Expected outcome: Eight counts.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly int[] _kindCounts = new int[Enum.GetValues<TerrainKind>().Length];

        /// <summary>The urban cells counted so far.</summary>
        /// <remarks>
        /// <para>Purpose: Part of the hex's infrastructure.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: A count.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int _urban;

        /// <summary>The airport cells counted so far.</summary>
        /// <remarks>
        /// <para>Purpose: Part of the hex's infrastructure.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: A count.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int _airports;

        /// <summary>The seaport cells counted so far.</summary>
        /// <remarks>
        /// <para>Purpose: Part of the hex's infrastructure.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: A count.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int _seaports;

        /// <summary>The cells that pass the mountain test.</summary>
        /// <remarks>
        /// <para>Purpose: Part of the hex's movement traits. A cell of any kind can pass it.</para>
        /// <para>When to use: By <see cref="Add"/> and <see cref="Traits"/>.</para>
        /// <para>Expected outcome: A count.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int _mountain;

        /// <summary>The number of cells counted.</summary>
        /// <remarks>
        /// <para>Purpose: Tells whether the hex has any tactical cells.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: A count.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Total { get; private set; }

        /// <summary>Counts one cell.</summary>
        /// <remarks>
        /// <para>Purpose: Adds the cell's terrain and features.</para>
        /// <para>When to use: By <see cref="Build"/> for each tactical cell.</para>
        /// <para>Expected outcome: The counts grow.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="cell">The classified cell.</param>
        /// <param name="isMountain">Whether the cell's metadata passes the mountain test, which only the metadata record can answer.</param>
        public void Add(TacticalCell cell, bool isMountain)
        {
            _kindCounts[(int)cell.Terrain]++;
            _mountain += isMountain && cell.Terrain != TerrainKind.Water ? 1 : 0;
            _urban += cell.IsUrban ? 1 : 0;
            _airports += cell.IsAirport ? 1 : 0;
            _seaports += cell.IsSeaport ? 1 : 0;
            Total++;
        }

        /// <summary>Gives the terrain that most cells have.</summary>
        /// <remarks>
        /// <para>Purpose: Takes the first kind with the highest count, and the kinds are in alphabetical order, so a tie goes to the name that sorts first.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: The dominant kind.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public TerrainKind Dominant()
        {
            int best = 0;
            for (int index = 1; index < _kindCounts.Length; index++)
            {
                best = _kindCounts[index] > _kindCounts[best] ? index : best;
            }

            return (TerrainKind)best;
        }

        /// <summary>Gives the infrastructure counts.</summary>
        /// <remarks>
        /// <para>Purpose: Returns the urban, airport and seaport cell counts.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: The counts.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HexInfrastructure Infrastructure() => new(_urban, _airports, _seaports);

        /// <summary>Gives the movement traits of the hex.</summary>
        /// <remarks>
        /// <para>Purpose: Counts the land cells as every cell that is not water, and applies <see cref="HexTraitRules"/>.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: The traits.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HexTraits Traits() =>
            HexTraitRules.Traits(Total - _kindCounts[(int)TerrainKind.Water], _mountain, _kindCounts[(int)TerrainKind.Arctic], _urban);
    }
}
