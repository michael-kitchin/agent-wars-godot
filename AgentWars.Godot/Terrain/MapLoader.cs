using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>A strategic map that a worker has loaded and laid out.</summary>
/// <remarks>
/// <para>Purpose: Everything the main thread needs to build the nodes. It holds the open elevation pack so that a battle can sample it later.</para>
/// <para>When to use: Produced by <see cref="MapLoader.Load"/>, consumed by the map view.</para>
/// <para>Expected outcome: An immutable record. The owner disposes the pack.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The loaded map.</param>
/// <param name="Pack">The open elevation pack.</param>
/// <param name="Content">The content of the strategic scene.</param>
internal sealed record LoadedMap(GameMap Map, ElevationPack Pack, SceneContent Content);

/// <summary>Loads a strategic map on a worker thread.</summary>
/// <remarks>
/// <para>Purpose: Reads the map and its elevation pack, lays the surface out on the display frame, builds the drawn ground and makes the images. Engine calls go through the gate, so closing the program during a load cannot crash the engine.</para>
/// <para>When to use: Call <see cref="Load"/> inside <c>Task.Run</c>.</para>
/// <para>Expected outcome: A loaded map, or null when the work was cancelled or the gate closed.</para>
/// <para>Exceptions: A missing or bad pack throws, and the caller logs it and shows one sentence.</para>
/// </remarks>
internal static class MapLoader
{
    /// <summary>Loads a map.</summary>
    /// <remarks>
    /// <para>Purpose: The whole load, with timings logged for the measurements.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: The loaded map, or null.</para>
    /// <para>Exceptions: <see cref="DirectoryNotFoundException"/>, <see cref="InvalidDataException"/> and similar for missing or bad packs.</para>
    /// </remarks>
    /// <param name="packFolder">The folder that holds the packs.</param>
    /// <param name="options">The launch options.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="cancellation">The cancellation of the work.</param>
    /// <param name="proof">Whether to add the made-up coins and route of the map proof. A match passes false.</param>
    /// <param name="step">Told the step that the load has reached, or null.</param>
    public static LoadedMap? Load(string packFolder, MapLaunchOptions options, EngineGate gate, CancellationToken cancellation, bool proof = true, Action<string>? step = null)
    {
        var clock = Stopwatch.StartNew();
        step?.Invoke("Reading the map data");
        GameMap map = GameMapLoader.Load(packFolder, options.MapId);
        long mapMilliseconds = clock.ElapsedMilliseconds;
        ElevationPack pack = ElevationPack.Open(packFolder, options.MapId);
        try
        {
            step?.Invoke("Building the terrain");
            IMapProjection projection = new MillerProjection();
            SurfaceFrame frame = SurfaceFrames.ForMap(map, projection, pack.Manifest.StrategicZoom);
            int resolution = map.Profile.Resolutions.Strategic;
            MapSurface surface = SurfaceBuilder.Build(
                new SurfaceRequest { Frame = frame, Sampler = new ElevationSampler(pack, pack.Manifest.StrategicZoom), Smooth = false, Cells = [.. map.Hexes.Keys], Resolution = resolution },
                cancellation);
            long surfaceMilliseconds = clock.ElapsedMilliseconds;
            double factor = ExaggerationTable.Factor(ParseRelief(options.Relief), resolution, battle: false);
            var ground = new DrawnGround(surface, factor);
            TerrainImages? images = TerrainImages.Create(surface, gate, cancellation);
            if (images is null)
            {
                pack.Dispose();
                return null;
            }

            GameLog.Info("Map {0} loaded: map data {1} ms, surface {2} ms, ground and images {3} ms, {4} by {5} texels", options.MapId, mapMilliseconds, surfaceMilliseconds - mapMilliseconds, clock.ElapsedMilliseconds - surfaceMilliseconds, frame.Columns, frame.Rows);
            ImmutableArray<HexCell> forests = [.. map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Forest).Select(hex => hex.Cell)];
            SceneContent content;
            if (proof)
            {
                var board = SampleBoard.Create(map);
                content = new SceneContent(ground, images, selected => board.Looks(surface.Cells, selected), new ProofContent(board.Coins, board.SideColors, board.Route), forests, [.. board.Coins.Select(coin => coin.Cell)], cell => CellDescription.Describe(map, surface, cell), resolution, false);
            }
            else
            {
                content = new SceneContent(ground, images, selected => TerrainLooks(map, surface.Cells, selected), null, forests, forests, cell => CellDescription.Describe(map, surface, cell), resolution, false);
            }

            return new LoadedMap(map, pack, content);
        }
        catch
        {
            pack.Dispose();
            throw;
        }
    }

    /// <summary>Gives every cell the color of its terrain, with no territory and no fog.</summary>
    /// <remarks>
    /// <para>Purpose: The look of a match's map before its first view arrives.</para>
    /// <para>When to use: For the looks of a match's content.</para>
    /// <para>Expected outcome: One look for each cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cells">The cells of the surface.</param>
    /// <param name="selected">The selected cell, or null.</param>
    private static ImmutableArray<CellLook> TerrainLooks(GameMap map, ImmutableArray<HexCell> cells, HexCell? selected) =>
        TerrainLooks(GroundColors.Of(map), cells, selected);

    /// <summary>Gives every cell the color from a table of ground colors.</summary>
    /// <remarks>
    /// <para>Purpose: The same looks as above, with the table made once.</para>
    /// <para>When to use: By the method above.</para>
    /// <para>Expected outcome: One look for each cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="grounds">The color of each hex.</param>
    /// <param name="cells">The cells of the surface.</param>
    /// <param name="selected">The selected cell, or null.</param>
    private static ImmutableArray<CellLook> TerrainLooks(System.Collections.Frozen.FrozenDictionary<HexCell, RgbColor> grounds, ImmutableArray<HexCell> cells, HexCell? selected) =>
    [
        .. cells.Select(cell => new CellLook(
            grounds.TryGetValue(cell, out RgbColor ground) ? ground : TerrainPalette.OffMap,
            default,
            0.0,
            true,
            selected == cell)),
    ];

    /// <summary>Turns a relief name into the setting.</summary>
    /// <remarks>
    /// <para>Purpose: The launch option holds text.</para>
    /// <para>When to use: When choosing the exaggeration.</para>
    /// <para>Expected outcome: Off, Default or High.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name, already checked by the options parser.</param>
    public static ReliefExaggeration ParseRelief(string name) => name switch
    {
        "off" => ReliefExaggeration.Off,
        "high" => ReliefExaggeration.High,
        _ => ReliefExaggeration.Default,
    };

    /// <summary>Gives the camera target for the <c>look</c> option.</summary>
    /// <remarks>
    /// <para>Purpose: The world position of a hex's center, or the middle of the map.</para>
    /// <para>When to use: After the load, on the main thread.</para>
    /// <para>Expected outcome: X and Z in world units, and null in the second part when the option is bad.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="look">The option's value, or null.</param>
    /// <param name="frame">The frame.</param>
    public static ((double X, double Z) Target, string? Problem) LookTarget(string? look, SurfaceFrame frame)
    {
        if (look is null)
        {
            return ((0.0, 0.0), null);
        }

        if (HexCell.TryParse(look) is not HexCell cell)
        {
            return ((0.0, 0.0), $"The look option '{look}' is not a hex.");
        }

        WorldPoint point = frame.WorldAt(HexGrid.Center(cell));
        return ((point.X, point.Z), null);
    }

    /// <summary>Disposes the open packs once no worker reads them.</summary>
    /// <remarks>
    /// <para>Purpose: A load or a battle that is still running may be reading a pack when the map leaves the screen. The main thread must not wait for it.</para>
    /// <para>When to use: When the map view closes, after the loads are cancelled.</para>
    /// <para>Expected outcome: Returns at once. The pack on screen, and that of a load that finished late, are disposed after both workers end, whether they succeed, fail or are cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loaded">The map on screen, or null.</param>
    /// <param name="load">The running map load, or null.</param>
    /// <param name="battleLoad">The running battle load, or null.</param>
    public static void DisposeWhenIdle(LoadedMap? loaded, Task<LoadedMap?>? load, Task? battleLoad)
    {
        Task?[] workers = [load, battleLoad];
        _ = Task.WhenAll(workers.OfType<Task>()).ContinueWith(
            _ =>
            {
                loaded?.Pack.Dispose();
                if (load is { IsCompletedSuccessfully: true })
                {
                    load.Result?.Pack.Dispose();
                }
            },
            TaskScheduler.Default);
    }
}
