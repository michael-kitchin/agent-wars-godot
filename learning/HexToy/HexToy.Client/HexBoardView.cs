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
    private const float DrawnShare = 0.95f;

    /// <summary>Height of the token cylinder above the plane.</summary>
    private const float TokenHeight = 0.5f;

    /// <summary>Flat color of every hex before any highlighting.</summary>
    private static readonly Color HexColor = new(0.35f, 0.55f, 0.4f);

    /// <summary>Color of the selected hex.</summary>
    private static readonly Color SelectedColor = new(0.9f, 0.8f, 0.3f);

    /// <summary>Color of the token.</summary>
    private static readonly Color TokenColor = new(0.8f, 0.25f, 0.25f);

    /// <summary>The mesh instance of each hex, so a highlight can find it.</summary>
    private readonly Dictionary<HexCoordinate, MeshInstance3D> _hexNodes = [];

    /// <summary>The layout the board was built with, used to place the token.</summary>
    private HexLayout? _layout;

    /// <summary>Material shared by every hex that is not selected.</summary>
    private StandardMaterial3D? _baseMaterial;

    /// <summary>Material of the selected hex.</summary>
    private StandardMaterial3D? _selectedMaterial;

    /// <summary>The hex that currently wears the selected material, if any.</summary>
    private HexCoordinate? _highlighted;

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

        var token = GetNode<MeshInstance3D>("Token");
        token.Mesh = new CylinderMesh
        {
            TopRadius = (float)layout.HexSize * 0.35f,
            BottomRadius = (float)layout.HexSize * 0.35f,
            Height = TokenHeight,
        };
        token.MaterialOverride = new StandardMaterial3D { AlbedoColor = TokenColor };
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

        GetNode<MeshInstance3D>("Token").Position = ToWorld(_layout.CenterOf(state.Token), TokenHeight / 2f);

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
    /// </remarks>
    private static Vector3 ToWorld(PlanePoint point, float height) => new((float)point.X, height, (float)point.Z);

    /// <summary>Builds the shared hex mesh as a triangle fan around the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the one mesh every hex reuses. Triangles run clockwise as seen from above, which Godot treats as the front face, so culling stays on.</para>
    /// <para>When to use: Only from <see cref="Build"/>.</para>
    /// <para>Expected outcome: A mesh of six upward-facing triangles at about 95 percent of the hex size.</para>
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
