using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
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
    /// <summary>Loads a battle for the proof.</summary>
    /// <remarks>
    /// <para>Purpose: The whole load, with its time logged. The map proof's sample coins stand on the ground.</para>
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
    public static SceneContent? Load(GameMap map, ElevationPack pack, HexCell hex, ReliefExaggeration relief, EngineGate gate, CancellationToken cancellation) =>
        Build(new SurfaceInput(map, pack, hex, relief), gate, (surface, images, ground) =>
        {
            var board = new BattleBoard(map, hex);
            ImmutableArray<(HexCell Cell, TerrainKind Terrain)> hinted = [.. surface.Cells.Where(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) && !HintKinds.For(tactical.Terrain).IsEmpty).Select(cell => (cell, map.TacticalCells[cell].Terrain))];
            return new SceneContent { Ground = ground, Images = images, Looks = selected => board.Looks(surface.Cells, selected), Proof = new ProofContent(board.Coins, BattleBoard.SideColors, []), Hints = new HintGround(hinted, [.. board.Coins.Select(coin => coin.Cell)], TerrainLevels.OfBattle(map, surface.Cells), ForestTrees.DeciduousCells(map, surface.Cells)), Describe = cell => CellDescription.Describe(map, surface, cell), StrategicResolution = map.Profile.Resolutions.Strategic, Battle = true };
        }, cancellation);

    /// <summary>Loads a battle that a match plays.</summary>
    /// <remarks>
    /// <para>Purpose: The same surface, ground and images as the proof, with looks and hints from the battle's own frozen terrain and no sample coins. Its details read the lines near the battle and the names of its cells.</para>
    /// <para>When to use: On a worker, through the engine gate.</para>
    /// <para>Expected outcome: The content, or null when cancelled or the gate closed.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map. <see cref="FormatException"/> never.</para>
    /// </remarks>
    /// <param name="request">The map, pack, battle and relief.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="cancellation">The cancellation of the work.</param>
    public static SceneContent? Load(BattleLoadRequest request, EngineGate gate, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(request);
        BattleView view = request.View;
        return Build(new SurfaceInput(request.Map, request.Pack, view.Hex, request.Relief), gate, (surface, images, ground) =>
        {
            ImmutableArray<(HexCell Cell, TerrainKind Terrain)> hinted = [.. view.Cells.Where(cell => !HintKinds.For(cell.Terrain).IsEmpty).Select(cell => (cell.Cell, cell.Terrain))];
            ImmutableArray<CellLook> looks = BattleGround.Looks(view, surface.Cells);
            SurfaceFrame frame = surface.Frame;
            double radius = Math.Sqrt((frame.WorldWidth * frame.WorldWidth) + (frame.WorldDepth * frame.WorldDepth)) / 2.0 / frame.UnitsPerMeter / 1000.0 * CornerMargin;
            var detail = new BattleDetail(HexGrid.Center(view.Hex), radius, surface.Cells.ToHashSet());
            return new SceneContent
            {
                Ground = ground,
                Images = images,
                Looks = _ => looks,
                Proof = null,
                Hints = new HintGround(hinted, [], TerrainLevels.OfBattle(request.Map, surface.Cells), ForestTrees.DeciduousCells(request.Map, surface.Cells)),
                UrbanLevels = TerrainLevels.OfUrban(request.Map),
                Streets = !LookSwitches.LaunchedOff(LookEffect.Blocks) && BattleGround.Streets(view, surface, request.Map.CityNames.Keys.ToHashSet(), TerrainLevels.OfUrban(request.Map)) is { } streets ? [streets] : [],
                Describe = _ => string.Empty,
                StrategicResolution = request.Map.Profile.Resolutions.Strategic,
                Battle = true,
                Details = new MapDetailSource(request.PackFolder, request.Map) { SharedLines = request.Lines, Battle = detail },
            };
        }, cancellation);
    }

    /// <summary>How much farther than the frame's corners the cut of the lines reaches.</summary>
    /// <remarks>
    /// <para>Purpose: A line must still run into the frame from outside it.</para>
    /// <para>When to use: By <see cref="Load(BattleLoadRequest, EngineGate, CancellationToken)"/>.</para>
    /// <para>Expected outcome: 1.25.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double CornerMargin = 1.25;

    /// <summary>What the surface of a battle is built from.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="Build"/> within the limit on arguments.</para>
    /// <para>When to use: Made by both <c>Load</c> methods.</para>
    /// <para>Expected outcome: An immutable record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Map">The loaded map.</param>
    /// <param name="Pack">The map's open elevation pack.</param>
    /// <param name="Hex">The strategic hex of the battle.</param>
    /// <param name="Relief">The relief setting.</param>
    private sealed record SurfaceInput(GameMap Map, ElevationPack Pack, HexCell Hex, ReliefExaggeration Relief);

    /// <summary>Builds the surface, ground and images, and lets the caller make the content.</summary>
    /// <remarks>
    /// <para>Purpose: The part of a load that the proof and a played battle share.</para>
    /// <para>When to use: By both <c>Load</c> methods.</para>
    /// <para>Expected outcome: The content, or null when cancelled or the gate closed.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map.</para>
    /// </remarks>
    /// <param name="input">The map, pack, hex and relief.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="make">Makes the content from the surface, the images and the drawn ground.</param>
    /// <param name="cancellation">The cancellation of the work.</param>
    private static SceneContent? Build(SurfaceInput input, EngineGate gate, Func<MapSurface, TerrainImages, DrawnGround, SceneContent> make, CancellationToken cancellation)
    {
        using IDisposable hold = MapPaletteChoice.Process.HoldForLoad();
        var clock = Stopwatch.StartNew();
        MapSurface surface = BattleSurface.Build(input.Map, input.Pack, input.Hex, cancellation);
        int strategic = input.Map.Profile.Resolutions.Strategic;
        var ground = new DrawnGround(surface, ExaggerationTable.Factor(input.Relief, strategic, battle: true));
        TerrainImages? images = TerrainImages.Create(surface, gate, cancellation);
        if (images is null)
        {
            return null;
        }

        GameLog.Info("Battle {0} loaded in {1} ms: {2} cells, {3} by {4} texels", input.Hex, clock.ElapsedMilliseconds, surface.Cells.Length, surface.Frame.Columns, surface.Frame.Rows);
        return make(surface, images, ground);
    }
}
