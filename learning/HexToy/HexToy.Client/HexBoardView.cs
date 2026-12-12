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

    /// <summary>Flat color of every hex before any highlighting.</summary>
    private static readonly Color HexColor = new(0.35f, 0.55f, 0.4f);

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

        ArrayMesh mesh = BuildHexMesh(layout);
        var material = new StandardMaterial3D { AlbedoColor = HexColor };
        foreach (HexCoordinate hex in board.Hexes)
        {
            PlanePoint center = layout.CenterOf(hex);
            AddChild(new MeshInstance3D
            {
                Name = $"Hex_{hex.Q}_{hex.R}",
                Mesh = mesh,
                MaterialOverride = material,
                Position = new Vector3((float)center.X, 0f, (float)center.Z),
            });
        }
    }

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
