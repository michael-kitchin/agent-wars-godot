using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>Draws the board as flat hexes on the ground plane.</summary>
/// <remarks>
/// <para>Purpose: Turns the engine-free board into meshes. It only displays; it holds no rules.</para>
/// <para>When to use: It is a child of the main scene; call <see cref="Build"/> once after the board exists.</para>
/// <para>Expected outcome: One mesh instance per hex, all sharing one mesh and one material.</para>
/// </remarks>
public sealed partial class HexBoardView : Node3D
{
    /// <summary>Share of the full hex size that is drawn, so the gaps show as borders.</summary>
    /// <remarks>
    /// <para>Purpose: Separates neighboring hexes without drawing lines.</para>
    /// <para>When to use: When building the shared mesh.</para>
    /// <para>Expected outcome: A thin gap around each hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float DrawnShare = 0.95f;

    /// <summary>Height of the token cylinder, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the token and lifts it onto the plane.</para>
    /// <para>When to use: When building and placing the token.</para>
    /// <para>Expected outcome: A short cylinder that stands on the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float TokenHeight = 0.5f;

    /// <summary>Flat color of every hex before any highlighting.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the board its look.</para>
    /// <para>When to use: When creating the base material.</para>
    /// <para>Expected outcome: Green hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Color HexColor = new(0.35f, 0.55f, 0.4f);

    /// <summary>Color of the selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the selection stand out.</para>
    /// <para>When to use: When creating the selected material.</para>
    /// <para>Expected outcome: One yellow hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Color SelectedColor = new(0.9f, 0.8f, 0.3f);

    /// <summary>Color of the token.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the token apart from both hex colors.</para>
    /// <para>When to use: When creating the token's material.</para>
    /// <para>Expected outcome: A red token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Color TokenColor = new(0.8f, 0.25f, 0.25f);

    /// <summary>The mesh instance of each hex, so a highlight can find it.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a hex's node without searching the tree.</para>
    /// <para>When to use: When the highlight moves.</para>
    /// <para>Expected outcome: One entry for each hex after <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<HexCoordinate, MeshInstance3D> _hexNodes = [];

    /// <summary>The layout the board was built with, used to place the token.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the token on the same geometry as the hexes.</para>
    /// <para>When to use: When placing the token.</para>
    /// <para>Expected outcome: Null until <see cref="Build"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexLayout? _layout;

    /// <summary>Material shared by every hex that is not selected.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the old highlight be removed by restoring it.</para>
    /// <para>When to use: When building and when the highlight moves.</para>
    /// <para>Expected outcome: Null until <see cref="Build"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private StandardMaterial3D? _baseMaterial;

    /// <summary>Material of the selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the selection without changing the shared mesh.</para>
    /// <para>When to use: When the highlight moves.</para>
    /// <para>Expected outcome: Null until <see cref="Build"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private StandardMaterial3D? _selectedMaterial;

    /// <summary>The hex that currently wears the selected material, if any.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which hex must get its normal look back.</para>
    /// <para>When to use: When the selection changes.</para>
    /// <para>Expected outcome: Matches the selection of the last state shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexCoordinate? _highlighted;

    /// <summary>The node that shows the token.</summary>
    /// <remarks>
    /// <para>Purpose: Saves a node lookup on every state change.</para>
    /// <para>When to use: After <c>_Ready</c>, which sets it.</para>
    /// <para>Expected outcome: The view's <c>Token</c> child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MeshInstance3D _token = null!;

    public override void _Ready()
    {
        _token = GetNode<MeshInstance3D>("Token");
    }

    /// <summary>Creates one mesh instance for each hex of the board.</summary>
    /// <remarks>
    /// <para>Purpose: Builds one shared triangle-fan mesh around the origin, then places a copy at each hex center.</para>
    /// <para>When to use: Once, from the main script, after the board and layout are created.</para>
    /// <para>Expected outcome: The view holds one child per hex, lying at height zero.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The board or the layout is null.</exception>
    public void Build(HexBoard board, HexLayout layout)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(layout);

        _layout = layout;
        _baseMaterial = new StandardMaterial3D { AlbedoColor = HexColor };
        _selectedMaterial = new StandardMaterial3D { AlbedoColor = SelectedColor };
        ArrayMesh mesh = BuildHexMesh(layout);
        foreach (HexCoordinate hex in board.Hexes)
        {
            var node = new MeshInstance3D
            {
                Name = $"Hex_{hex.Q}_{hex.R}",
                Mesh = mesh,
                MaterialOverride = _baseMaterial,
                Position = ToWorld(layout.CenterOf(hex), 0f),
            };
            AddChild(node);
            _hexNodes[hex] = node;
        }

        _token.Mesh = new CylinderMesh
        {
            TopRadius = (float)layout.HexSize * 0.35f,
            BottomRadius = (float)layout.HexSize * 0.35f,
            Height = TokenHeight,
        };
        _token.MaterialOverride = new StandardMaterial3D { AlbedoColor = TokenColor };
    }

    /// <summary>Shows a state: places the token and highlights the selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board's look in step with the state. It only displays and decides nothing.</para>
    /// <para>When to use: After every state change, and once after <see cref="Build"/>.</para>
    /// <para>Expected outcome: The token stands on its hex, and exactly the selected hex, if any, wears the highlight.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The state is null.</exception>
    /// <exception cref="InvalidOperationException">The board has not been built yet.</exception>
    public void ShowState(BoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (_layout is null || _baseMaterial is null || _selectedMaterial is null)
        {
            throw new InvalidOperationException("Build must run before ShowState.");
        }

        _token.Position = ToWorld(_layout.CenterOf(state.Token), TokenHeight / 2f);

        if (_highlighted is { } previous)
        {
            _hexNodes[previous].MaterialOverride = _baseMaterial;
        }

        _highlighted = state.Selected;
        if (state.Selected is { } selected)
        {
            _hexNodes[selected].MaterialOverride = _selectedMaterial;
        }
    }

    /// <summary>Converts a ground-plane point to a world position at a given height.</summary>
    /// <remarks>
    /// <para>Purpose: Bridges the engine-free point type and Godot's vector.</para>
    /// <para>When to use: Whenever a hex or the token is placed.</para>
    /// <para>Expected outcome: A vector with the point's X and Z and the given Y.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Vector3 ToWorld(PlanePoint point, float height) => new((float)point.X, height, (float)point.Z);

    /// <summary>Builds the shared hex mesh as a triangle fan around the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the one mesh every hex reuses. Triangles run clockwise as seen from above, which Godot treats as the front face, so culling stays on.</para>
    /// <para>When to use: Only from <see cref="Build"/>.</para>
    /// <para>Expected outcome: A mesh of six upward-facing triangles at about 95 percent of the hex size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ArrayMesh BuildHexMesh(HexLayout layout)
    {
        IReadOnlyList<PlanePoint> corners = layout.CornersOf(new HexCoordinate(0, 0));
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        surface.SetNormal(Vector3.Up);
        for (int i = 0; i < corners.Count; i++)
        {
            PlanePoint current = corners[i];
            PlanePoint next = corners[(i + 1) % corners.Count];
            surface.AddVertex(Vector3.Zero);
            surface.AddVertex(new Vector3((float)current.X * DrawnShare, 0f, (float)current.Z * DrawnShare));
            surface.AddVertex(new Vector3((float)next.X * DrawnShare, 0f, (float)next.Z * DrawnShare));
        }

        return surface.Commit();
    }
}
