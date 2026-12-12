using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests that the map loader refuses a damaged pack.</summary>
/// <remarks>
/// <para>Purpose: Builds small packs in code and checks that each wrong schema, count, duplicate and gap is named.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: An InvalidDataException that names the problem.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapLoadingRefusalTests
{
    /// <summary>The strategic hex that the small packs describe.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every test the same cell.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A valid resolution 3 cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Cell = HexCell.Parse("83391afffffffff");

    /// <summary>Makes a dry strategic record for the cell.</summary>
    /// <remarks>
    /// <para>Purpose: The base of the small packs.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A record with land cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MetadataRecordJson Strategic() => TerrainClassifierTests.Dry(Cell);

    /// <summary>Makes a dry tactical record for a child of the cell.</summary>
    /// <remarks>
    /// <para>Purpose: The base of the small packs.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A record with land cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MetadataRecordJson Child(int index) => TerrainClassifierTests.Dry(HexGrid.Children(Cell, 6)[index]);

    /// <summary>A wrong schema version is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The metadata schema must be exactly 2.0.0.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error that names the schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWrongSchemaIsRefused()
    {
        MapSources sources = TerrainClassifierTests.Sources(Cell, [Child(0)], Strategic());
        sources = sources with { Strategic = sources.Strategic with { SchemaVersion = "1.0.0" } };

        Assert.Contains("schema_version 1.0.0", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(sources, [])).Message, StringComparison.Ordinal);
    }

    /// <summary>A wrong record count, a wrong resolution and an empty pack are refused.</summary>
    /// <remarks>
    /// <para>Purpose: The header must match the records.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWrongCountResolutionOrEmptyPackIsRefused()
    {
        MapSources sources = TerrainClassifierTests.Sources(Cell, [Child(0)], Strategic());

        Assert.Contains("record_count", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(sources with { Tactical = sources.Tactical with { RecordCount = 2 } }, [])).Message, StringComparison.Ordinal);
        Assert.Contains("resolution", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(sources with { Tactical = sources.Tactical with { Resolution = 5 } }, [])).Message, StringComparison.Ordinal);
        Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(sources with { Tactical = sources.Tactical with { RecordCount = 0, Records = [] } }, []));
    }

    /// <summary>A repeated tactical cell is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Each cell may appear once.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error that says the cell appears twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADuplicateCellIsRefused()
    {
        MapSources sources = TerrainClassifierTests.Sources(Cell, [Child(0), Child(0)], Strategic());

        Assert.Contains("appears twice", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(sources, [])).Message, StringComparison.Ordinal);
    }

    /// <summary>A land mass pack that misses a hex is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The packs must cover exactly the map's hexes.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error that says hexes are missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingLandMassHexIsRefused()
    {
        MapSources sources = TerrainClassifierTests.Sources(Cell, [Child(0)], Strategic());
        MapSources missing = sources with { LandMass = sources.LandMass with { Records = [new LandMassRecordJson(HexCell.Parse("8339adfffffffff").ToString(), 10, [], [])] } };

        Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(missing, []));
    }

    /// <summary>A tactical cell whose parent is not on the map, and a water share outside 0 to 100, are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Both are damaged data.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOrphanCellAndABadWaterShareAreRefused()
    {
        MapSources orphan = TerrainClassifierTests.Sources(Cell, [TerrainClassifierTests.Dry(HexGrid.Children(HexCell.Parse("8339adfffffffff"), 6)[0])], Strategic());
        MapSources water = TerrainClassifierTests.Sources(Cell, [Child(0)], Strategic());
        water = water with { LandMass = water.LandMass with { Records = [new LandMassRecordJson(Cell.ToString(), 101, [], [])] } };

        Assert.Contains("not on the map", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(orphan, [])).Message, StringComparison.Ordinal);
        Assert.Contains("outside 0 to 100", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(water, [])).Message, StringComparison.Ordinal);
    }

    /// <summary>An unknown map ID is refused before any file is touched.</summary>
    /// <remarks>
    /// <para>Purpose: A wrong ID must not become part of a path.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ArgumentException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownMapIsRefusedBeforeAnyFileIsRead() =>
        Assert.Throws<ArgumentException>(() => GameMapLoader.Load(Path.Combine(Path.GetTempPath(), "no-packs"), "../global"));

    /// <summary>A missing pack names the file.</summary>
    /// <remarks>
    /// <para>Purpose: The error holds the file name and not the whole path.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An InvalidDataException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingPackNamesTheFile()
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => GameMapLoader.Load(Path.Combine(Path.GetTempPath(), "no-packs"), "global"));

        Assert.Contains("no-packs/terrain_res1_naming.json.zip", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Path.GetTempPath(), error.Message, StringComparison.Ordinal);
    }

    /// <summary>A file that is not a zip is refused with its folder and name.</summary>
    /// <remarks>
    /// <para>Purpose: The zip library's own error does not say which file is damaged.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error that names the file and keeps the original error inside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADamagedZipNamesTheFile()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("agent-wars-packs-");
        try
        {
            string path = Path.Combine(folder.FullName, "broken.json.zip");
            File.WriteAllText(path, "this is not a zip");

            InvalidDataException error = Assert.Throws<InvalidDataException>(() => PackReader.Read<NamingPackJson>(path));

            Assert.Contains(folder.Name + "/broken.json.zip", error.Message, StringComparison.Ordinal);
            Assert.NotNull(error.InnerException);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>A record of another grid, and a repeated cell, are refused.</summary>
    /// <remarks>
    /// <para>Purpose: A finer cell would be counted under its parent, and a second record would replace the first.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error that names the resolution, and one that names the repeated cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACellOfAnotherGridOrARepeatedCellIsRefused()
    {
        MapSources finer = TerrainClassifierTests.Sources(Cell, [TerrainClassifierTests.Dry(HexGrid.Children(Cell, 7)[0])], Strategic());

        Assert.Contains("resolution 6", Assert.Throws<InvalidDataException>(() => GameMapLoader.Build(finer, [])).Message, StringComparison.Ordinal);
        Assert.Contains("appears twice", Assert.Throws<InvalidDataException>(() =>
            PackChecks.DistinctCells("sample", [Cell.ToString(), Cell.ToString()], 3)).Message, StringComparison.Ordinal);
    }
}
