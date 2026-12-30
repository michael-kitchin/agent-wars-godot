using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Progress;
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
    /// <para>Purpose: The whole load, with timings logged for the measurements. It first puts the requested map palette in force, so a palette picked in Settings takes force with the next map and never in the middle of a match.</para>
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
        using IDisposable hold = MapPaletteChoice.Process.HoldForLoad();
        GameLog.Info("Map palette: {0}", MapPaletteChoice.Process.Palette.Name);
        var clock = Stopwatch.StartNew();
        step?.Invoke(LoadSteps.ReadingMapData);
        GameMap map = GameMapLoader.Load(packFolder, options.MapId);
        long mapMilliseconds = clock.ElapsedMilliseconds;
        ElevationPack pack = ElevationPack.Open(packFolder, options.MapId);
        try
        {
            step?.Invoke(LoadSteps.BuildingTerrain);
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
            ImmutableArray<(HexCell Cell, TerrainKind Terrain)> hinted = [.. map.Hexes.Values.Where(hex => !HintKinds.For(hex.Terrain).IsEmpty).Select(hex => (hex.Cell, hex.Terrain))];
            var levelClock = Stopwatch.StartNew();
            IReadOnlyDictionary<HexCell, HintLevel> levels = TerrainLevels.OfHexes(map);
            long levelMilliseconds = levelClock.ElapsedMilliseconds;
            IReadOnlySet<HexCell> deciduous = ForestTrees.DeciduousHexes(map);
            SceneContent content;
            if (proof)
            {
                // Sample weather shows in full only on explored hexes.
                SampleBoard board = options.Weather is null ? SampleBoard.Create(map) : SampleBoard.Create(map).Explored();
                content = new SceneContent { Ground = ground, Images = images, Looks = selected => board.Looks(surface.Cells, selected), Proof = new ProofContent(board.Coins, board.SideColors, board.Route), Hints = new HintGround(hinted, [.. board.Coins.Select(coin => coin.Cell)], levels, deciduous), Describe = cell => CellDescription.Describe(map, surface, cell), StrategicResolution = resolution, Battle = false, Details = new MapDetailSource(packFolder, map) };
            }
            else
            {
                content = new SceneContent { Ground = ground, Images = images, Looks = selected => UnknownLooks(surface.Cells, selected), Proof = null, Hints = new HintGround(hinted, [.. hinted.Select(entry => entry.Cell)], levels, deciduous), Describe = cell => CellDescription.Describe(map, surface, cell), StrategicResolution = resolution, Battle = false, Details = new MapDetailSource(packFolder, map), Urban = !LookSwitches.LaunchedOff(LookEffect.Blocks) ? UrbanSpots.Prepare(map, surface) : null, Streets = StreetsOf(map, surface) };
            }

            GameLog.Info("Terrain levels worked out in {0} ms, then the tree kinds, the hints' content and the urban spots with their levels in {1} ms", levelMilliseconds, levelClock.ElapsedMilliseconds - levelMilliseconds);
            return new LoadedMap(map, pack, content);
        }
        catch
        {
            pack.Dispose();
            throw;
        }
    }

    /// <summary>Makes the streets of a match map's urban hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Built on the loading worker beside the urban spots, and not at all while the effect is off at launch.</para>
    /// <para>When to use: For the content of a match map.</para>
    /// <para>Expected outcome: A patch for each hex with urban cells on land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="surface">The surface.</param>
    private static ImmutableArray<StreetPatch> StreetsOf(GameMap map, MapSurface surface) =>
        LookSwitches.LaunchedOff(LookEffect.Blocks)
            ? []
            : [.. map.Hexes.Values.Where(hex => hex.Infrastructure.UrbanCells > 0).Select(hex => StreetGrid.ForHex(map, surface.Frame, hex.Cell)).OfType<StreetPatch>()];

    /// <summary>Gives every cell the look of a hex that the seat has not explored.</summary>
    /// <remarks>
    /// <para>Purpose: The map of a match before its first view arrives. The client does not know yet what its seat may see, so it shows no terrain.</para>
    /// <para>When to use: For the looks of a match's content.</para>
    /// <para>Expected outcome: One look for each cell, with the unexplored ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells of the surface.</param>
    /// <param name="selected">The selected cell, or null.</param>
    private static ImmutableArray<CellLook> UnknownLooks(ImmutableArray<HexCell> cells, HexCell? selected) =>
        [.. cells.Select(cell => new CellLook { Ground = TerrainPalette.Unexplored, Side = default, HasBorder = false, Explored = false, Selected = selected == cell })];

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
