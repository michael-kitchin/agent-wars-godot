using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Loads one battle on a worker thread.</summary>
/// <remarks>
/// <para>Purpose: Builds the surface of the battle hex with <see cref="BattleSurface"/>, the drawn ground at the battle's own exaggeration, the images and the sample board. Ground colors come from the map's tactical cells, cells outside the hex are fogged, and six sample coins stand on it.</para>
/// <para>When to use: Call <see cref="Load"/> inside <c>Task.Run</c>.</para>
/// <para>Expected outcome: The content of the battle scene, or null when cancelled or the gate closed.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map.</para>
/// </remarks>
internal static class BattleLoader
{
    /// <summary>Loads a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The whole load, with its time logged.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: The content, or null.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="pack">The map's open elevation pack.</param>
    /// <param name="hex">The strategic hex that the battle opens from.</param>
    /// <param name="relief">The relief setting.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="cancellation">The cancellation of the work.</param>
    public static SceneContent? Load(GameMap map, ElevationPack pack, HexCell hex, ReliefExaggeration relief, EngineGate gate, CancellationToken cancellation)
    {
        var clock = Stopwatch.StartNew();
        MapSurface surface = BattleSurface.Build(map, pack, hex, cancellation);
        int strategic = map.Profile.Resolutions.Strategic;
        var ground = new DrawnGround(surface, ExaggerationTable.Factor(relief, strategic, battle: true));
        TerrainImages? images = TerrainImages.Create(surface, gate, cancellation);
        if (images is null)
        {
            return null;
        }

        var board = new BattleBoard(map, hex);
        ImmutableArray<(HexCell Cell, TerrainKind Terrain)> hinted = [.. surface.Cells.Where(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && !HintKinds.For(tactical.Terrain).IsEmpty).Select(cell => (cell, map.TacticalCells[cell].Terrain))];
        GameLog.Info("Battle {0} loaded in {1} ms: {2} cells, {3} by {4} texels", hex, clock.ElapsedMilliseconds, surface.Cells.Length, surface.Frame.Columns, surface.Frame.Rows);
        return new SceneContent(ground, images, selected => board.Looks(surface.Cells, selected), new ProofContent(board.Coins, BattleBoard.SideColors, []), new HintGround(hinted, [.. board.Coins.Select(coin => coin.Cell)]), cell => CellDescription.Describe(map, surface, cell), strategic, true);
    }
}
