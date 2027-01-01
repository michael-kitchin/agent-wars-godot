using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the burning edges where opposing units stand in neighboring hexes.</summary>
/// <remarks>
/// <para>Purpose: A flat mesh for each terrain column that holds a front line, as a child of its column, so that the lines follow the columns across the date line. It is lifted over the city blocks, which would hide a line drawn on the ground, and drawn before the pieces, marks and names, which cover it. It casts no shadow and takes no click.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Show"/> with each board, <see cref="Follow"/> each frame, and add it to the scene's layers so that it follows the relief and the Front lines switch.</para>
/// <para>Expected outcome: A flickering band along each edge of <see cref="FrontLines.Of"/> while the effect is on. It stands still under Reduce motion.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FrontLineLayer : IGroundLayer, ILookSwitchLayer
{
    /// <summary>The terrain that the lines lie on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The material of every mesh, made with the map so that the first front line does not load the shader.</summary>
    private readonly Lazy<ShaderMaterial> _material;

    /// <summary>The meshes that stand now, with their boxes on the ground plane.</summary>
    private readonly List<(MeshInstance3D Node, Aabb Ground)> _nodes = [];

    /// <summary>The edges that the meshes show.</summary>
    private ImmutableArray<HexEdge> _edges = [];

    /// <summary>The lowest and highest ground, for the boxes of the meshes.</summary>
    private (float Low, float High) _heights;

    /// <summary>The seconds of the flicker's own clock.</summary>
    private double _clock;

    /// <summary>The engine's time at the last frame.</summary>
    private ulong _ticks;

    /// <summary>Makes the layer and its material.</summary>
    /// <param name="terrain">The built terrain.</param>
    public FrontLineLayer(TerrainView terrain)
    {
        _terrain = terrain;
        _heights = ((float)terrain.Ground!.MinHeight, (float)terrain.Ground.MaxHeight);
        _material = new Lazy<ShaderMaterial>(() => MaterialOf(terrain));
        _ = _material.Value;
    }

    /// <summary>Makes the material, which follows the terrain's heights and haze.</summary>
    /// <param name="terrain">The terrain view.</param>
    private static ShaderMaterial MaterialOf(TerrainView terrain)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/front_line.gdshader"), RenderPriority = MapDrawOrder.FrontLines };
        GroundLineMaterials.CopySurface(terrain, material);
        terrain.RegisterLineMaterial(material);
        return material;
    }

    /// <summary>Follows the front lines of a board.</summary>
    /// <remarks>
    /// <para>Purpose: The meshes are made again only when the set of edges changes.</para>
    /// <para>When to use: Each time the map or battle shows a board.</para>
    /// <para>Expected outcome: A mesh for each column with a front line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    public void Show(IUnitBoard board)
    {
        ImmutableArray<HexEdge> edges = FrontLines.Of(board);
        if (edges.SequenceEqual(_edges))
        {
            return;
        }

        _edges = edges;
        foreach ((MeshInstance3D node, _) in _nodes)
        {
            node.GetParent()?.RemoveChild(node);
            node.QueueFree();
        }

        _nodes.Clear();
        foreach (FrontLineColumn column in FrontLineStrips.Build(_terrain.Ground!.Surface.Frame, edges))
        {
            Add(column);
        }
    }

    /// <summary>Advances the flicker, which stands still under Reduce motion.</summary>
    public void Follow()
    {
        ulong ticks = Time.GetTicksMsec();
        double seconds = _ticks == 0 ? 0.0 : Math.Min((ticks - _ticks) / 1000.0, 0.25);
        _ticks = ticks;
        if (_nodes.Count == 0 || MotionSetting.Reduced)
        {
            return;
        }

        _clock += seconds;
        _material.Value.SetShaderParameter("front_clock", (float)_clock);
    }

    /// <inheritdoc/>
    public void Refresh(DrawnGround ground)
    {
        _heights = ((float)ground.MinHeight, (float)ground.MaxHeight);
        foreach ((MeshInstance3D node, Aabb box) in _nodes)
        {
            node.CustomAabb = WithHeights(box);
        }
    }

    /// <inheritdoc/>
    public void ApplySwitches()
    {
        foreach ((MeshInstance3D node, _) in _nodes)
        {
            node.Visible = LookSwitches.IsOn(LookEffect.FrontLines);
        }
    }

    /// <summary>Stretches a box over the whole range of the ground, which the shader lifts the corners to.</summary>
    /// <param name="box">The box on the ground plane.</param>
    private Aabb WithHeights(Aabb box) => new(new Vector3(box.Position.X, _heights.Low - 1f, box.Position.Z), new Vector3(box.Size.X, _heights.High - _heights.Low + 2f, box.Size.Z));

    /// <summary>Makes the mesh of one column.</summary>
    /// <param name="column">The column's strips.</param>
    private void Add(FrontLineColumn column)
    {
        var vertices = new Vector3[column.Vertices.Length];
        var paths = new Vector2[column.Vertices.Length];
        var shares = new Vector2[column.Vertices.Length];
        var box = new Aabb(new Vector3((float)column.Vertices[0].X, 0f, (float)column.Vertices[0].Z), Vector3.Zero);
        for (int index = 0; index < column.Vertices.Length; index++)
        {
            FrontLineVertex corner = column.Vertices[index];
            vertices[index] = new Vector3((float)corner.X, 0f, (float)corner.Z);
            paths[index] = new Vector2((float)corner.Along, (float)corner.Across);
            shares[index] = new Vector2((float)corner.Share, 0f);
            box = box.Expand(vertices[index]);
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = paths;
        arrays[(int)Mesh.ArrayType.TexUV2] = shares;
        arrays[(int)Mesh.ArrayType.Index] = column.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var node = new MeshInstance3D { Name = $"FrontLines{column.Column}", Mesh = mesh, MaterialOverride = _material.Value, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = WithHeights(box), Visible = LookSwitches.IsOn(LookEffect.FrontLines) };
        GC.KeepAlive(mesh);
        _terrain.ColumnAt(column.Column).AddChild(node);
        _nodes.Add((node, box));
    }
}
