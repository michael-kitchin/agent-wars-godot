using System.Globalization;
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
/// <para>Purpose: Draws each pile as one to three raised coins in the top unit's seat color, with its type's symbol and a count badge for a pile of more than one, and each last-seen group as a see-through coin. Nodes are made when a view needs more than the pool holds, and are reused and moved afterward. Shapes and materials come from one <see cref="UnitCoinKit"/>.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show"/> when a view arrives and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Coins stand over their hexes on the ground and scroll across the 180th meridian with their terrain column.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitLayer : IGroundLayer
{
    /// <summary>The vertical step between coins of one pile.</summary>
    private const float PileStep = 0.4f;

    /// <summary>How much larger than the placement radius a coin is drawn.</summary>
    /// <remarks>The reference's marker is 36 px across on a hex about 60 px wide, which is 0.6 of the hex. A hex is 10 world units wide on every map, so the coin's radius is 3.</remarks>
    private const float CoinScale = 3f / (float)TokenPlacement.Radius;

    /// <summary>The second coin of a pile lies a third of a radius to the right, as the reference's 6 px of 18.</summary>
    private const float PileDx = (float)TokenPlacement.Radius / 3f;

    /// <summary>The second coin lies a sixth of a radius up, as the reference's 3 px of 18.</summary>
    private const float PileDz = -(float)TokenPlacement.Radius / 6f;

    /// <summary>The coin radius in world units.</summary>
    private const float Radius = (float)TokenPlacement.Radius;

    /// <summary>The white of a seat's rim and glyph.</summary>
    private static readonly RgbColor RimWhite = new(255, 255, 255);

    /// <summary>The gray body of a pile of several owners.</summary>
    private static readonly RgbColor MixedBody = RgbColor.FromHex("B0B0B0");

    /// <summary>The dark glyph of a pile of several owners.</summary>
    private static readonly RgbColor MixedGlyph = RgbColor.FromHex("222222");

    /// <summary>The most coins drawn for one pile.</summary>
    private const int MaxCoins = 2;

    /// <summary>The bold face of the count badge and the credits sign, as the reference's <c>bold 13px</c>.</summary>
    private static readonly SystemFont BoldFont = new() { FontNames = new[] { "system-ui", "Segoe UI", "Segoe UI Symbol", "sans-serif" }, FontWeight = 700 };

    /// <summary>The terrain that coins stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The shared meshes and materials.</summary>
    private readonly UnitCoinKit _kit = new();

    /// <summary>Every node made so far.</summary>
    private readonly List<CoinStack> _pool = [];

    /// <summary>How many nodes the last view used.</summary>
    private int _used;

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
    public UnitLayer(TerrainView terrain) => _terrain = terrain;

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
        }
    }

    private Vector3 Facing() => new(Tilt, Mathf.DegToRad((float)_yaw), 0f);

    /// <summary>Draws the piles and last-seen groups of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the pool, makes more nodes only when the board has more coins than ever before, and hides the rest.</para>
    /// <para>When to use: When a new view arrives.</para>
    /// <para>Expected outcome: One node for each pile and each last-seen group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(MapBoard board)
    {
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        int next = 0;
        foreach (UnitPile pile in board.Piles)
        {
            PlacePile(ref next, board, pile, frame);
        }

        PlaceLastSeen(ref next, board, frame);
        Finish(next);
    }

    /// <summary>Draws one moment of a playback.</summary>
    /// <remarks>
    /// <para>Purpose: Units at rest stand in piles, movers glide along their path or fade, and the last-seen markers of the board before stay. Movers that share a path are one coin. No node, mesh or material is made while it runs, except when the pool has to grow once.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The coins of the moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board that the playback starts from.</param>
    /// <param name="moment">The moment to draw.</param>
    public void ShowMoment(MapBoard before, PlaybackMoment moment)
    {
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        int next = 0;
        foreach (UnitPile pile in moment.Piles)
        {
            PlacePile(ref next, before, pile, frame);
        }

        foreach (MoverGroup group in MoverGroups.Of(moment.Movers, before.Viewer))
        {
            PlaceMover(ref next, before, group, frame);
        }

        PlaceLastSeen(ref next, before, frame);
        Finish(next);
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
    private void PlacePile(ref int next, MapBoard board, UnitPile pile, SurfaceFrame frame)
    {
        WorldPoint at = frame.WorldAt(HexGrid.Center(pile.Cell));
        CoinStack stack = Take(ref next, pile.Cell, at.X, at.Z, frame);
        stack.Set(_kit, LookOf(board, pile, 1f), false);
    }

    /// <summary>Places a group of movers between two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A moving coin follows the ground at its usual height. A fading coin uses a material step of its opacity.</para>
    /// <para>When to use: By <see cref="ShowMoment"/>.</para>
    /// <para>Expected outcome: The next node shows the group, with the hex it is nearest to as its cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="group">The group.</param>
    /// <param name="frame">The surface frame.</param>
    private void PlaceMover(ref int next, MapBoard board, MoverGroup group, SurfaceFrame frame)
    {
        (HexCell from, HexCell to, double fraction) = group.Leg;
        WorldPoint start = frame.WorldAt(HexGrid.Center(from));
        WorldPoint end = frame.WorldAt(HexGrid.Center(to));
        double dx = end.X - start.X;
        if (frame.Wraps)
        {
            dx -= Math.Round(dx / frame.WorldWidth) * frame.WorldWidth;
        }

        double x = start.X + (dx * fraction);
        if (frame.Wraps)
        {
            x -= Math.Round(x / frame.WorldWidth) * frame.WorldWidth;
        }

        double z = start.Z + ((end.Z - start.Z) * fraction);
        CoinStack stack = Take(ref next, fraction < 0.5 ? from : to, x, z, frame);
        stack.Set(_kit, LookOf(board, group.Pile, FadeStep(group.Opacity)), false);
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
    private void PlaceLastSeen(ref int next, MapBoard board, SurfaceFrame frame)
    {
        foreach (LastSeenGroup group in board.LastSeen)
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(group.Cell));
            CoinStack stack = Take(ref next, group.Cell, at.X, at.Z, frame);
            stack.Set(_kit, LookOfGroup(board, group), true);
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
    private void Finish(int next)
    {
        for (int index = next; index < _used; index++)
        {
            _pool[index].Root.Visible = false;
        }

        _used = next;
        Refresh(_terrain.Ground!);
        ShowSelection(_selected);
    }

    /// <summary>Gives the look of a pile's coins.</summary>
    /// <remarks>
    /// <para>Purpose: A pile of one owner takes that owner's map color with a white rim. A pile of several owners is gray with a dark symbol. A pile of more than one unit shows two coins.</para>
    /// <para>When to use: When a pile is placed.</para>
    /// <para>Expected outcome: The colors, symbol, mirroring and counts of the pile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board, which says which owners are mirrored.</param>
    /// <param name="pile">The pile.</param>
    /// <param name="alpha">How solid it is.</param>
    private static CoinLook LookOf(MapBoard board, UnitPile pile, float alpha)
    {
        string symbol = pile.Units.Select(unit => unit.Type).Distinct().Skip(1).Any() ? "mixed" : UnitCoinKit.NameOf(pile.TopType);
        bool hired = pile.Units.Any(unit => unit.IsMercenary);
        int coins = Math.Min(pile.Count, MaxCoins);
        if (pile.IsMixed)
        {
            return new CoinLook(MixedBody, RimWhite, symbol, MixedGlyph, false, alpha, coins, pile.Count, hired);
        }

        return LookOfOwner(board, pile.TopOwner, symbol, alpha, coins, pile.Count, hired);
    }

    /// <summary>Gives the look of the coins of one owner.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's map color with a white rim, or Neutral's near black with a light gray rim and glyph.</para>
    /// <para>When to use: By <see cref="LookOf"/> and for last-seen markers.</para>
    /// <para>Expected outcome: A coin look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="symbol">The symbol's picture name.</param>
    /// <param name="alpha">How solid it is.</param>
    /// <param name="coins">How many coins to draw.</param>
    /// <param name="count">How many units the coin stands for.</param>
    /// <param name="hired">Whether a unit of the pile was hired.</param>
    private static CoinLook LookOfOwner(MapBoard board, Owner owner, string symbol, float alpha, int coins, int count, bool hired)
    {
        SeatColors colors = SeatPalettes.Of(owner);
        bool neutral = owner.Seat is null;
        return new CoinLook(colors.Map, neutral ? colors.Text : RimWhite, symbol, neutral ? colors.Text : RimWhite, board.IsMirrored(owner), alpha, coins, count, hired);
    }

    /// <summary>Gives the look of a last-seen group.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's stale marker uses the mixed symbol when the types differ and the mixed fill when the owners do.</para>
    /// <para>When to use: By <see cref="PlaceLastSeen"/>.</para>
    /// <para>Expected outcome: A look at the group's fade.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="group">The group.</param>
    private static CoinLook LookOfGroup(MapBoard board, LastSeenGroup group)
    {
        string symbol = group.Units.Select(intel => intel.Unit.Type).Distinct().Skip(1).Any() ? "mixed" : UnitCoinKit.NameOf(group.Units[0].Unit.Type);
        float alpha = (float)group.Opacity;
        if (group.Units.Select(intel => intel.Owner).Distinct().Skip(1).Any())
        {
            return new CoinLook(MixedBody, RimWhite, symbol, MixedGlyph, false, alpha, 1, group.Units.Length, false);
        }

        return LookOfOwner(board, group.Units[0].Owner, symbol, alpha, 1, group.Units.Length, false);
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
    /// <para>Expected outcome: The ring shows under the stacks in the given hexes and nowhere else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes that hold a selected unit.</param>
    public void ShowSelection(IReadOnlySet<HexCell> cells)
    {
        _selected = cells;
        for (int index = 0; index < _used; index++)
        {
            CoinStack stack = _pool[index];
            stack.Ring.Visible = !stack.IsGhost && cells.Contains(stack.Cell);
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
    public void Refresh(DrawnGround ground)
    {
        for (int index = 0; index < _used; index++)
        {
            CoinStack stack = _pool[index];
            stack.Root.Position = new Vector3((float)stack.X, (float)TokenPlacement.UndersideHeight(ground, stack.X, stack.Z), (float)stack.Z);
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
            _pool.Add(new CoinStack(_kit));
        }

        CoinStack stack = _pool[next++];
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

    /// <summary>How one coin stack looks.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the facts that a stack copies from a pile.</para>
    /// <para>When to use: By <see cref="CoinStack.Set"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Color">The coin color.</param>
    /// <param name="Symbol">The symbol's picture name.</param>
    /// <param name="Dark">Whether the symbol is dark.</param>
    /// <param name="Alpha">How solid the coin is.</param>
    /// <param name="Coins">How many coins to show.</param>
    /// <param name="Count">The count for the badge.</param>
    private readonly record struct CoinLook(RgbColor Body, RgbColor Rim, string Symbol, RgbColor Glyph, bool Mirror, float Alpha, int Coins, int Count, bool Hired);

    /// <summary>One reusable node: up to three coins, a symbol and a badge.</summary>
    /// <remarks>
    /// <para>Purpose: Created once and set again for every view.</para>
    /// <para>When to use: Only by <see cref="UnitLayer"/>.</para>
    /// <para>Expected outcome: A node tree that holds no state beyond its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class CoinStack
    {
        /// <summary>The coin parts.</summary>
        private readonly List<(MeshInstance3D Body, MeshInstance3D Rim)> _coins = [];

        /// <summary>Builds the node tree.</summary>
        /// <remarks>
        /// <para>Purpose: Makes the coins, the symbol and the badge once.</para>
        /// <para>When to use: When the pool is short.</para>
        /// <para>Expected outcome: A hidden tree.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="kit">The shared meshes.</param>
        public CoinStack(UnitCoinKit kit)
        {
            float thickness = (float)TokenPlacement.Thickness;
            for (int index = 0; index < MaxCoins; index++)
            {
                var body = new MeshInstance3D { Mesh = kit.Body, Position = new Vector3(index * PileDx, (index * PileStep) + (thickness / 2f), index * PileDz) };
                var rim = new MeshInstance3D
                {
                    Mesh = kit.Rim,
                    Scale = new Vector3(1f, 0.45f, 1f),
                    Position = new Vector3(index * PileDx, (index * PileStep) + thickness, index * PileDz),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                Root.AddChild(body);
                Root.AddChild(rim);
                _coins.Add((body, rim));
            }

            Root.AddChild(new MeshInstance3D { Mesh = kit.Symbol, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            Root.AddChild(new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 96,
                PixelSize = 0.0226f,
                NoDepthTest = true,
                Modulate = Colors.Black,
                OutlineModulate = Colors.White,
                OutlineSize = 18,
                Font = BoldFont,
            });
            Root.AddChild(new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 96,
                PixelSize = 0.0243f,
                NoDepthTest = true,
                Modulate = Colors.Black,
                OutlineModulate = Colors.White,
                OutlineSize = 18,
                Font = BoldFont,
                Text = "\u00a4",
                Visible = false,
            });
            Ring = new MeshInstance3D
            {
                Mesh = kit.SelectionRing,
                MaterialOverride = kit.SelectionMaterial,
                Scale = new Vector3(0.8f, 0.25f, 0.8f),
                Position = new Vector3(0f, (-(float)TokenPlacement.Hover + 0.2f) / CoinScale, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            Root.AddChild(Ring);
            Root.Scale = new Vector3(CoinScale, CoinScale, CoinScale);
            Root.Visible = false;
        }

        /// <summary>The gold ring on the ground under the stack.</summary>
        /// <remarks>
        /// <para>Purpose: Marks a stack that holds a selected unit.</para>
        /// <para>When to use: Shown and hidden by <see cref="ShowSelection"/>.</para>
        /// <para>Expected outcome: Hidden for a new stack.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public MeshInstance3D Ring { get; }

        /// <summary>Turns the coins and their symbol to the camera.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the label, the credits sign and the selection ring where they are.</para>
        /// <para>When to use: When the stack is placed and when the camera turns.</para>
        /// <para>Expected outcome: The bodies, rims and symbol are rotated.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="rotation">The Euler angles.</param>
        public void Face(Vector3 rotation)
        {
            _rotation = rotation;
            for (int index = 0; index < Root.GetChildCount(); index++)
            {
                if (Root.GetChild(index) is MeshInstance3D mesh && mesh != Ring)
                {
                    mesh.Rotation = rotation;
                }
            }

            PlaceSymbol();
        }

        private Vector3 _rotation;

        private int _coinCount = 1;

        /// <summary>Puts the symbol on the face of the top coin, along the coin's own normal.</summary>
        private void PlaceSymbol()
        {
            var symbolNode = Root.GetChild<MeshInstance3D>(MaxCoins * 2);
            int top = Math.Max(1, _coinCount) - 1;
            float thickness = (float)TokenPlacement.Thickness;
            var center = new Vector3(top * PileDx, (top * PileStep) + (thickness / 2f), top * PileDz);
            Vector3 normal = Basis.FromEuler(_rotation) * Vector3.Up;
            symbolNode.Position = center + (normal * ((thickness / 2f) + 0.03f));
        }

        /// <summary>The hex that the stack stands in.</summary>
        /// <remarks>
        /// <para>Purpose: A coin hit and the ring both answer with a hex.</para>
        /// <para>When to use: Set when the stack is placed.</para>
        /// <para>Expected outcome: The hex of the last placement.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HexCell Cell { get; set; }

        /// <summary>Whether the stack is a last-seen marker.</summary>
        /// <remarks>
        /// <para>Purpose: Last-seen markers take no click and get no ring.</para>
        /// <para>When to use: Set with the stack's look.</para>
        /// <para>Expected outcome: True for a marker.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool IsGhost { get; private set; }

        /// <summary>The node that goes under a terrain column.</summary>
        public Node3D Root { get; } = new();

        /// <summary>The world X of the hex's center.</summary>
        public double X { get; set; }

        /// <summary>The world Z of the hex's center.</summary>
        public double Z { get; set; }

        /// <summary>Sets what the node shows.</summary>
        /// <remarks>
        /// <para>Purpose: Copies a pile's facts into the shared parts without making any resource.</para>
        /// <para>When to use: When a view arrives.</para>
        /// <para>Expected outcome: The coins, symbol and badge show the pile.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="kit">The shared materials.</param>
        /// <param name="look">How the stack looks.</param>
        /// <param name="ghost">Whether this is a last-seen marker.</param>
        public void Set(UnitCoinKit kit, CoinLook look, bool ghost)
        {
            IsGhost = ghost;
            (RgbColor body, RgbColor rim, string symbol, RgbColor glyph, bool mirror, float alpha, int coins, int count, bool hired) = look;
            float thickness = (float)TokenPlacement.Thickness;
            for (int index = 0; index < MaxCoins; index++)
            {
                (MeshInstance3D coinBody, MeshInstance3D coinRim) = _coins[index];
                coinBody.Visible = coinRim.Visible = index < coins;
                coinBody.MaterialOverride = kit.BodyOf(body, alpha);
                coinRim.MaterialOverride = kit.RimOf(rim, alpha);
            }

            var symbolNode = Root.GetChild<MeshInstance3D>(MaxCoins * 2);
            var badge = Root.GetChild<Label3D>((MaxCoins * 2) + 1);
            float top = ((coins - 1) * PileStep) + thickness + 0.02f;
            _coinCount = coins;
            PlaceSymbol();
            symbolNode.MaterialOverride = kit.SymbolOf(symbol, glyph, alpha);
            bool mixed = string.Equals(symbol, "mixed", StringComparison.Ordinal);
            symbolNode.Scale = new Vector3((mirror && !mixed ? -1f : 1f) * (mixed ? 0.5f : 1f), 1f, mixed ? 0.5f : 1f);
            var money = Root.GetChild<Label3D>((MaxCoins * 2) + 2);
            money.Visible = hired;
            money.Position = new Vector3(0f, top + 1.0f, 0f);
            badge.Visible = count > 1;
            badge.Text = count.ToString(CultureInfo.InvariantCulture);
            badge.Position = new Vector3(Radius * 0.9f, top + 2.2f, 0f);
        }
    }
}
