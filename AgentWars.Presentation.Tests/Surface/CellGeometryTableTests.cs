using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the per-cell numbers behind the dashes of a home line.</summary>
/// <remarks>
/// <para>Purpose: The shader trusts the center and the outline length, so they must be inside the map and plausible.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class CellGeometryTableTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Maps load once.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public CellGeometryTableTests(MapFixture maps) => _maps = maps;

    /// <summary>Every cell has a center on the map and an outline of about the size of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the table on the global map, where cells cross the 180th meridian.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Column 0 is zero, and every other center lies in 0 to 1 with an outline between 0.3 and 20 times the median, because the Miller projection stretches the polar hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryCellHasACenterAndAnOutline()
    {
        MapSurface surface = _maps.MillerSurface("global");
        float[] table = CellGeometryTable.Encode(surface.Frame, surface.Cells);
        Assert.Equal((surface.Cells.Length + 1) * 4, table.Length);
        Assert.Equal([0f, 0f, 0f, 0f], table[..4]);
        float[] outlines = [.. Enumerable.Range(1, surface.Cells.Length).Select(number => table[(number * 4) + 2]).Order()];
        float median = outlines[outlines.Length / 2];
        for (int number = 1; number <= surface.Cells.Length; number++)
        {
            Assert.InRange(table[number * 4], -0.01f, 1.01f);
            Assert.InRange(table[(number * 4) + 1], 0f, 1f);
            Assert.InRange(table[(number * 4) + 2], median * 0.3f, median * 20f);
        }
    }
}
