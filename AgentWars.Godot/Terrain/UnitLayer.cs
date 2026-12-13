using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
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

    /// <summary>The most coins drawn for one pile.</summary>
    private const int MaxCoins = 3;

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
    /// <para>Expected outcome: 2.2, a bit more than the coin's radius.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float PickRadius = 2.2f;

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
            Place(ref next, pile.Cell, frame, stack =>
            {
                bool mixed = pile.IsMixed;
                stack.Set(_kit, mixed ? SeatPalettes.Neutral.Bar : SeatPalettes.Of(pile.TopOwner).Bar, mixed ? "mixed" : UnitCoinKit.NameOf(pile.TopType), mixed, false, Math.Min(pile.Count, MaxCoins), pile.Count);
            });
        }

        foreach (LastSeenGroup group in board.LastSeen)
        {
            Place(ref next, group.Cell, frame, stack =>
                stack.Set(_kit, SeatPalettes.Of(group.Units[0].Owner).Bar, UnitCoinKit.NameOf(group.Units[0].Unit.Type), false, true, 1, group.Units.Length));
        }

        for (int index = next; index < _used; index++)
        {
            _pool[index].Root.Visible = false;
        }

        _used = next;
        Refresh(_terrain.Ground!);
        ShowSelection(_selected);
    }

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

    /// <summary>Takes the next node of the pool for a cell and lets a caller fill it.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a node when the pool is short, moves it under the cell's column and shows it.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The node is visible and set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The index of the next free node.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="frame">The surface frame.</param>
    /// <param name="fill">Sets the node's look.</param>
    private void Place(ref int next, HexCell cell, SurfaceFrame frame, Action<CoinStack> fill)
    {
        if (next == _pool.Count)
        {
            _pool.Add(new CoinStack(_kit));
        }

        CoinStack stack = _pool[next++];
        WorldPoint at = frame.WorldAt(HexGrid.Center(cell));
        stack.X = at.X;
        stack.Z = at.Z;
        stack.Cell = cell;
        Node3D column = _terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        if (stack.Root.GetParent() != column)
        {
            stack.Root.GetParent()?.RemoveChild(stack.Root);
            column.AddChild(stack.Root);
        }

        fill(stack);
        stack.Root.Visible = true;
    }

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
                var body = new MeshInstance3D { Mesh = kit.Body, Position = new Vector3(index * 0.25f, (index * PileStep) + (thickness / 2f), index * 0.12f) };
                var rim = new MeshInstance3D
                {
                    Mesh = kit.Rim,
                    Scale = new Vector3(1f, 0.45f, 1f),
                    Position = new Vector3(index * 0.25f, (index * PileStep) + thickness, index * 0.12f),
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
                PixelSize = 0.012f,
                NoDepthTest = true,
                Modulate = Colors.White,
                OutlineSize = 24,
            });
            Ring = new MeshInstance3D
            {
                Mesh = kit.SelectionRing,
                MaterialOverride = kit.SelectionMaterial,
                Scale = new Vector3(1f, 0.25f, 1f),
                Position = new Vector3(0f, -(float)TokenPlacement.Hover + 0.2f, 0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            Root.AddChild(Ring);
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
        /// <param name="color">The coin color.</param>
        /// <param name="symbol">The symbol's picture name.</param>
        /// <param name="dark">Whether the symbol is dark.</param>
        /// <param name="ghost">Whether this is a last-seen marker.</param>
        /// <param name="coins">How many coins to show.</param>
        /// <param name="count">The count for the badge.</param>
        public void Set(UnitCoinKit kit, RgbColor color, string symbol, bool dark, bool ghost, int coins, int count)
        {
            IsGhost = ghost;
            float thickness = (float)TokenPlacement.Thickness;
            for (int index = 0; index < MaxCoins; index++)
            {
                (MeshInstance3D body, MeshInstance3D rim) = _coins[index];
                body.Visible = rim.Visible = index < coins;
                body.MaterialOverride = kit.BodyOf(color, ghost);
                rim.MaterialOverride = kit.RimOf(color, ghost);
            }

            var symbolNode = Root.GetChild<MeshInstance3D>(MaxCoins * 2);
            var badge = Root.GetChild<Label3D>((MaxCoins * 2) + 1);
            float top = ((coins - 1) * PileStep) + thickness + 0.02f;
            symbolNode.Position = new Vector3((coins - 1) * 0.25f, top, (coins - 1) * 0.12f);
            symbolNode.MaterialOverride = kit.SymbolOf(symbol, dark, ghost);
            badge.Visible = count > 1;
            badge.Text = count.ToString(CultureInfo.InvariantCulture);
            badge.Position = new Vector3(0f, top + 1.2f, 0f);
        }
    }
}
