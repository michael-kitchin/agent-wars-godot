using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Ports the cases of the reference's majority country test, and checks the loaded packs.</summary>
/// <remarks>
/// <para>Purpose: Guards the area that each strategic hex belongs to.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The most common area wins, a tie goes to the lowest text, and a hex without areas has no entry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MajorityAreasTests
{
    /// <summary>Builds the majority of a hex from the names of its first tactical cells.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the global map rule on the test map with chosen country names.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The map's majority dictionary and the parent hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The country name of each tactical cell, in order.</param>
    private static (IReadOnlyDictionary<HexCell, string> Majority, HexCell Parent) Build(params string[] names)
    {
        GameMap map = TestMaps.Create();
        HexCell parent = map.Hexes.Values.First(hex => hex.Role == HexRole.MemberLand).Cell;
        HexCell[] children = [.. map.TacticalCells.Keys.Where(cell => map.Profile.Resolutions.StrategicParentCell(cell) == parent).Order()];
        var countries = names.Select((name, index) => (children[index], new BirthCountry(name, null))).ToDictionary();
        MapProfile global = map.Profile with { Id = MapCatalog.GlobalId };
        return (MajorityAreas.Build(global, countries, new Dictionary<HexCell, OriginArea>()), parent);
    }

    /// <summary>The country with the most cells wins its hex.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the count.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Spain beats France two to one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCountryWithTheMostCellsWins()
    {
        (IReadOnlyDictionary<HexCell, string> majority, HexCell parent) = Build("France", "Spain", "Spain");
        Assert.Equal("Spain", majority[parent]);
    }

    /// <summary>A tie goes to the name that sorts first.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the tie rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: France beats Spain at one each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATieGoesToTheLowestName()
    {
        (IReadOnlyDictionary<HexCell, string> majority, HexCell parent) = Build("Spain", "France");
        Assert.Equal("France", majority[parent]);
    }

    /// <summary>A hex with no counted cells has no entry.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the dictionary holds only hexes with areas.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One entry for one named cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexWithoutCountedCellsHasNoEntry()
    {
        (IReadOnlyDictionary<HexCell, string> majority, _) = Build("France");
        Assert.Single(majority);
    }

    /// <summary>Western Europe counts origin areas by ID and the global map counts countries by name.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that both loaded maps fill the dictionary.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Entries for land hexes, all of which are on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LoadedMapsHaveMajorities()
    {
        foreach (string mapId in new[] { "global", "western_europe" })
        {
            GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
            Assert.NotEmpty(map.MajorityAreas);
            Assert.All(map.MajorityAreas.Keys, cell => Assert.True(map.Hexes.ContainsKey(cell)));
        }
    }
}
