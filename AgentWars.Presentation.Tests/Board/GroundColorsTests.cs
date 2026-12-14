using System.Runtime.CompilerServices;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the table of ground colors.</summary>
/// <remarks>
/// <para>Purpose: The table must answer like the palette, and must not keep the map of a finished match in memory.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GroundColorsTests
{
    /// <summary>The table has the palette's color for every hex, and goes away with its map.</summary>
    /// <remarks>
    /// <para>Purpose: Each match loads a map of its own, so a table that held its map would grow the program by one map for each match.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The map is collected once nothing else holds it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTableDoesNotKeepItsMap()
    {
        WeakReference map = LoadAndColor();
        for (int round = 0; round < 10 && map.IsAlive; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(map.IsAlive);
    }

    /// <summary>Loads a map, checks its table and keeps only a weak reference.</summary>
    /// <remarks>
    /// <para>Purpose: A method of its own, so no local variable of the test holds the map.</para>
    /// <para>When to use: By <see cref="TheTableDoesNotKeepItsMap"/>.</para>
    /// <para>Expected outcome: A weak reference to the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadAndColor()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "western_europe");
        var colors = GroundColors.Of(map);
        Assert.Same(colors, GroundColors.Of(map));
        Assert.Equal(map.Hexes.Count, colors.Count);
        foreach ((HexCell cell, StrategicHex hex) in map.Hexes)
        {
            Assert.Equal(TerrainPalette.GroundOf(cell, hex.Terrain), colors[cell]);
        }

        return new WeakReference(map);
    }
}
