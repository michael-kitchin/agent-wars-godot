using AgentWars.Core.Terrain;

namespace AgentWars.Core.Tests.Terrain;

/// <summary>Tests terrain cover, ported from the reference's <c>terrainCoverRules.test.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: Proves each cover value and the way sources combine. The reference's tooltip text and source label tests are not ported, because panel text stays with the client.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TerrainCoverRulesTests
{
    /// <summary>Each terrain kind gives its ground-and-naval and air cover.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first reference test, with the other kinds added.</para>
    /// <para>When to use: Run it after a change to the cover table.</para>
    /// <para>Expected outcome: The values of the table in the combat rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The terrain kind.</param>
    /// <param name="surface">The expected ground and naval cover.</param>
    /// <param name="air">The expected air cover.</param>
    [Theory]
    [InlineData("forest", 2, 1)]
    [InlineData("mountain", 2, 0)]
    [InlineData("wetlands", 1, 0)]
    [InlineData("plains", 0, 0)]
    [InlineData("desert", 0, 0)]
    [InlineData("arctic", 0, 0)]
    [InlineData("coastal", 0, 0)]
    [InlineData("water", 0, 0)]
    public void EachKindGivesItsCover(string kind, int surface, int air) =>
        Assert.Equal(new TerrainCoverPair(surface, air), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = kind }));

    /// <summary>An unknown or missing terrain kind gives no cover.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second reference test.</para>
    /// <para>When to use: Run it after a change to the cover table.</para>
    /// <para>Expected outcome: 0 for each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnknownOrMissingKindGivesNoCover()
    {
        Assert.Equal(0, TerrainCoverRules.CoverFor(new TerrainCoverPlace { TerrainKind = "lava" }, TerrainCoverShooter.Surface));
        Assert.Equal(0, TerrainCoverRules.CoverFor(new TerrainCoverPlace(), TerrainCoverShooter.Surface));
        Assert.Equal(0, TerrainCoverRules.CoverFor(new TerrainCoverPlace { TerrainKind = null }, TerrainCoverShooter.Air));
    }

    /// <summary>Urban and rubble cover raise each column to the larger value.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third reference test.</para>
    /// <para>When to use: Run it after a change to the cover rules.</para>
    /// <para>Expected outcome: 2 and 1 for each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UrbanAndRubbleRaiseEachColumn()
    {
        Assert.Equal(new TerrainCoverPair(2, 1), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "plains", IsUrban = true }));
        Assert.Equal(new TerrainCoverPair(2, 1), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "mountain", IsUrban = true }));
        Assert.Equal(new TerrainCoverPair(2, 1), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "plains", IsRubble = true }));
    }

    /// <summary>Only air units read the air column.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth reference test.</para>
    /// <para>When to use: Run it after a change to shooters.</para>
    /// <para>Expected outcome: Air for exactly <c>air</c>, surface for the others, including a different case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAirUnitsReadTheAirColumn()
    {
        Assert.Equal(TerrainCoverShooter.Air, TerrainCoverRules.ShooterForUnitType("air"));
        foreach (string unitType in new[] { "infantry", "armor", "naval", "Air" })
        {
            Assert.Equal(TerrainCoverShooter.Surface, TerrainCoverRules.ShooterForUnitType(unitType));
        }
    }

    /// <summary>A forest city covers 2 and 1, and rugged wetlands cover 2 and 0.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the city and rugged sources.</para>
    /// <para>When to use: Run it after a change to the cover rules.</para>
    /// <para>Expected outcome: The larger value in each column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CityAndRuggedSourcesCombine()
    {
        Assert.Equal(new TerrainCoverPair(2, 1), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "forest", IsCity = true }));
        Assert.Equal(new TerrainCoverPair(2, 0), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "wetlands", IsRugged = true }));
        Assert.Equal(new TerrainCoverPair(2, 1), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "plains", IsCity = true }));
        Assert.Equal(new TerrainCoverPair(2, 0), TerrainCoverRules.PairFor(new TerrainCoverPlace { TerrainKind = "plains", IsRugged = true }));
    }

    /// <summary>Plural and upper-case kinds, an unknown kind, and an empty kind on water and on land map as the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Tests <see cref="TerrainCategories.FromTerrainKind"/>, which the reference has no direct test for here.</para>
    /// <para>When to use: Run it after a change to categories.</para>
    /// <para>Expected outcome: The category in the reference's order of checks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The stored kind.</param>
    /// <param name="parent">The parent terrain.</param>
    /// <param name="expected">The expected category.</param>
    [Theory]
    [InlineData("Forests", "land", TacticalMovementCategory.Forests)]
    [InlineData("MOUNTAIN", "land", TacticalMovementCategory.Mountains)]
    [InlineData("wetland", "land", TacticalMovementCategory.Wetlands)]
    [InlineData("Desert", "land", TacticalMovementCategory.Desert)]
    [InlineData("land", "land", TacticalMovementCategory.Plains)]
    [InlineData("lava", "water", TacticalMovementCategory.Plains)]
    [InlineData(" forest", "land", TacticalMovementCategory.Plains)]
    [InlineData("", "water", TacticalMovementCategory.Water)]
    [InlineData(null, "Sea", TacticalMovementCategory.Water)]
    [InlineData("", "ocean", TacticalMovementCategory.Water)]
    [InlineData("", "land", TacticalMovementCategory.Plains)]
    [InlineData(null, null, TacticalMovementCategory.Plains)]
    public void KindsMapToCategories(string? kind, string? parent, TacticalMovementCategory expected) =>
        Assert.Equal(expected, TerrainCategories.FromTerrainKind(kind, parent));
}
