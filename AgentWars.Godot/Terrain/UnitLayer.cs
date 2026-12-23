using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The coins that a seat's board shows: unit piles and last-seen markers.</summary>
/// <remarks>
/// <para>Purpose: Draws each pile as one or two raised coins in the top unit's seat color, with its type's symbol and a count badge for a pile of more than one, and each last-seen group as a see-through coin. Nodes are made when a view needs more than the pool holds, and are reused and moved afterward. Shapes and materials come from one <see cref="UnitCoinKit"/>.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show"/> when a view arrives and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Coins stand over their hexes on the ground and scroll across the 180th meridian with their terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitLayer : IGroundLayer, ILookSwitchLayer
{
    /// <summary>The terrain that coins stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The shared meshes and materials.</summary>
    private readonly UnitCoinKit _kit = new();

    /// <summary>The size of the count badge's font, which follows the camera.</summary>
    private readonly BadgeSizer _badge = new();

    /// <summary>The shared meshes and materials, which the lost coins use too.</summary>
    /// <remarks>
    /// <para>Purpose: One kit for every coin of the map.</para>
    /// <para>When to use: When another layer draws coins.</para>
    /// <para>Expected outcome: The kit of this layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitCoinKit Kit => _kit;

    /// <summary>Tells whether the coins' symbols stand raised at the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: A lost coin keeps the symbol that its pile showed, raised or flat.</para>
    /// <para>When to use: When another layer draws coins of this kit.</para>
    /// <para>Expected outcome: The state of the layer's band.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool SymbolsRaised => _band.Raised;

    /// <summary>Makes the pool's stacks and their materials before the first view arrives.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the cost of the first view's nodes and materials behind the loading screen. Nothing shows.</para>
    /// <para>When to use: Once, while the loading screen covers the map.</para>
    /// <para>Expected outcome: The pool holds the stacks, hidden under the first column, and the kit holds a body, rim, edge, stem and symbol material for every seat color and symbol name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatColors">The map colors of the seats and of Neutral.</param>
    /// <param name="stacks">How many stacks to make.</param>
    public void WarmUp(IReadOnlyList<RgbColor> seatColors, int stacks) =>
        UnitWarmUp.Run(_pool, _kit, _terrain.ColumnAt(0), (_badge.PixelSize, _band.Raised), seatColors, stacks);

    /// <summary>Pulses the selection rings.</summary>
    private readonly SelectionPulse _pulse;

    /// <summary>Moves the stacks that lift or drop.</summary>
    private readonly StackLifts _lifts = new();

    /// <summary>The stacks whose selection ring shows.</summary>
    private readonly List<CoinStack> _rings = [];

    /// <summary>Places a stack at its lift, kept so a frame allocates no delegate.</summary>
    private readonly Action<CoinStack> _placeLifted;

    /// <summary>The board that the coins show, which says whose coins are the player's.</summary>
    private IUnitBoard? _board;

    /// <summary>Chooses which stacks show the hover outline.</summary>
    private readonly HoverOutlines _hover = new();

    /// <summary>Whether the symbols stand raised, which depends on the coins' size on the screen.</summary>
    private readonly SymbolBand _band = new();

    /// <summary>Every node made so far.</summary>
    private readonly List<CoinStack> _pool = [];

    /// <summary>How many nodes the last view used.</summary>
    private int _used;

    /// <summary>The piles of the last playback moment, which the first nodes of the pool show. Default after a whole board.</summary>
    private ImmutableArray<UnitPile> _restingPiles;

    /// <summary>Whether the last playback moment had no mover.</summary>
    private bool _isStill;

    /// <summary>How far from a coin's middle a ray may pass and still hit it, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: A coin is small on the global map, so the hit area is a little larger than the coin.</para>
    /// <para>When to use: By <see cref="PickCoin"/>.</para>
    /// <para>Expected outcome: 3.2, a bit more than the coin's drawn radius of 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float PickRadius = 3.2f;

    /// <summary>The hexes that hold a selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: A new board keeps the rings that the last selection asked for.</para>
    /// <para>When to use: Set by <see cref="ShowSelection"/>.</para>
    /// <para>Expected outcome: Empty before the first selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private IReadOnlySet<HexCell> _selected = new HashSet<HexCell>();

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Coins become children of the terrain's columns.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public UnitLayer(TerrainView terrain)
    {
        _terrain = terrain;
        _pulse = new SelectionPulse(_kit.SelectionMaterial);
        _placeLifted = PlaceLifted;
    }

    /// <summary>The turn of the coins' faces, in degrees around the vertical axis, that matches the camera.</summary>
    private double _yaw;

    /// <summary>The tilt that stands a coin up toward the camera, which looks down at 55 degrees.</summary>
    private static readonly float Tilt = Mathf.DegToRad(90f - (float)CameraPose.TiltDegrees);

    /// <summary>Turns every coin to face the camera.</summary>
    /// <remarks>
    /// <para>Purpose: A coin that lies flat is seen as a flat ellipse. The reference's marker is a round disk that faces the viewer, so the coin is tipped toward the camera.</para>
    /// <para>When to use: When the camera turns, and after each view.</para>
    /// <para>Expected outcome: The coins' faces look at the camera. Their hover and their shadows stay as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yawDegrees">The camera's turn around the vertical axis.</param>
    public void Face(double yawDegrees)
    {
        if (yawDegrees == _yaw)
        {
            return;
        }

        _yaw = yawDegrees;
        for (int index = 0; index < _used; index++)
        {
            _pool[index].Face(Facing());
            _pool[index].PlaceStem(TokenStem.Of(_terrain.Ground!, _pool[index].X, _pool[index].Z, _yaw, _pool[index].Lift));
        }
    }

    /// <summary>Pulses the rings and moves the stacks that lift or drop.</summary>
    /// <remarks>
    /// <para>Purpose: A selected stack lifts 0.6 world units over 0.15 seconds and its gold ring pulses slowly. Nothing is written while no ring shows and no stack moves.</para>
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

    /// <summary>Puts one stack at its resting height plus its lift, with its stem and ring.</summary>
    /// <remarks>
    /// <para>Purpose: The stem reaches the lifted coin, and the ring stays on the ground.</para>
    /// <para>When to use: When a stack's lift changes.</para>
    /// <para>Expected outcome: The stack is placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stack">The stack.</param>
    private void PlaceLifted(CoinStack stack)
    {
        DrawnGround ground = _terrain.Ground!;
        stack.Root.Position = new Vector3((float)stack.X, (float)TokenPlacement.UndersideHeight(ground, stack.X, stack.Z) + stack.Lift, (float)stack.Z);
        stack.PlaceStem(TokenStem.Of(ground, stack.X, stack.Z, _yaw, stack.Lift));
        stack.PlaceRing();
    }

    /// <summary>Outlines the player's own coin under the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: A thin light outline tells the player which coins are theirs to select.</para>
    /// <para>When to use: When the coin under the pointer changes. A new board applies it again by itself.</para>
    /// <para>Expected outcome: Only a stack of the player's own pile in that hex shows the outline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex whose coin is under the pointer, or null.</param>
    public void ShowHover(HexCell? cell)
    {
        _hover.Hover(cell);
        _hover.Apply(_pool, _used, _board);
    }

    /// <summary>Keeps the count badges between 13 and 20 screen pixels, and the symbols raised where the coins are big.</summary>
    /// <remarks>
    /// <para>Purpose: The coin grows with the zoom and its badge does not, as in the reference. The symbols stand raised from the coins at the nearer views and lie flat at the far ones.</para>
    /// <para>When to use: Each frame. The pool is walked only when the badge's step changes.</para>
    /// <para>Expected outcome: Every stack's labels have the current size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public void SetScreenScale(double distance, double viewportHeight)
    {
        if (_band.Update(_kit, CoinBadgeSize.CoinPixels(distance, viewportHeight)))
        {
            foreach (CoinStack stack in _pool)
            {
                stack.SetRaised(_kit, _band.Raised);
            }
        }

        if (!_badge.Update(distance, viewportHeight))
        {
            return;
        }

        foreach (CoinStack stack in _pool)
        {
            stack.SetLabelPixelSize(_badge.PixelSize);
        }
    }

    /// <summary>Gives the angles that turn a coin to the camera.</summary>
    /// <remarks>
    /// <para>Purpose: The coins follow the camera's rotation, so they read as round disks at every angle.</para>
    /// <para>When to use: When a stack is placed and when the camera turns.</para>
    /// <para>Expected outcome: Euler angles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Vector3 Facing() => new(Tilt, Mathf.DegToRad((float)_yaw), 0f);

    /// <summary>Draws the piles and last-seen groups of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the pool, makes more nodes only when the board has more coins than ever before, and hides the rest.</para>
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
    /// <para>Purpose: Units at rest stand in piles, movers glide along their path or fade, and the last-seen markers of the board before stay. Movers that share a path are one coin. No node, mesh or material is made while it runs, except when the pool has to grow once. Piles that did not change keep their nodes as they are, and a moment in which nothing moves costs nothing, because the script gives the same piles again.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The coins of the moment.</para>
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
    /// <para>Purpose: A solid coin stack with a badge.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="ShowMoment"/>.</para>
    /// <para>Expected outcome: The next node shows the pile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="pile">The pile.</param>
    /// <param name="frame">The surface frame.</param>
    private void PlacePile(ref int next, IUnitBoard board, UnitPile pile, SurfaceFrame frame)
    {
        WorldPoint at = frame.WorldAt(HexGrid.Center(pile.Cell));
        CoinStack stack = Take(ref next, pile.Cell, at.X, at.Z, frame);
        stack.Set(_kit, CoinLooks.OfPile(board, pile, 1f), false);
    }

    /// <summary>Places a group of movers between two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A moving coin follows the ground at its usual height, or rises in the arc of its flight when it flies, along the same great circle as its line (<see cref="RouteLine"/>). A fading coin uses a material step of its opacity.</para>
    /// <para>When to use: By <see cref="ShowMoment"/>.</para>
    /// <para>Expected outcome: The next node shows the group, with the hex it is nearest to as its cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="group">The group.</param>
    /// <param name="frame">The surface frame.</param>
    private void PlaceMover(ref int next, IUnitBoard board, MoverGroup group, SurfaceFrame frame)
    {
        (HexCell from, HexCell to, double fraction) = group.Leg;
        WorldPoint at = RouteLine.PointBetween(frame, from, to, fraction);
        CoinStack stack = Take(ref next, fraction < 0.5 ? from : to, at.X, at.Z, frame);
        stack.Set(_kit, CoinLooks.OfPile(board, group.Pile, FadeStep(group.Opacity)), false);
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
            CoinStack stack = Take(ref next, group.Cell, at.X, at.Z, frame);
            stack.Set(_kit, CoinLooks.OfGroup(board, group), true);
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
        ShowSelection(_selected);
        _hover.Apply(_pool, _used, _board);
    }

    /// <summary>Rounds a fade to one of the steps that the coin materials are made for.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number of materials small. The steps are the reference's 0.3 and 0.5 for a last-seen coin, 0.75 and solid.</para>
    /// <para>When to use: For a coin that fades in or out during a playback.</para>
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

    /// <summary>Finds the coin under a ray.</summary>
    /// <remarks>
    /// <para>Purpose: Coins hover above the ground, so a click on a coin must be tested against the coins before the ground. Each coin stack counts as a sphere around its middle, and the nearest one along the ray wins. Last-seen markers take no click.</para>
    /// <para>When to use: On a click on the map, before picking the ground.</para>
    /// <para>Expected outcome: The hex of the nearest coin the ray touches, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ray">The ray through the pointer, in world space.</param>
    public HexCell? PickCoin(GroundRayStart ray)
    {
        var origin = new Vector3((float)ray.OriginX, (float)ray.OriginY, (float)ray.OriginZ);
        var direction = new Vector3((float)ray.DirectionX, (float)ray.DirectionY, (float)ray.DirectionZ);
        HexCell? best = null;
        float bestDistance = float.MaxValue;
        for (int index = 0; index < _used; index++)
        {
            CoinStack stack = _pool[index];
            if (stack.IsGhost || !stack.Root.IsInsideTree())
            {
                continue;
            }

            Vector3 toCentre = stack.Root.GlobalPosition + new Vector3(0f, 0.8f, 0f) - origin;
            float along = toCentre.Dot(direction);
            if (along > 0f && along < bestDistance && (toCentre - (direction * along)).Length() <= PickRadius)
            {
                bestDistance = along;
                best = stack.Cell;
            }
        }

        return best;
    }

    /// <summary>Puts the gold ring under the stacks that hold a selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: The selection model asks for a ring on the ground under every selected stack, not only a color.</para>
    /// <para>When to use: When the selection or the board changes.</para>
    /// <para>Expected outcome: The ring shows under the stacks in the given hexes and nowhere else. A selected stack lifts, except a coin in flight, which keeps the height of its arc.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes that hold a selected unit.</param>
    public void ShowSelection(IReadOnlySet<HexCell> cells)
    {
        _selected = cells;
        _rings.Clear();
        for (int index = 0; index < _used; index++)
        {
            CoinStack stack = _pool[index];
            bool selected = !stack.IsGhost && cells.Contains(stack.Cell);
            stack.Ring.Visible = selected;
            _lifts.Retarget(stack, selected && !stack.Flying);
            if (selected)
            {
                _rings.Add(stack);
            }
        }
    }

    /// <summary>Puts every coin on the ground again.</summary>
    /// <remarks>
    /// <para>Purpose: The relief changed, so every height changed.</para>
    /// <para>When to use: After the relief changes.</para>
    /// <para>Expected outcome: Each coin hovers over its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground) => PutOnGround(ground, 0);

    /// <summary>Gives the coins the rim that the Coin rims row asks for.</summary>
    /// <remarks>
    /// <para>Purpose: The rounded, lit rim and the flat one are different meshes, so a row change swaps them on every coin that exists. Coins made later read the row themselves, and the raised symbols follow the Unit symbols row each frame.</para>
    /// <para>When to use: By the scene, after a row changed.</para>
    /// <para>Expected outcome: Every pooled coin shows the chosen rim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        foreach (CoinStack stack in _pool)
        {
            stack.ApplyRims(_kit);
        }
    }

    /// <summary>Puts the coins from one node on at their height over the ground.</summary>
    /// <remarks>
    /// <para>Purpose: A frame of a playback moves only its last nodes.</para>
    /// <para>When to use: By <see cref="Finish"/> and <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: Each coin from that node on hovers over its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="first">The first node to place.</param>
    private void PutOnGround(DrawnGround ground, int first)
    {
        for (int index = first; index < _used; index++)
        {
            CoinStack stack = _pool[index];
            stack.Root.Position = new Vector3((float)stack.X, (float)TokenPlacement.UndersideHeight(ground, stack.X, stack.Z) + stack.Lift, (float)stack.Z);
            stack.PlaceStem(TokenStem.Of(ground, stack.X, stack.Z, _yaw, stack.Lift));
            stack.PlaceRing();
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
    private CoinStack Take(ref int next, HexCell cell, double x, double z, SurfaceFrame frame)
    {
        if (next == _pool.Count)
        {
            var made = new CoinStack(_kit);
            made.SetLabelPixelSize(_badge.PixelSize);
            made.SetRaised(_kit, _band.Raised);
            _pool.Add(made);
        }

        CoinStack stack = _pool[next++];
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

        stack.Face(Facing());
        stack.Root.Visible = true;
        return stack;
    }
}
