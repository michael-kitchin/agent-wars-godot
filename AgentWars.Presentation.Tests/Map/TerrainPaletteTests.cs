using AgentWars.Presentation.Map;
using Xunit;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests that the neutral base map's colors stay apart.</summary>
/// <remarks>
/// <para>Purpose: The user asked for water that stands out from the pale land on the lit 3D map, so a later change must not bring the colors close again.</para>
/// <para>When to use: Runs with the tests.</para>
/// <para>Expected outcome: Pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TerrainPaletteTests
{
    /// <summary>The unexplored sea contrasts with the unexplored land at 3 to 1 or more.</summary>
    /// <remarks>
    /// <para>Purpose: Land and sea must read apart at a glance.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A ratio of at least 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnexploredSeaContrastsWithUnexploredLand() =>
        Assert.True(RgbColor.Contrast(TerrainPalette.Unexplored, TerrainPalette.UnexploredSea) >= 3.0);

    /// <summary>Unexplored sea is lighter than explored sea and the two are not the same color.</summary>
    /// <remarks>
    /// <para>Purpose: The seas of explored and unexplored ground must stay apart.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A ratio of at least 1.3, and the explored sea darker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnexploredSeaIsLighterThanExploredSea()
    {
        Assert.True(TerrainPalette.UnexploredSea.RelativeLuminance() > TerrainPalette.ExploredSea.RelativeLuminance());
        Assert.True(RgbColor.Contrast(TerrainPalette.UnexploredSea, TerrainPalette.ExploredSea) >= 1.3);
    }

    /// <summary>The ground off the map is the neutral land.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's base map goes on beyond the hexes.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The same color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGroundOffTheMapIsTheNeutralLand() => Assert.Equal(TerrainPalette.Unexplored, TerrainPalette.OffMap);
}
