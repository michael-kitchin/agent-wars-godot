using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>Decides which tiles of state borders, roads and railways to build next and which to drop.</summary>
/// <remarks>
/// <para>Purpose: These lines show only in the detail view, where the camera sees a few tiles, so building all of them at the start would cost time and memory for nothing. The scheduler asks for the tiles near the camera, nearest first, once the camera is within <see cref="RequestDistance"/>, which is farther than the detail view can switch on, so the worker has a head start. It keeps up to <see cref="Limit"/> built tiles and then drops the farthest ones that the camera does not see.</para>
/// <para>When to use: Each time the camera or the level changes, by the line layer, which builds and drops what the step says and reports each finished tile with <see cref="Built"/>.</para>
/// <para>Expected outcome: Steps that never ask for a tile twice, never drop a tile that the camera sees, and ask for nothing beyond the request distance.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LineTileScheduler
{
    /// <summary>The camera distance at which tiles start to be requested.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the whole range in which the detail view can be on (34.3 at the most, with the cap near the poles), with a little room.</para>
    /// <para>When to use: By <see cref="Plan"/> and tests.</para>
    /// <para>Expected outcome: 36.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RequestDistance = 36.0;

    /// <summary>The number of built tiles that are kept before the far ones are dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the memory of the meshes while the camera pans.</para>
    /// <para>When to use: By <see cref="Plan"/> and tests.</para>
    /// <para>Expected outcome: 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Limit = 60;

    /// <summary>The kinds that are built on request.</summary>
    /// <remarks>
    /// <para>Purpose: National borders are made up front and are not part of the scheduler.</para>
    /// <para>When to use: By <see cref="Plan"/> and the line layer.</para>
    /// <para>Expected outcome: State borders, disputed state borders, roads and railways.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<GroundLineKind> DetailKinds { get; } =
        [GroundLineKind.StateBorder, GroundLineKind.DisputedStateBorder, GroundLineKind.Road, GroundLineKind.Railway];

    /// <summary>The tiles of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the tiles near a view.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The tiles given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly LineTiles _tiles;

    /// <summary>The map's frame, for the width and whether it wraps.</summary>
    /// <remarks>
    /// <para>Purpose: Distances to a tile use the nearest copy of the world on a map that wraps.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The frame given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SurfaceFrame _frame;

    /// <summary>The tiles that are being built.</summary>
    /// <remarks>
    /// <para>Purpose: A tile is never asked for twice.</para>
    /// <para>When to use: By <see cref="Plan"/> and <see cref="Built"/>.</para>
    /// <para>Expected outcome: Tiles that a step asked for and that are not reported built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<(GroundLineKind Kind, int Column, int Row), LineTile> _pending = [];

    /// <summary>The tiles that are built.</summary>
    /// <remarks>
    /// <para>Purpose: What may be dropped, and what need not be asked for.</para>
    /// <para>When to use: By <see cref="Plan"/> and <see cref="Built"/>.</para>
    /// <para>Expected outcome: Tiles reported built and not dropped since.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<(GroundLineKind Kind, int Column, int Row), LineTile> _built = [];

    /// <summary>The camera distance past which no tile is asked for.</summary>
    /// <remarks>
    /// <para>Purpose: The world map asks only near the detail view, and a battle asks at every distance.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The value given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double _requestDistance;

    /// <summary>Makes a scheduler.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the tiles and the frame.</para>
    /// <para>When to use: Once for a map, when its tiles are made.</para>
    /// <para>Expected outcome: An empty scheduler.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tiles">The tiles of the map.</param>
    /// <param name="frame">The map's frame.</param>
    /// <param name="requestDistance">The camera distance past which no tile is asked for. A battle passes <see cref="double.PositiveInfinity"/>, because its footprint is small and it always draws every feature.</param>
    public LineTileScheduler(LineTiles tiles, SurfaceFrame frame, double requestDistance = RequestDistance)
    {
        _tiles = tiles;
        _frame = frame;
        _requestDistance = requestDistance;
    }

    /// <summary>The number of tiles that are built or being built.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check the limit.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: Pending plus built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Held => _pending.Count + _built.Count;

    /// <summary>Reports that a requested tile is built, or has nothing to build.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the tile from pending to built, so it can be dropped later and is not asked for again.</para>
    /// <para>When to use: When the layer has made the tile's mesh.</para>
    /// <para>Expected outcome: The tile counts as built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tile">The tile.</param>
    public void Built(LineTile tile)
    {
        var key = (tile.Kind, tile.Column, tile.Row);
        if (_pending.Remove(key))
        {
            _built[key] = tile;
        }
    }

    /// <summary>Looks at the view and says what to build and what to drop.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for the tiles near the footprint that are neither built nor pending, nearest to the middle of the view first, and only at <see cref="RequestDistance"/> or nearer. When more than <see cref="Limit"/> tiles are held, drops the farthest built tiles that are not near the footprint.</para>
    /// <para>When to use: Each time the camera or the level changes.</para>
    /// <para>Expected outcome: A step. Its tiles to build are now pending and its tiles to drop are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">What the zoom shows.</param>
    /// <param name="footprint">The ground in view.</param>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="middleX">The middle of the view along x.</param>
    /// <param name="middleZ">The middle of the view along z.</param>
    public LineTileStep Plan(MapDetailLevel level, GroundRect footprint, double distance, double middleX, double middleZ)
    {
        if (distance > _requestDistance)
        {
            return new LineTileStep([], [], false);
        }

        ImmutableArray<NearTile> near = [.. _tiles.Near(footprint).Where(item => DetailKinds.Contains(item.Tile.Kind))];
        HashSet<(GroundLineKind, int, int)> seen = [.. near.Select(item => (item.Tile.Kind, item.Tile.Column, item.Tile.Row))];
        ImmutableArray<LineTile> build =
        [
            .. near
                .Where(item => !_built.ContainsKey((item.Tile.Kind, item.Tile.Column, item.Tile.Row)) && !_pending.ContainsKey((item.Tile.Kind, item.Tile.Column, item.Tile.Row)))
                .OrderBy(item => DistanceTo(item.Tile, middleX, middleZ))
                .ThenBy(item => item.Tile.Kind)
                .ThenBy(item => item.Tile.Column)
                .ThenBy(item => item.Tile.Row)
                .Select(item => item.Tile),
        ];
        foreach (LineTile tile in build)
        {
            _pending[(tile.Kind, tile.Column, tile.Row)] = tile;
        }

        ImmutableArray<LineTile>.Builder drop = ImmutableArray.CreateBuilder<LineTile>();
        if (Held > Limit)
        {
            foreach (LineTile tile in _built.Values.Where(tile => !seen.Contains((tile.Kind, tile.Column, tile.Row))).OrderByDescending(tile => DistanceTo(tile, middleX, middleZ)).ThenBy(tile => tile.Column).ThenBy(tile => tile.Row).ThenBy(tile => tile.Kind))
            {
                if (Held <= Limit)
                {
                    break;
                }

                _built.Remove((tile.Kind, tile.Column, tile.Row));
                drop.Add(tile);
            }
        }

        bool missing = near.Any(item => level.ShowsKind(item.Tile.Kind) && !_built.ContainsKey((item.Tile.Kind, item.Tile.Column, item.Tile.Row)));
        return new LineTileStep(build, drop.ToImmutable(), missing);
    }

    /// <summary>Gives the distance from a tile's middle to the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: Orders tiles by nearness. On a map that wraps the tile's copy nearest to the view is used.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: A distance in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tile">The tile.</param>
    /// <param name="middleX">The middle of the view along x.</param>
    /// <param name="middleZ">The middle of the view along z.</param>
    private double DistanceTo(LineTile tile, double middleX, double middleZ)
    {
        double x = (tile.Bounds.MinX + tile.Bounds.MaxX) / 2.0;
        double z = (tile.Bounds.MinZ + tile.Bounds.MaxZ) / 2.0;
        double dx = x - middleX;
        if (_frame.Wraps)
        {
            dx -= Math.Round(dx / _frame.WorldWidth) * _frame.WorldWidth;
        }

        return Math.Sqrt((dx * dx) + Math.Pow(z - middleZ, 2));
    }
}
