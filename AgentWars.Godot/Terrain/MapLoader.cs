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
    public static LoadedMap? Load(string packFolder, MapLaunchOptions options, EngineGate gate, CancellationToken cancellation)
    {
        var clock = Stopwatch.StartNew();
        GameMap map = GameMapLoader.Load(packFolder, options.MapId);
        long mapMilliseconds = clock.ElapsedMilliseconds;
        ElevationPack pack = ElevationPack.Open(packFolder, options.MapId);
        try
        {
            IMapProjection projection = options.Projection == "mercator" ? new WebMercatorProjection() : new MillerProjection();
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
            var board = SampleBoard.Create(map);
            ImmutableArray<HexCell> forests = [.. map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Forest).Select(hex => hex.Cell)];
            var content = new SceneContent(ground, images, selected => board.Looks(surface.Cells, selected), board.Coins, board.SideColors, forests, board.Route, cell => CellDescription.Describe(map, surface, cell), resolution, false);
            return new LoadedMap(map, pack, content);
        }
        catch
        {
            pack.Dispose();
            throw;
        }
    }

    /// <summary>Reads a hex from option text.</summary>
    /// <remarks>
    /// <para>Purpose: One place that turns H3 text into a cell without throwing.</para>
    /// <para>When to use: For the select and battle options.</para>
    /// <para>Expected outcome: The cell, or null when the text is not a hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The H3 text.</param>
    public static HexCell? TryParseCell(string text)
    {
        try
        {
            return HexCell.Parse(text);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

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

        try
        {
            HexCell cell = HexCell.Parse(look);
            WorldPoint point = frame.WorldAt(HexGrid.Center(cell));
            return ((point.X, point.Z), null);
        }
        catch (ArgumentException)
        {
            return ((0.0, 0.0), $"The look option '{look}' is not a hex.");
        }
    }
}
