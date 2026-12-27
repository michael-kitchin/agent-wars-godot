using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Lines;

/// <summary>Cuts the lines of a map into tiles for the camera to skip.</summary>
/// <remarks>
/// <para>Purpose: A map holds tens of thousands of lines, and the camera sees a few of them. Each line is turned into world places, and cut where it crosses the edge of a tile, so that a tile holds only pieces that lie inside it. On a map that wraps, a line that crosses the edge of the map is cut there and goes on at the other edge, as a route does. On a region, what lies outside the frame is dropped.</para>
/// <para>When to use: Once for a map, on a worker, after the lines are read.</para>
/// <para>Expected outcome: Tiles of one terrain column in width and about as deep, with the places in the map's home width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LineTiles
{
    /// <summary>The frame the lines were placed on.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the map's width and depth and whether it wraps.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: The frame given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SurfaceFrame _frame;

    /// <summary>The tiles that have pieces, by kind, column and row.</summary>
    /// <remarks>
    /// <para>Purpose: A tile with no line in it is not stored.</para>
    /// <para>When to use: By <see cref="Near"/>.</para>
    /// <para>Expected outcome: One tile for each kind, column and row that holds a piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<(GroundLineKind Kind, int Column, int Row), LineTile> _tiles;

    /// <summary>Makes tiles from the cut lines.</summary>
    /// <remarks>
    /// <para>Purpose: The constructor for <see cref="Build"/>.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The tiles held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="rows">The number of rows of tiles.</param>
    /// <param name="tiles">The tiles.</param>
    private LineTiles(SurfaceFrame frame, int rows, IEnumerable<LineTile> tiles)
    {
        _frame = frame;
        Rows = rows;
        _tiles = tiles.ToFrozenDictionary(tile => (tile.Kind, tile.Column, tile.Row));
    }

    /// <summary>The number of rows of tiles.</summary>
    /// <remarks>
    /// <para>Purpose: Chosen so that a tile is about as deep as it is wide.</para>
    /// <para>When to use: In tests and by <see cref="Near"/>.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Rows { get; }

    /// <summary>Every tile that holds a piece.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test add up what the tiles hold.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: The stored tiles, in no set order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<LineTile> All => _tiles.Values;

    /// <summary>Cuts lines into tiles.</summary>
    /// <remarks>
    /// <para>Purpose: Places every point with the frame, picks for each point the copy of the world nearest the one before it, and cuts each segment at the edges of the tiles it crosses. A piece is dropped when it lies outside the frame's depth, or outside its width on a map that does not wrap.</para>
    /// <para>When to use: On a worker, once for a map.</para>
    /// <para>Expected outcome: The tiles, with each piece's start distance along its line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The map's frame.</param>
    /// <param name="lines">The lines.</param>
    public static LineTiles Build(SurfaceFrame frame, IEnumerable<GroundLine> lines)
    {
        double tileWidth = frame.WorldWidth / TerrainColumns.Count;
        int rows = Math.Max(1, (int)Math.Round(frame.WorldDepth / tileWidth));
        var cutter = new Cutter(frame, tileWidth, rows);
        foreach (GroundLine line in lines)
        {
            cutter.Add(line);
        }

        return new LineTiles(frame, rows, cutter.Tiles());
    }

    /// <summary>Finds the tiles near a view of the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The tiles that the box touches, plus one ring around them, so that a line is already there when the camera moves. On a map that wraps the first and the last column are neighbors, and the tile comes with the number of widths to move it by.</para>
    /// <para>When to use: Each time the camera has moved far enough to change the tiles.</para>
    /// <para>Expected outcome: The stored tiles of the kind, or of every kind when none is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="footprint">The ground in view.</param>
    /// <param name="kind">The kind to find, or null for all.</param>
    public ImmutableArray<NearTile> Near(GroundRect footprint, GroundLineKind? kind = null)
    {
        double tileWidth = _frame.WorldWidth / TerrainColumns.Count;
        double tileDepth = _frame.WorldDepth / Rows;
        int firstColumn = (int)Math.Floor((footprint.MinX + (_frame.WorldWidth / 2.0)) / tileWidth) - 1;
        int lastColumn = (int)Math.Floor((footprint.MaxX + (_frame.WorldWidth / 2.0)) / tileWidth) + 1;
        int firstRow = Math.Max(0, (int)Math.Floor((footprint.MinZ + (_frame.WorldDepth / 2.0)) / tileDepth) - 1);
        int lastRow = Math.Min(Rows - 1, (int)Math.Floor((footprint.MaxZ + (_frame.WorldDepth / 2.0)) / tileDepth) + 1);
        if (_frame.Wraps)
        {
            lastColumn = Math.Min(lastColumn, firstColumn + TerrainColumns.Count - 1);
        }
        else
        {
            firstColumn = Math.Max(0, firstColumn);
            lastColumn = Math.Min(TerrainColumns.Count - 1, lastColumn);
        }

        ImmutableArray<NearTile>.Builder near = ImmutableArray.CreateBuilder<NearTile>();
        GroundLineKind[] kinds = kind is { } one ? [one] : [.. Enum.GetValues<GroundLineKind>()];
        for (int column = firstColumn; column <= lastColumn; column++)
        {
            int widths = (int)Math.Floor(column / (double)TerrainColumns.Count);
            int home = column - (widths * TerrainColumns.Count);
            for (int row = firstRow; row <= lastRow; row++)
            {
                foreach (GroundLineKind each in kinds)
                {
                    if (_tiles.TryGetValue((each, home, row), out LineTile? tile))
                    {
                        near.Add(new NearTile(tile, _frame.Wraps ? widths : 0));
                    }
                }
            }
        }

        return near.ToImmutable();
    }

    /// <summary>Places lines on the frame and cuts them at the edges of the tiles.</summary>
    /// <remarks>
    /// <para>Purpose: The work of <see cref="Build"/>, kept in one place with its state.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Pieces collected by tile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Cutter
    {
        /// <summary>The frame.</summary>
        private readonly SurfaceFrame _frame;

        /// <summary>The width of a tile.</summary>
        private readonly double _tileWidth;

        /// <summary>The depth of a tile.</summary>
        private readonly double _tileDepth;

        /// <summary>The number of rows.</summary>
        private readonly int _rows;

        /// <summary>The pieces of each tile so far.</summary>
        private readonly Dictionary<(GroundLineKind Kind, int Column, int Row), List<LinePiece>> _pieces = [];

        /// <summary>Makes a cutter.</summary>
        /// <remarks>
        /// <para>Purpose: Holds the frame and the tile size.</para>
        /// <para>When to use: By <see cref="LineTiles.Build"/>.</para>
        /// <para>Expected outcome: A cutter with no pieces.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="frame">The frame.</param>
        /// <param name="tileWidth">The width of a tile.</param>
        /// <param name="rows">The number of rows.</param>
        public Cutter(SurfaceFrame frame, double tileWidth, int rows)
        {
            _frame = frame;
            _tileWidth = tileWidth;
            _rows = rows;
            _tileDepth = frame.WorldDepth / rows;
        }

        /// <summary>Cuts one line.</summary>
        /// <remarks>
        /// <para>Purpose: Walks the segments of the line, splits each where it crosses a tile edge, and adds each part to its tile.</para>
        /// <para>When to use: For every line.</para>
        /// <para>Expected outcome: The pieces of the line in their tiles, with the distance counting on across a break of the path.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="line">The line.</param>
        public void Add(GroundLine line)
        {
            double distance = 0.0;
            (GroundLineKind, int, int)? currentTile = null;
            List<WorldPoint>? current = null;
            double currentStart = 0.0;
            double halfWidth = _frame.WorldWidth / 2.0;
            double halfDepth = _frame.WorldDepth / 2.0;

            void Flush()
            {
                if (current is { Count: >= 2 } && currentTile is { } tile)
                {
                    if (!_pieces.TryGetValue(tile, out List<LinePiece>? list))
                    {
                        list = [];
                        _pieces[tile] = list;
                    }

                    list.Add(new LinePiece(currentStart, [.. current]));
                }

                current = null;
                currentTile = null;
            }

            foreach (List<(double X, double Z)> path in Unwrapped(line))
            {
                for (int index = 1; index < path.Count; index++)
                {
                    (double ax, double az) = path[index - 1];
                    (double bx, double bz) = path[index];
                    double length = Math.Sqrt(((bx - ax) * (bx - ax)) + ((bz - az) * (bz - az)));
                    if (length <= 0.0)
                    {
                        continue;
                    }

                    foreach ((double t0, double t1) in Splits(ax, az, bx, bz))
                    {
                        double mx = ax + ((bx - ax) * (t0 + t1) / 2.0);
                        double mz = az + ((bz - az) * (t0 + t1) / 2.0);
                        int widths = _frame.Wraps ? (int)Math.Floor((mx / _frame.WorldWidth) + 0.5) : 0;
                        double homeX = mx - (widths * _frame.WorldWidth);
                        if ((!_frame.Wraps && (homeX < -halfWidth || homeX > halfWidth)) || mz < -halfDepth || mz > halfDepth)
                        {
                            Flush();
                            continue;
                        }

                        int column = Math.Clamp((int)Math.Floor((homeX + halfWidth) / _tileWidth), 0, TerrainColumns.Count - 1);
                        int row = Math.Clamp((int)Math.Floor((mz + halfDepth) / _tileDepth), 0, _rows - 1);
                        var tile = (line.Kind, column, row);
                        var from = new WorldPoint(Lerp(ax, bx, t0) - (widths * _frame.WorldWidth), Lerp(az, bz, t0));
                        var to = new WorldPoint(Lerp(ax, bx, t1) - (widths * _frame.WorldWidth), Lerp(az, bz, t1));
                        if (currentTile != tile || current is null || current[^1] != from)
                        {
                            Flush();
                            current = [from];
                            currentTile = tile;
                            currentStart = distance + (t0 * length);
                        }

                        current.Add(to);
                    }

                    distance += length;
                }

                Flush();
            }
        }

        /// <summary>Gives the point at a fraction of a segment.</summary>
        /// <remarks>
        /// <para>Purpose: The ends are returned exactly, so that the end of one segment is the very point the next one starts at and a piece goes on without a gap.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: The start at 0, the end at 1, and a point between them otherwise.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="start">The start coordinate.</param>
        /// <param name="end">The end coordinate.</param>
        /// <param name="fraction">The fraction, from 0 to 1.</param>
        private static double Lerp(double start, double end, double fraction) => fraction <= 0.0 ? start : fraction >= 1.0 ? end : start + ((end - start) * fraction);

        /// <summary>Gives the tiles that have pieces.</summary>
        /// <remarks>
        /// <para>Purpose: Turns the collected pieces into tiles with their boxes.</para>
        /// <para>When to use: After every line is added.</para>
        /// <para>Expected outcome: One tile for each kind, column and row with a piece.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public IEnumerable<LineTile> Tiles()
        {
            double halfWidth = _frame.WorldWidth / 2.0;
            double halfDepth = _frame.WorldDepth / 2.0;
            foreach (((GroundLineKind kind, int column, int row), List<LinePiece> pieces) in _pieces)
            {
                var bounds = new GroundRect(
                    (column * _tileWidth) - halfWidth,
                    (row * _tileDepth) - halfDepth,
                    ((column + 1) * _tileWidth) - halfWidth,
                    ((row + 1) * _tileDepth) - halfDepth);
                yield return new LineTile(kind, column, row, bounds, [.. pieces]);
            }
        }

        /// <summary>Places a line's points on the world, keeping each one beside the one before it.</summary>
        /// <remarks>
        /// <para>Purpose: On a map that wraps a line that crosses 180 degrees would jump a world's width, so each point takes the copy nearest the one before it. A cylindrical map that does not wrap, such as a region, aligns every longitude to within half a circle of its middle, so a line that crosses the meridian opposite the middle jumps by nearly a whole circle from one point to the next. A straight piece drawn across that jump would cross the whole map, so the path breaks there instead: that is where the line leaves through the far side of the world. An azimuthal frame, as a battle has, has no such circle and is never broken.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: One continuous path in world X and Z, or several for a line that goes round the back of a region.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="line">The line.</param>
        private List<List<(double X, double Z)>> Unwrapped(GroundLine line)
        {
            // The plane X of a cylindrical projection is the longitude in radians, so this is the whole circle in world units.
            double circle = 2.0 * Math.PI * _frame.UnitsPerPlane;
            double breakBeyond = !_frame.Wraps && _frame.Projection.IsCylindrical ? circle / 2.0 : double.PositiveInfinity;
            List<(double X, double Z)> path = new(line.Points.Length);
            List<List<(double X, double Z)>> paths = [path];
            foreach (Core.Geometry.LatLng point in line.Points)
            {
                WorldPoint place = _frame.WorldAt(point);
                double x = place.X;
                if (_frame.Wraps && path.Count > 0)
                {
                    x -= Math.Round((x - path[^1].X) / _frame.WorldWidth) * _frame.WorldWidth;
                }
                else if (path.Count > 0 && Math.Abs(x - path[^1].X) > breakBeyond)
                {
                    path = [];
                    paths.Add(path);
                }

                path.Add((x, place.Z));
            }

            return paths;
        }

        /// <summary>Splits a segment at the edges of the tiles it crosses.</summary>
        /// <remarks>
        /// <para>Purpose: Finds where the segment meets a vertical or horizontal tile edge, as fractions of its length.</para>
        /// <para>When to use: By <see cref="Add"/>.</para>
        /// <para>Expected outcome: Consecutive pairs of fractions from 0 to 1, each inside one tile.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="ax">The first X.</param>
        /// <param name="az">The first Z.</param>
        /// <param name="bx">The second X.</param>
        /// <param name="bz">The second Z.</param>
        private List<(double, double)> Splits(double ax, double az, double bx, double bz)
        {
            List<double> cuts = [0.0];
            double halfWidth = _frame.WorldWidth / 2.0;
            double halfDepth = _frame.WorldDepth / 2.0;
            AddCrossings(cuts, ax + halfWidth, bx + halfWidth, _tileWidth);
            AddCrossings(cuts, az + halfDepth, bz + halfDepth, _tileDepth);
            cuts.Add(1.0);
            cuts.Sort();
            List<(double, double)> parts = [];
            for (int index = 1; index < cuts.Count; index++)
            {
                if (cuts[index] > cuts[index - 1])
                {
                    parts.Add((cuts[index - 1], cuts[index]));
                }
            }

            return parts;
        }

        /// <summary>Adds the fractions at which a segment meets the lines of a grid.</summary>
        /// <remarks>
        /// <para>Purpose: One axis of <see cref="Splits"/>.</para>
        /// <para>When to use: By <see cref="Splits"/>.</para>
        /// <para>Expected outcome: A fraction between 0 and 1 for every grid line strictly between the two ends.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="cuts">The list to add to.</param>
        /// <param name="from">The first coordinate counted from the grid's origin.</param>
        /// <param name="to">The second coordinate counted from the grid's origin.</param>
        /// <param name="step">The distance between grid lines.</param>
        private static void AddCrossings(List<double> cuts, double from, double to, double step)
        {
            int first = (int)Math.Floor(from / step);
            int last = (int)Math.Floor(to / step);
            if (first == last)
            {
                return;
            }

            int low = Math.Min(first, last) + 1;
            int high = Math.Max(first, last);
            for (int line = low; line <= high; line++)
            {
                double fraction = ((line * step) - from) / (to - from);
                if (fraction > 0.0 && fraction < 1.0)
                {
                    cuts.Add(fraction);
                }
            }
        }
    }
}
