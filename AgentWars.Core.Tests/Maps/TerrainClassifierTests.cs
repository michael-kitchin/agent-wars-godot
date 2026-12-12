using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the terrain classifier and the stored terrain rules.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's classifier tests, the stored strategic terrain cases and the naval passage rule.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each rule gives the reference's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TerrainClassifierTests
{
    /// <summary>Makes a record with no land cover, as the reference's tests do.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a base to change.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A dry record whose means are null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MetadataRecordJson Row() => new() { H3Index = "81003ffffffffff", AllWater = false, IntersectsWater = false, WaterEdges = 0 };

    /// <summary>Makes a record that has land cover data, all zero.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change one value.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A dry record whose means are zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MetadataRecordJson Covered(bool allWater = false, bool intersectsWater = false, int waterEdges = 0, double forest = 0, double desert = 0, double arctic = 0) =>
        Row() with { AllWater = allWater, IntersectsWater = intersectsWater, WaterEdges = waterEdges, ArcticMean = arctic, ForestMean = forest, DesertMean = desert };

    /// <summary>Makes a dry record with zero land cover for a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The base of the small packs, here and in the refusal tests.</para>
    /// <para>When to use: When a test builds a map from records.</para>
    /// <para>Expected outcome: A record that is classified as plains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell that the record describes.</param>
    internal static MetadataRecordJson Dry(HexCell cell) => Covered() with { H3Index = cell.ToString() };

    /// <summary>A record with no land cover takes the no-data fallback before any water rule.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tests this with a coastal record and the fallback desert.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fallback kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EmptyLandCoverIsNoDataBeforeCoastal() =>
        Assert.Equal(TerrainKind.Desert, TerrainClassifier.Classify(Row() with { IntersectsWater = true, WaterEdges = 3 }, TerrainKind.Desert));

    /// <summary>All water with land cover is water.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's in-water case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllWaterIsWater() =>
        Assert.Equal(TerrainKind.Water, TerrainClassifier.Classify(Covered(allWater: true, intersectsWater: true), TerrainKind.Water));

    /// <summary>Two or fewer water edges is wetlands, and three or more is coastal.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's water relation cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Wetlands and coastal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaterEdgesDecideWetlandsOrCoastal()
    {
        Assert.Equal(TerrainKind.Wetlands, TerrainClassifier.Classify(Covered(intersectsWater: true, waterEdges: 2), TerrainKind.Water));
        Assert.Equal(TerrainKind.Coastal, TerrainClassifier.Classify(Covered(intersectsWater: true, waterEdges: 3), TerrainKind.Water));
    }

    /// <summary>The interior rules run in the order arctic, forest, mountain, desert, plains.</summary>
    /// <remarks>
    /// <para>Purpose: Each threshold is inclusive, and a null relief value fails its own test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first rule that fits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InteriorRulesRunInOrder()
    {
        Assert.Equal(TerrainKind.Forest, TerrainClassifier.Classify(Covered(forest: 40), TerrainKind.Water));
        Assert.Equal(TerrainKind.Arctic, TerrainClassifier.Classify(Covered(arctic: 26, forest: 90), TerrainKind.Water));
        Assert.Equal(TerrainKind.Forest, TerrainClassifier.Classify(Covered(forest: 38, desert: 90), TerrainKind.Water));
        Assert.Equal(TerrainKind.Mountain, TerrainClassifier.Classify(Covered(desert: 90) with { TriMean = 24 }, TerrainKind.Water));
        Assert.Equal(TerrainKind.Mountain, TerrainClassifier.Classify(Covered() with { SlopeMean = 5, ElevationMax = 700 }, TerrainKind.Water));
        Assert.Equal(TerrainKind.Plains, TerrainClassifier.Classify(Covered() with { SlopeMean = 5, ElevationMax = 699 }, TerrainKind.Water));
        Assert.Equal(TerrainKind.Plains, TerrainClassifier.Classify(Covered() with { SlopeMean = 5 }, TerrainKind.Water));
        Assert.Equal(TerrainKind.Desert, TerrainClassifier.Classify(Covered(desert: 28), TerrainKind.Water));
        Assert.Equal(TerrainKind.Plains, TerrainClassifier.Classify(Covered(forest: 10), TerrainKind.Water));
    }

    /// <summary>The urban overlay needs a scalerank from 0 to the map's limit and an intersecting or full cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the urban override, the full water and the scalerank gate cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Urban only inside the gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UrbanOverlayHonorsTheScalerankGate()
    {
        MetadataRecordJson inside = Covered(forest: 10) with { UrbanByScalerank = [new UrbanRowJson(5, false, true)] };
        MetadataRecordJson outside = inside with { UrbanByScalerank = [new UrbanRowJson(6, false, true)] };
        MetadataRecordJson full = inside with { UrbanByScalerank = [new UrbanRowJson(4, true, false)] };
        MetadataRecordJson water = Covered(allWater: true, intersectsWater: true) with { UrbanByScalerank = [new UrbanRowJson(4, true, true)] };
        MetadataRecordJson negative = inside with { UrbanByScalerank = [new UrbanRowJson(-1, true, true)] };

        Assert.Equal(TerrainKind.Plains, TerrainClassifier.Classify(inside, TerrainKind.Water));
        Assert.True(TerrainClassifier.IsUrban(inside, 5));
        Assert.False(TerrainClassifier.IsUrban(outside, 5));
        Assert.True(TerrainClassifier.IsUrban(full, 5));
        Assert.True(TerrainClassifier.IsUrban(water, 5));
        Assert.Equal(TerrainKind.Water, TerrainClassifier.Classify(water, TerrainKind.Water));
        Assert.False(TerrainClassifier.IsUrban(negative, 5));
        Assert.False(TerrainClassifier.IsUrban(Row(), 5));
    }

    /// <summary>Airports and seaports count only above 0 and inside the scalerank gate.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the major infrastructure gates.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MajorInfrastructureGates()
    {
        MetadataRecordJson Airport(int scalerank, int count) => Row() with { AirportCountByScalerank = [new ScalerankCountJson(scalerank, count)] };
        Assert.False(TerrainClassifier.HasMajorAirport(Airport(8, 1), 5));
        Assert.False(TerrainClassifier.HasMajorAirport(Airport(6, 1), 5));
        Assert.True(TerrainClassifier.HasMajorAirport(Airport(5, 1), 5));
        Assert.False(TerrainClassifier.HasMajorAirport(Airport(5, 0), 5));
        Assert.False(TerrainClassifier.HasMajorSeaport(Row() with { SeaportCountByScalerank = [new ScalerankCountJson(-1, 1)] }, 5));
        Assert.True(TerrainClassifier.HasMajorSeaport(Row() with { SeaportCountByScalerank = [new ScalerankCountJson(5, 2), new ScalerankCountJson(9, 1)] }, 5));
        Assert.False(TerrainClassifier.HasMajorSeaport(Row(), 5));
    }

    /// <summary>A water hex with a continent and less than 85 percent water is stored as coastal.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the stored strategic terrain cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoredKindTurnsLandWaterIntoCoastal()
    {
        static LandMass Mass(double water, int[]? continents = null, int[]? islands = null) => new(water, [.. continents ?? []], [.. islands ?? []]);
        Assert.Equal(TerrainKind.Plains, GameMapLoader.StoredKind(TerrainKind.Plains, Mass(10, [1]), false));
        Assert.Equal(TerrainKind.Coastal, GameMapLoader.StoredKind(TerrainKind.Water, Mass(39.7, [1]), false));
        Assert.Equal(TerrainKind.Water, GameMapLoader.StoredKind(TerrainKind.Water, Mass(85, [1]), false));
        Assert.Equal(TerrainKind.Water, GameMapLoader.StoredKind(TerrainKind.Water, Mass(40), false));
        Assert.Equal(TerrainKind.Coastal, GameMapLoader.StoredKind(TerrainKind.Water, Mass(40, null, [7]), false));
    }

    /// <summary>A naval passage hex that is neither water nor coastal becomes coastal.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the passage rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PassageHexesBecomeCoastal()
    {
        var mass = new LandMass(10, [1], []);
        foreach (TerrainKind kind in new[] { TerrainKind.Desert, TerrainKind.Forest, TerrainKind.Plains, TerrainKind.Wetlands, TerrainKind.Mountain })
        {
            Assert.Equal(TerrainKind.Coastal, GameMapLoader.StoredKind(kind, mass, true));
            Assert.Equal(kind, GameMapLoader.StoredKind(kind, mass, false));
        }

        Assert.Equal(TerrainKind.Water, GameMapLoader.StoredKind(TerrainKind.Water, new LandMass(100, [], []), true));
        Assert.Equal(TerrainKind.Coastal, GameMapLoader.StoredKind(TerrainKind.Coastal, mass, true));
        Assert.Equal(TerrainKind.Water, GameMapLoader.StoredKind(TerrainKind.Water, new LandMass(100, [], []), false));
    }

    /// <summary>The terrain kinds are in alphabetical order of their names.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic tie rule relies on it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Sorted names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KindsAreInAlphabeticalOrder()
    {
        string[] names = [.. Enum.GetValues<TerrainKind>().Select(TerrainKindNames.Of)];
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
    }

    /// <summary>A hex with no tactical cells is classified from its own record.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fallback for an empty parent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The kind of the strategic record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AParentWithoutChildrenUsesItsOwnRecord()
    {
        HexCell cell = HexCell.Parse("83391afffffffff");
        HexCell other = HexCell.Parse("8339adfffffffff");
        MapSources sources = Sources(other, [Dry(HexGrid.Children(other, 6)[0])], Dry(other));
        sources = sources with
        {
            Hexes = [.. sources.Hexes, new RegionHex(cell, HexRole.MemberLand, "a")],
            Strategic = sources.Strategic with { RecordCount = 2, Records = [.. sources.Strategic.Records, Covered(forest: 50) with { H3Index = cell.ToString() }] },
            LandMass = sources.LandMass with { RecordCount = 2, Records = [.. sources.LandMass.Records, new LandMassRecordJson(cell.ToString(), 10, [1], [])] },
        };

        GameMap map = GameMapLoader.Build(sources, []);

        Assert.Equal(TerrainKind.Forest, map.Hexes[cell].Terrain);
    }

    /// <summary>The dominant kind is the one most children have, and a tie goes to the name that sorts first.</summary>
    /// <remarks>
    /// <para>Purpose: Counts children of mixed kinds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Plains for the majority, desert for a tie.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDominantChildKindWins()
    {
        HexCell cell = HexCell.Parse("83391afffffffff");
        ImmutableArray<HexCell> children = HexGrid.Children(cell, 6);
        MetadataRecordJson Child(int index, double forest, double desert) => Covered(forest: forest, desert: desert) with { H3Index = children[index].ToString() };
        MapSources majority = Sources(cell, [Child(0, 0, 0), Child(1, 0, 0), Child(2, 50, 0)], Covered() with { H3Index = cell.ToString() });
        MapSources tie = Sources(cell, [Child(0, 0, 50), Child(1, 50, 0)], Covered() with { H3Index = cell.ToString() });

        Assert.Equal(TerrainKind.Plains, GameMapLoader.Build(majority, []).Hexes[cell].Terrain);
        Assert.Equal(TerrainKind.Desert, GameMapLoader.Build(tie, []).Hexes[cell].Terrain);
    }

    /// <summary>Makes the packs of a map with one strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the refusal tests a valid base.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Sources that build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static MapSources Sources(HexCell cell, MetadataRecordJson[] children, MetadataRecordJson strategic)
    {
        var profile = new MapProfile("western_europe", "Test", new MapResolutions(3, 6), MapCatalog.Global.Rules, MapCatalog.Global.Scaleranks, 4);
        return new MapSources
        {
            Profile = profile,
            Hexes = [new RegionHex(cell, HexRole.MemberLand, "a")],
            Strategic = new MetadataPackJson("2.0.0", 3, 1, [strategic]),
            Tactical = new MetadataPackJson("2.0.0", 6, children.Length, [.. children]),
            LandMass = new LandMassPackJson("2.0.0", 3, 1, [new LandMassRecordJson(cell.ToString(), 10, [1], [])]),
        };
    }
}
