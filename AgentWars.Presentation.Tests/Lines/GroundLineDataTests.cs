using System.IO.Compression;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Lines;

/// <summary>Tests the loading of a map's lines.</summary>
/// <remarks>
/// <para>Purpose: Proves that both main maps load with the planned numbers, that all 24 maps load, and that a missing or damaged pack behaves as promised.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The planned counts, no failure on any map, and the two pack faults handled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GroundLineDataTests
{
    /// <summary>The global map has the planned roads and railways.</summary>
    /// <remarks>
    /// <para>Purpose: The counts of the committed pack.</para>
    /// <para>When to use: Run it after the pack changes.</para>
    /// <para>Expected outcome: 15,746 roads and 2,845 railways, and borders of all four kinds that have lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGlobalMapLoadsThePlannedNumbers()
    {
        GroundLineData data = GroundLineData.Load(PackFolder.Root(), MapCatalog.GlobalId);

        Assert.Equal(15746, data.Of(GroundLineKind.Road).Count());
        Assert.Equal(2845, data.Of(GroundLineKind.Railway).Count());
        Assert.NotEmpty(data.Of(GroundLineKind.NationalBorder));
        Assert.NotEmpty(data.Of(GroundLineKind.StateBorder));
        Assert.Empty(data.Of(GroundLineKind.DisputedStateBorder));
    }

    /// <summary>Western Europe has the planned roads and railways.</summary>
    /// <remarks>
    /// <para>Purpose: The counts of the committed region pack.</para>
    /// <para>When to use: Run it after the pack changes.</para>
    /// <para>Expected outcome: 1,734 roads and 2,692 railways.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WesternEuropeLoadsThePlannedNumbers()
    {
        GroundLineData data = GroundLineData.Load(PackFolder.Root(), "western_europe");

        Assert.Equal(1734, data.Of(GroundLineKind.Road).Count());
        Assert.Equal(2692, data.Of(GroundLineKind.Railway).Count());
    }

    /// <summary>Every map of the catalog loads and has roads and railways.</summary>
    /// <remarks>
    /// <para>Purpose: The catalog's IDs name the 24 maps. The folder <c>regions/qa</c> is not a map and is not read.</para>
    /// <para>When to use: Run it after the packs change.</para>
    /// <para>Expected outcome: Every map has lines of the kinds road and railway.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllMapsLoadWithRoadsAndRailways()
    {
        Assert.Equal(24, MapCatalog.Ids.Length);
        foreach (string id in MapCatalog.Ids)
        {
            GroundLineData data = GroundLineData.Load(PackFolder.Root(), id);
            Assert.True(data.Of(GroundLineKind.Road).Any(), $"{id} has no roads");
            Assert.True(data.Of(GroundLineKind.Railway).Any(), $"{id} has no railways");
        }
    }

    /// <summary>A missing pack gives no lines of its kind.</summary>
    /// <remarks>
    /// <para>Purpose: An older export may lack a pack, and the map must still draw.</para>
    /// <para>When to use: Run it after changing the loader.</para>
    /// <para>Expected outcome: An empty folder gives no lines and no exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingPackGivesNoLines()
    {
        string folder = Directory.CreateTempSubdirectory("lines").FullName;
        try
        {
            Assert.Empty(GroundLineData.Load(folder, MapCatalog.GlobalId).Lines);
            Assert.Empty(GroundLineData.Load(folder, "western_europe").Lines);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>A damaged pack fails and names the pack.</summary>
    /// <remarks>
    /// <para>Purpose: A pack that is there but cannot be read is a fault, not a map without roads.</para>
    /// <para>When to use: Run it after changing the loader.</para>
    /// <para>Expected outcome: An <see cref="InvalidDataException"/> with the pack's file name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADamagedPackFailsAndNamesThePack()
    {
        string folder = Directory.CreateTempSubdirectory("lines").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "terrain_res4_road_rail_vectors.json.zip"), "not a zip");
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => GroundLineData.Load(folder, MapCatalog.GlobalId));
            Assert.Contains("terrain_res4_road_rail_vectors.json.zip", error.Message, StringComparison.Ordinal);

            string vectors = Path.Combine(folder, "basemap", "vectors");
            Directory.CreateDirectory(vectors);
            File.Delete(Path.Combine(folder, "terrain_res4_road_rail_vectors.json.zip"));
            using (ZipArchive zip = ZipFile.Open(Path.Combine(vectors, "admin_borders.json.zip"), ZipArchiveMode.Create))
            {
                using var writer = new StreamWriter(zip.CreateEntry("admin_borders.json").Open());
                writer.Write("""{"schema_version":"9.9.9","kind":"admin_borders","quantum_deg":0.00001,"groups":[]}""");
            }

            InvalidDataException borders = Assert.Throws<InvalidDataException>(() => GroundLineData.Load(folder, MapCatalog.GlobalId));
            Assert.Contains("admin_borders.json.zip", borders.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
