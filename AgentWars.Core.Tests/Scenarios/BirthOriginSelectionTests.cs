using System.Collections.Frozen;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Tests where a unit is born and the hash that decides it.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's birth cell tests and covers the stable hash.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BirthOriginSelectionTests
{
    /// <summary>The first unit ID of seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed ID for the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: h1-i1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static UnitId Id(int ordinal = 1) => new(new SideCode(SeatKind.Human, 1), UnitType.Infantry, ordinal);

    /// <summary>A hash of known text gives the known FNV-1a value.</summary>
    /// <remarks>
    /// <para>Purpose: The empty text gives the offset basis.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The published values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("", 2166136261u)]
    [InlineData("a", 0xE40C292Cu)]
    [InlineData("foobar", 0xBF9CF968u)]
    public void TheHashMatchesFnv1a(string text, uint expected) => Assert.Equal(expected, StableHash.Of(text));

    /// <summary>Only urban cells are chosen when any exist.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An urban cell with the country and area of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyUrbanCellsAreChosenWhenAnyExist()
    {
        GameMap map = TestMaps.Create(urbanCellsPerHex: 3);
        HexCell hex = map.Homes[0].Hexes[1];
        HashSet<HexCell> urban = [.. map.TacticalCells.Where(pair => pair.Value.IsUrban && HexGrid.Children(hex, 6).Contains(pair.Key)).Select(pair => pair.Key)];

        for (int ordinal = 1; ordinal <= 8; ordinal++)
        {
            UnitOrigin origin = BirthOriginSelection.Select(map, hex, 5, Id(ordinal));

            Assert.True(origin.IsUrban);
            Assert.Contains(urban, cell => cell == origin.TacticalCell);
        }
    }

    /// <summary>Without urban cells a land cell is chosen and water never is.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A cell that is not water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutUrbanCellsALandCellIsChosen()
    {
        GameMap map = TestMaps.Create(urbanCellsPerHex: 0);
        HexCell hex = map.Homes[0].Hexes[0];
        GameMap watery = map with
        {
            TacticalCells = map.TacticalCells.ToDictionary(pair => pair.Key, pair => pair.Key == HexGrid.Children(hex, 6)[0] ? pair.Value : pair.Value with { Terrain = TerrainKind.Water }).ToFrozenDictionary(),
        };

        UnitOrigin origin = BirthOriginSelection.Select(watery, hex, 5, Id());

        Assert.Equal(HexGrid.Children(hex, 6)[0], origin.TacticalCell);
        Assert.False(origin.IsUrban);
    }

    /// <summary>A hex of only water has no birth cell and keeps the hex's terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No cell, no country and no area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAllWaterHexHasNoBirthCell()
    {
        GameMap map = TestMaps.Create();
        HexCell sea = map.Hexes.First(pair => pair.Value.Role == HexRole.Sea).Key;

        UnitOrigin origin = BirthOriginSelection.Select(map, sea, 5, Id());

        Assert.Equal(new UnitOrigin(sea, null, TerrainKind.Water, false), origin);
        Assert.Null(origin.CountryCode);
        Assert.Null(origin.AreaId);
    }

    /// <summary>An origin area replaces the area fields and the country code.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth reference case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The area's ID, name and code, and the country's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOriginAreaReplacesTheAreaFields()
    {
        GameMap map = TestMaps.Create(urbanCellsPerHex: 1);
        HexCell hex = map.Homes[0].Hexes[1];
        HexCell born = HexGrid.Children(hex, 6)[0];
        GameMap named = map with
        {
            BirthCountries = new Dictionary<HexCell, BirthCountry> { [born] = new BirthCountry("France", "FR") }.ToFrozenDictionary(),
            OriginAreas = new Dictionary<HexCell, OriginArea> { [born] = new OriginArea("US-CA", "California", "US", "US-CA") }.ToFrozenDictionary(),
        };

        UnitOrigin origin = BirthOriginSelection.Select(named, hex, 5, Id());

        Assert.Equal(["France", "US", "US-CA", "California", "US-CA"], [origin.CountryName, origin.CountryCode, origin.AreaId, origin.AreaName, origin.SubdivisionCode]);
    }

    /// <summary>A country alone gives the area fields from its name.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference case's country fields.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The country's code, and its name as the area ID and name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountryAloneFillsTheAreaFromItsName()
    {
        var origin = new UnitOrigin(HexCell.Parse("81003ffffffffff"), null, TerrainKind.Plains, true) { Country = new BirthCountry("France", "FR") };

        Assert.Equal(["France", "FR", "France", "France", null], [origin.CountryName, origin.CountryCode, origin.AreaId, origin.AreaName, origin.SubdivisionCode]);
    }

    /// <summary>The choice is repeatable and varies across unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the determinism case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same cell for the same ID, and at least two cells over twenty IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChoiceIsRepeatableAndVaries()
    {
        GameMap map = TestMaps.Create(urbanCellsPerHex: 10);
        HexCell hex = map.Homes[0].Hexes[1];

        HexCell?[] first = [.. Enumerable.Range(1, 20).Select(ordinal => BirthOriginSelection.Select(map, hex, 7, Id(ordinal)).TacticalCell)];
        HexCell?[] second = [.. Enumerable.Range(1, 20).Select(ordinal => BirthOriginSelection.Select(map, hex, 7, Id(ordinal)).TacticalCell)];

        Assert.Equal(first, second);
        Assert.True(first.Distinct().Count() >= 2);
    }
}
