using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the rules that give a hex its movement traits and its sea access.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's terrain flag and sea access cases, so the arithmetic is checked without a map.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case gives the reference's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexTraitRulesTests
{
    /// <summary>The cell that the sea access cases examine.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own test cell.</para>
    /// <para>When to use: By the sea access tests.</para>
    /// <para>Expected outcome: A strategic cell of resolution 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Center = HexCell.Parse("8153bffffffffff");

    /// <summary>Half the land makes a hex rugged or arctic, and 86 urban cells make a city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's half-of-the-land case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three flags the reference gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HalfTheLandMakesRuggedOrArcticAndEightySixUrbanCellsMakeACity()
    {
        Assert.Equal(new HexTraits(true, false, false), HexTraitRules.Traits(4, 2, 1, 85));
        Assert.Equal(new HexTraits(false, true, true), HexTraitRules.Traits(4, 1, 2, 86));
        Assert.Equal(new HexTraits(false, false, true), HexTraitRules.Traits(0, 0, 0, 100));
    }

    /// <summary>A hex that is none of the three does not end an armor move.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the union that armor uses.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each single flag ends the move, and no flag does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnyOneTraitEndsAnArmorMove()
    {
        Assert.False(new HexTraits(false, false, false).EndsArmorMove);
        Assert.True(new HexTraits(true, false, false).EndsArmorMove);
        Assert.True(new HexTraits(false, true, false).EndsArmorMove);
        Assert.True(new HexTraits(false, false, true).EndsArmorMove);
    }

    /// <summary>Water or coast in or next to the hex gives sea access.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases where sea access is present.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for water or coast on the cell and on any neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WaterOrCoastInOrNextToTheHexGivesSeaAccess()
    {
        HexCell neighbor = HexGrid.Disk(Center, 1).First(cell => cell != Center);
        Assert.True(HexTraitRules.HasSeaAccess(Center, cell => cell == Center ? TerrainKind.Water : TerrainKind.Plains));
        Assert.True(HexTraitRules.HasSeaAccess(Center, cell => cell == Center ? TerrainKind.Coastal : TerrainKind.Plains));
        Assert.True(HexTraitRules.HasSeaAccess(Center, cell => cell == neighbor ? TerrainKind.Water : TerrainKind.Plains));
        Assert.True(HexTraitRules.HasSeaAccess(Center, cell => cell == neighbor ? TerrainKind.Coastal : TerrainKind.Plains));
    }

    /// <summary>A land hex with land neighbors, or neighbors that are not on the map, has no sea access.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases where sea access is absent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for all land, and for an unknown neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LandAndUnknownNeighborsGiveNoSeaAccess()
    {
        Assert.False(HexTraitRules.HasSeaAccess(Center, _ => TerrainKind.Plains));
        Assert.False(HexTraitRules.HasSeaAccess(Center, cell => cell == Center ? TerrainKind.Plains : null));
    }
}
