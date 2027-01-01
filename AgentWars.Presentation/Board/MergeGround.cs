using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Says which street squares of a hex a merged block or heap may cover.</summary>
/// <remarks>
/// <para>Purpose: A merged block spans the open ground between the blocks that it stands for, which no single block was tested on. Each square is tested once and its answer kept, because the groups of every merge step ask for the same squares.</para>
/// <para>When to use: By <see cref="MergedGroupCutter"/>, one for each hex, on one thread.</para>
/// <para>Expected outcome: The same answers for the same hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="surface">The surface, for water.</param>
/// <param name="hex">The hex, which has a street grid.</param>
internal sealed class MergeGround(MapSurface surface, PreparedHex hex)
{
    /// <summary>The answers so far.</summary>
    private readonly Dictionary<(int Column, int Row), bool> _open = [];

    /// <summary>Gets the surface.</summary>
    public MapSurface Surface => surface;

    /// <summary>Gets the hex.</summary>
    public PreparedHex Hex => hex;

    /// <summary>Gets the hex's street grid.</summary>
    public StreetLattice Lattice => hex.Lattice!;

    /// <summary>Gets the resolution of the tactical cells.</summary>
    private int Resolution => hex.Cells[0].Cell.Resolution;

    /// <summary>Says whether a heap may cover a square: its middle lies in the hex on a cell without a city name, an airport or a seaport, and the square is dry.</summary>
    /// <remarks>
    /// <para>Purpose: The middle of a heap keeps off water, other hexes and cells with a mark of their own.</para>
    /// <para>When to use: When a heap is placed, and through TakesBlock.</para>
    /// <para>Expected outcome: The same answer for the same square, kept after the first time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="square">The square.</param>
    public bool TakesHeap((int Column, int Row) square)
    {
        if (!_open.TryGetValue(square, out bool open))
        {
            WorldPoint middle = MiddleOf(square);
            HexCell cell = HexGrid.CellAt(surface.Frame.LatLngAtWorld(middle.X, middle.Z), Resolution);
            open = HexGrid.Parent(cell, hex.Hex.Resolution) == hex.Hex
                && !hex.Kept.Contains(cell)
                && HintPlacement.IsDry(surface, middle, Lattice.Yaw, Lattice.Spacing, HintKind.Block);
            _open[square] = open;
        }

        return open;
    }

    /// <summary>Says whether a block may cover a square, which must also lie outside the circle that the hex keeps free for its piece.</summary>
    /// <remarks>
    /// <para>Purpose: A merged block also keeps off the middle of the hex, where its piece hovers.</para>
    /// <para>When to use: When a block is fitted.</para>
    /// <para>Expected outcome: True for a square that a heap may cover and that lies outside that circle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="square">The square.</param>
    public bool TakesBlock((int Column, int Row) square) => TakesHeap(square) && !UrbanSpots.IsUnderPiece(hex.Coin, MiddleOf(square));

    /// <summary>Says whether a point lies in the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing merged may reach into another hex.</para>
    /// <para>When to use: To test the outline of a heap or a block.</para>
    /// <para>Expected outcome: True when the tactical cell under the point is in the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    public bool IsInHex(WorldPoint point) => UrbanSpots.IsInHex(surface, hex.Hex, Resolution, point);

    /// <summary>Says whether a point lies in the hex on dry land.</summary>
    /// <remarks>
    /// <para>Purpose: A merged block may not stand on water.</para>
    /// <para>When to use: To test the outline of a block.</para>
    /// <para>Expected outcome: True for a dry point of the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    public bool IsOnLand(WorldPoint point) => IsInHex(point) && !HintPlacement.IsWaterAt(surface, point);

    /// <summary>Gives the middle of a square.</summary>
    /// <param name="square">The square.</param>
    private WorldPoint MiddleOf((int Column, int Row) square) => Lattice.PointAt(square.Column + 0.5, square.Row + 0.5);
}
