using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The hovering pieces that a seat's board shows: unit piles and last-seen markers.</summary>
/// <remarks>
/// <para>Purpose: Draws each pile as one <see cref="UnitPiece"/> in its owner's color, a layer for each unit, and each last-seen group as a see-through one. Nodes are made when a view needs more than the pool holds, and are reused and moved afterward. Shapes and materials come from one <see cref="UnitPieceKit"/>.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show"/> when a view arrives and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Pieces hover over their hexes and scroll across the 180th meridian with their terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitLayer : IGroundLayer
{
    /// <summary>The terrain that pieces stand over.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The shared meshes and materials.</summary>
    private readonly UnitPieceKit _kit;

    /// <summary>Makes the pool's stacks and their materials before the first view arrives.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the cost of the first view's nodes and materials behind the loading screen. Nothing shows.</para>
    /// <para>When to use: Once, while the loading screen covers the map.</para>
    /// <para>Expected outcome: The pool holds the stacks, hidden under the first column, and the kit holds every body mesh and a paint and symbol material for every seat color and symbol name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatColors">The map colors of the seats and of Neutral.</param>
    /// <param name="stacks">How many stacks to make.</param>
    public void WarmUp(IReadOnlyList<RgbColor> seatColors, int stacks) =>
        UnitWarmUp.Run(_pool, _kit, _terrain.ColumnAt(0), seatColors, stacks);

    /// <summary>Pulses the selection rings.</summary>
    private readonly SelectionPulse _pulse;

    /// <summary>Moves the pieces that lift or drop.</summary>
    private readonly StackLifts _lifts = new();

    /// <summary>The pieces whose selection ring shows.</summary>
    private readonly List<UnitPiece> _rings = [];

    /// <summary>Places a stack at its lift, kept so a frame allocates no delegate.</summary>
    private readonly Action<UnitPiece> _placeLifted;

    /// <summary>The board that the pieces show, which says whose pieces are the player's.</summary>
    private IUnitBoard? _board;

    /// <summary>Chooses which stacks show the hover outline.</summary>
    private readonly HoverOutlines _hover = new();

    /// <summary>Every node made so far.</summary>
    private readonly List<UnitPiece> _pool = [];

    /// <summary>How many nodes the last view used.</summary>
    private int _used;

    /// <summary>The piles of the last playback moment, which the first nodes of the pool show. Default after a whole board.</summary>
    private ImmutableArray<UnitPile> _restingPiles;

    /// <summary>Whether the last playback moment had no mover.</summary>
    private bool _isStill;

    /// <summary>The hexes that hold a selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: A new board keeps the rings that the last selection asked for.</para>
    /// <para>When to use: Set by <see cref="ShowSelection"/>.</para>
    /// <para>Expected outcome: Empty before the first selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private IReadOnlySet<HexCell> _selected = new HashSet<HexCell>();

    /// <summary>The selected units, whose layers show a gold band.</summary>
    private UnitSelection _selectedUnits = UnitSelection.Empty;

    /// <summary>Tells whether a unit is selected, made once for each selection so that a frame of playback makes no delegate for each piece.</summary>
    private Func<UnitId, bool> _isSelected = _ => false;

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Pieces become children of the terrain's columns.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public UnitLayer(TerrainView terrain)
    {
        _terrain = terrain;
        _kit = new UnitPieceKit(terrain.Weather);
        _pulse = new SelectionPulse(_kit.SelectionMaterial);
        _placeLifted = PlaceLifted;
    }

    /// <summary>The camera's turn that the pieces face, in degrees.</summary>
    private double _yaw;

    /// <summary>How much the pieces are grown for the camera's distance.</summary>
    private float _scale = 1f;

    /// <summary>Turns every piece so that its symbol is upright for the camera, and grows it for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: A piece stays level and turns only about its upright axis, and grows at the far views (<see cref="PieceGeometry.ScaleAt"/>).</para>
    /// <para>When to use: Each frame, with the camera's pose.</para>
    /// <para>Expected outcome: The pieces face the camera at their size. Nothing is written when neither changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yawDegrees">The camera's turn around the vertical axis.</param>
    /// <param name="distance">The camera's distance from its target.</param>
    public void Face(double yawDegrees, double distance)
    {
        float scale = (float)PieceGeometry.ScaleAt(distance);
        if (yawDegrees == _yaw && scale == _scale)
        {
            return;
        }

        _yaw = yawDegrees;
        _scale = scale;
        for (int index = 0; index < _used; index++)
        {
            _pool[index].Face(_yaw);
            _pool[index].Grow(_scale);
        }
    }

    /// <summary>Pulses the rings and moves the pieces that lift or drop.</summary>
    /// <remarks>
    /// <para>Purpose: A selected piece lifts 0.6 world units over 0.15 seconds and its gold ring pulses slowly. Nothing is written while no ring shows and no stack moves.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The rings pulse and the lifts reach their heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Tick(double delta)
    {
        _pulse.Tick(delta, _rings);
        if (_lifts.IsMoving)
        {
            _lifts.Advance(delta, _placeLifted);
        }
    }

    /// <summary>Puts one piece at its resting height plus its lift.</summary>
    /// <remarks>
    /// <para>Purpose: The stalk reaches the lifted piece, and the ground ring stays on the ground.</para>
    /// <para>When to use: When a piece's lift changes.</para>
    /// <para>Expected outcome: The piece is placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piece">The piece.</param>
    private void PlaceLifted(UnitPiece piece) => piece.Place(_terrain.Ground!);

    /// <summary>Outlines the player's own piece under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: A thin light outline tells the player which pieces are theirs to select.</para>
    /// <para>When to use: When the piece under the pointer changes. A new board applies it again by itself.</para>
    /// <para>Expected outcome: Only a stack of the player's own pile in that hex shows the outline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex whose piece is under the pointer, or null.</param>
    public void ShowHover(HexCell? cell)
    {
        _hover.Hover(cell);
        _hover.Apply(_pool, _used, _board);
    }

    /// <summary>Draws the piles and last-seen groups of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the pool, makes more nodes only when the board has more pieces than ever before, and hides the rest.</para>
    /// <para>When to use: When a new view arrives.</para>
    /// <para>Expected outcome: One node for each pile and each last-seen group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(IUnitBoard board)
    {
        _restingPiles = default;
        _board = board;
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        int next = 0;
        foreach (UnitPile pile in board.Piles)
        {
            PlacePile(ref next, board, pile, frame);
        }

        PlaceLastSeen(ref next, board, frame);
        Finish(next, 0);
    }

    /// <summary>Draws one moment of a playback.</summary>
    /// <remarks>
    /// <para>Purpose: Units at rest stand in piles, movers glide along their path or fade, and the last-seen markers of the board before stay. Movers that share a path are one piece. No node, mesh or material is made while it runs, except when the pool has to grow once. Piles that did not change keep their nodes as they are, and a moment in which nothing moves costs nothing, because the script gives the same piles again.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The pieces of the moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board that the playback starts from.</param>
    /// <param name="moment">The moment to draw.</param>
    public void ShowMoment(IUnitBoard before, PlaybackMoment moment)
    {
        bool keeps = !_restingPiles.IsDefault && moment.Piles == _restingPiles;
        if (keeps && _isStill && moment.Movers.IsEmpty)
        {
            return;
        }

        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        int kept = keeps ? moment.Piles.Length : 0;
        int next = kept;
        if (!keeps)
        {
            int shown = _restingPiles.IsDefault ? 0 : _restingPiles.Length;
            _used = Math.Max(_used, CoinOrder.Keep(_pool, stack => stack.Cell, shown, [.. moment.Piles.Select(pile => pile.Cell)]));
            foreach (UnitPile pile in moment.Piles)
            {
                PlacePile(ref next, before, pile, frame);
            }
        }

        _restingPiles = moment.Piles;
        _isStill = moment.Movers.IsEmpty;

        foreach (MoverGroup group in MoverGroups.Of(moment.Movers, before.Viewer))
        {
            PlaceMover(ref next, before, group, frame);
        }

        PlaceLastSeen(ref next, before, frame);
        Finish(next, kept);
    }

    /// <summary>Places a pile on its hex.</summary>
    /// <remarks>
    /// <para>Purpose: A piece with its count tab.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="ShowMoment"/>.</para>
    /// <para>Expected outcome: The next node shows the pile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="board">The board, which gives the piece's look.</param>
    /// <param name="pile">The pile.</param>
    /// <param name="frame">The surface frame.</param>
    private void PlacePile(ref int next, IUnitBoard board, UnitPile pile, SurfaceFrame frame)
    {
        WorldPoint at = frame.WorldAt(HexGrid.Center(pile.Cell));
        UnitPiece stack = Take(ref next, pile.Cell, at.X, at.Z, frame);
        stack.Set(_kit, PieceLooks.OfPile(board, pile, 1f), false);
        stack.Units = pile.Units;
    }

    /// <summary>Places a group of movers between two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A moving piece follows the ground at its usual height, or rises in the arc of its flight when it flies, along the same great circle as its line (<see cref="RouteLine"/>). A fading piece uses a material step of its opacity.</para>
    /// <para>When to use: By <see cref="ShowMoment"/>.</para>
    /// <para>Expected outcome: The next node shows the group, with the hex it is nearest to as its cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="board">The board, which gives the piece's look.</param>
    /// <param name="group">The group.</param>
    /// <param name="frame">The surface frame.</param>
    private void PlaceMover(ref int next, IUnitBoard board, MoverGroup group, SurfaceFrame frame)
    {
        (HexCell from, HexCell to, double fraction) = group.Leg;
        WorldPoint at = RouteLine.PointBetween(frame, from, to, fraction);
        UnitPiece stack = Take(ref next, fraction < 0.5 ? from : to, at.X, at.Z, frame);
        stack.Set(_kit, PieceLooks.OfPile(board, group.Pile, FadeStep(group.Opacity)), false);
        stack.Units = group.Pile.Units;
        if (group.Flies)
        {
            stack.Lift = (float)FlightArc.HeightAt(fraction, FlightArc.ChordBetween(frame, from, to));
            stack.Flying = true;
        }
        else if (!stack.LiftSelected)
        {
            stack.Lift = 0f;
        }
    }

    /// <summary>Places the last-seen markers of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Ghosts stay where they were last seen, also during a playback.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="ShowMoment"/>.</para>
    /// <para>Expected outcome: One node for each group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="board">The board.</param>
    /// <param name="frame">The surface frame.</param>
    private void PlaceLastSeen(ref int next, IUnitBoard board, SurfaceFrame frame)
    {
        foreach (LastSeenGroup group in board.LastSeen)
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(group.Cell));
            UnitPiece stack = Take(ref next, group.Cell, at.X, at.Z, frame);
            stack.Set(_kit, PieceLooks.OfGroup(board, group), true);
            stack.Units = default;
        }
    }

    /// <summary>Hides the nodes that this frame did not use.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a frame or a view.</para>
    /// <para>When to use: After the last node is placed.</para>
    /// <para>Expected outcome: Unused nodes are hidden, heights are fitted and the selection rings are put back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">How many nodes were used.</param>
    /// <param name="kept">How many of them, from the first, did not change.</param>
    private void Finish(int next, int kept)
    {
        for (int index = next; index < _used; index++)
        {
            _pool[index].Root.Visible = false;
        }

        _used = next;
        PutOnGround(_terrain.Ground!, kept);
        ShowSelection(_selected, _selectedUnits);
        _hover.Apply(_pool, _used, _board);
    }

    /// <summary>Rounds a fade to one of the steps that the piece materials are made for.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number of materials small. The steps are the reference's 0.3 and 0.5 for a last-seen piece, 0.75 and solid.</para>
    /// <para>When to use: For a piece that fades in or out during a playback.</para>
    /// <para>Expected outcome: 0.3, 0.5, 0.75 or 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opacity">The opacity from 0 to 1.</param>
    private static float FadeStep(double opacity) => opacity switch
    {
        >= 0.9 => 1f,
        >= 0.625 => 0.75f,
        >= 0.4 => 0.5f,
        _ => 0.3f,
    };

    /// <summary>Finds the piece under a ray.</summary>
    /// <remarks>
    /// <para>Purpose: Pieces hover above the ground, so a press must be tested against their solids before the ground. The nearest one along the ray wins. Last-seen markers take no press.</para>
    /// <para>When to use: On a press or a move of the pointer, before picking the ground.</para>
    /// <para>Expected outcome: The hex of the nearest piece the ray hits and its distance, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ray">The ray through the pointer, in world space.</param>
    public (HexCell Cell, double Distance)? PickPiece(GroundRayStart ray)
    {
        (HexCell Cell, double Distance)? best = null;
        for (int index = 0; index < _used; index++)
        {
            UnitPiece piece = _pool[index];
            if (piece.IsGhost || !piece.Root.IsInsideTree())
            {
                continue;
            }

            if (PiecePick.Hit(ray, piece.Shape) is double distance && (best is null || distance < best.Value.Distance))
            {
                best = (piece.Cell, distance);
            }
        }

        return best;
    }

    /// <summary>Puts the gold ring under the pieces that hold a selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: The selection model asks for a ring on the ground under every selected stack, not only a color.</para>
    /// <para>When to use: When the selection or the board changes.</para>
    /// <para>Expected outcome: The ring shows under the stacks in the given hexes and nowhere else. A selected piece lifts, except a piece in flight, which keeps the height of its arc.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes that hold a selected unit.</param>
    /// <param name="units">The selected units, whose layers are lit.</param>
    public void ShowSelection(IReadOnlySet<HexCell> cells, UnitSelection units)
    {
        _selected = cells;
        if (!ReferenceEquals(units, _selectedUnits))
        {
            _selectedUnits = units;
            _isSelected = units.Contains;
        }

        _rings.Clear();
        for (int index = 0; index < _used; index++)
        {
            UnitPiece stack = _pool[index];
            bool selected = !stack.IsGhost && cells.Contains(stack.Cell);
            stack.Ring.Visible = selected;
            stack.SetSelected(selected);
            stack.SetLit(stack.IsGhost ? 0 : LitLayers.Of(stack.Units, _isSelected));
            _lifts.Retarget(stack, selected && !stack.Flying);
            if (selected)
            {
                _rings.Add(stack);
            }
        }
    }

    /// <summary>Puts every piece on the ground again.</summary>
    /// <remarks>
    /// <para>Purpose: The relief changed, so every height changed.</para>
    /// <para>When to use: After the relief changes.</para>
    /// <para>Expected outcome: Each piece hovers over its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground) => PutOnGround(ground, 0);

    /// <summary>Puts the pieces from one node on at their height over the ground.</summary>
    /// <remarks>
    /// <para>Purpose: A frame of a playback moves only its last nodes.</para>
    /// <para>When to use: By <see cref="Finish"/> and <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: Each piece from that node on hovers over its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="first">The first node to place.</param>
    private void PutOnGround(DrawnGround ground, int first)
    {
        for (int index = first; index < _used; index++)
        {
            _pool[index].Place(ground);
        }
    }

    /// <summary>Takes the next node of the pool and puts it at a point.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a node when the pool is short, moves it under the column of the point and shows it.</para>
    /// <para>When to use: By the place methods.</para>
    /// <para>Expected outcome: The node is visible, and the caller sets its look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="cell">The hex the node counts as.</param>
    /// <param name="x">The world X, inside the home width.</param>
    /// <param name="z">The world Z.</param>
    /// <param name="frame">The surface frame.</param>
    private UnitPiece Take(ref int next, HexCell cell, double x, double z, SurfaceFrame frame)
    {
        if (next == _pool.Count)
        {
            _pool.Add(new UnitPiece(_kit));
        }

        UnitPiece stack = _pool[next++];
        if (stack.Cell != cell || stack.Flying)
        {
            _lifts.Reset(stack);
            stack.Flying = false;
        }

        stack.X = x;
        stack.Z = z;
        stack.Cell = cell;
        Node3D column = _terrain.ColumnAt(TerrainColumns.IndexOf(frame, x));
        if (stack.Root.GetParent() != column)
        {
            stack.Root.GetParent()?.RemoveChild(stack.Root);
            column.AddChild(stack.Root);
        }

        stack.Face(_yaw);
        stack.Grow(_scale);
        stack.Root.Visible = true;
        return stack;
    }
}
