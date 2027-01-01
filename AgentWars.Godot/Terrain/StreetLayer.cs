using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the streets and paved tint of the urban cells.</summary>
/// <remarks>
/// <para>Purpose: One mesh for each terrain chunk that has an explored urban hex, as a child of its column, so the overlay follows the columns across the date line. The patches are made once, when the map or battle loads (<see cref="StreetGrid"/>), because the set of urban cells never changes. A hex that the seat has not explored has none, and a change of the explored hexes rebuilds only the chunks that changed. The overlay casts no shadow and takes no click.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/> once and <see cref="Hide"/> when the explored hexes change, and add it to the scene's layers so that it follows the relief and the Urban blocks and rubble switch.</para>
/// <para>Expected outcome: Streets on every urban cell of an explored hex, shown while the effect is on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StreetLayer : IGroundLayer, ILookSwitchLayer
{
    /// <summary>The terrain that the overlay lies on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The patches by chunk.</summary>
    private readonly Dictionary<(int Column, int Row), List<StreetPatch>> _chunks = [];

    /// <summary>The meshes that stand now.</summary>
    private readonly Dictionary<(int Column, int Row), (MeshInstance3D Node, Aabb Ground)> _nodes = [];

    /// <summary>The material of every mesh.</summary>
    private readonly Lazy<ShaderMaterial> _material;

    /// <summary>The cells whose overlay is left out now.</summary>
    private HashSet<HexCell> _hidden = [];

    /// <summary>The lowest and highest ground, for the boxes of the meshes.</summary>
    private (float Low, float High) _heights;

    /// <summary>Makes the layer's material and groups the patches.</summary>
    /// <remarks>
    /// <para>Purpose: The material takes the terrain's height, cover and mark textures, then follows its shared numbers.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: A layer with no meshes until <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="patches">The patches of the map.</param>
    public StreetLayer(TerrainView terrain, ImmutableArray<StreetPatch> patches)
    {
        _terrain = terrain;
        _material = new Lazy<ShaderMaterial>(() => MaterialOf(terrain));
        SurfaceFrame frame = terrain.Ground!.Surface.Frame;
        foreach (StreetPatch patch in patches)
        {
            WorldPoint middle = frame.WorldAt(HexGrid.Center(patch.Hex));
            int row = Math.Clamp((int)Math.Floor(((middle.Z / frame.WorldDepth) + 0.5) * TerrainColumns.Count), 0, TerrainColumns.Count - 1);
            (int, int) key = (TerrainColumns.IndexOf(frame, middle.X), row);
            if (!_chunks.TryGetValue(key, out List<StreetPatch>? list))
            {
                list = [];
                _chunks[key] = list;
            }

            list.Add(patch);
        }

        _heights = ((float)terrain.Ground.MinHeight, (float)terrain.Ground.MaxHeight);
    }

    /// <summary>Makes the material, which follows the terrain's heights, water and hex marks.</summary>
    /// <param name="terrain">The terrain view.</param>
    private static ShaderMaterial MaterialOf(TerrainView terrain)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/street_grid.gdshader"), RenderPriority = MapDrawOrder.StreetGrid };
        GroundLineMaterials.CopySurface(terrain, material);
        TerrainUniforms.ApplyHexGrid(material);
        material.SetShaderParameter("line_color", TerrainUniforms.ShaderColor(StreetSizes.LineColor, StreetSizes.LineOpacity));
        material.SetShaderParameter("tint_color", TerrainUniforms.ShaderColor(StreetSizes.TintColor, StreetSizes.TintOpacity));
        material.SetShaderParameter("line_share", (float)StreetSizes.LineShare);
        material.SetShaderParameter("full_px", (float)StreetSizes.FullPixels);
        material.SetShaderParameter("gone_px", (float)StreetSizes.GonePixels);
        DimmingLayer.Switch(material);
        terrain.RegisterLineMaterial(material);
        return material;
    }

    /// <summary>Builds the meshes of the explored hexes.</summary>
    /// <param name="hidden">The cells that the seat has not explored.</param>
    public void Build(HashSet<HexCell> hidden)
    {
        _hidden = hidden;
        foreach ((int, int) key in _chunks.Keys)
        {
            Rebuild(key);
        }
    }

    /// <summary>Follows a change of the explored hexes.</summary>
    /// <param name="hidden">The cells that the seat has not explored.</param>
    public void Hide(HashSet<HexCell> hidden)
    {
        HashSet<HexCell> changed = [.. _hidden];
        changed.SymmetricExceptWith(hidden);
        if (changed.Count == 0)
        {
            return;
        }

        _hidden = hidden;
        foreach (((int, int) key, List<StreetPatch> patches) in _chunks)
        {
            if (patches.Any(patch => changed.Contains(patch.Hex)))
            {
                Rebuild(key);
            }
        }
    }

    /// <summary>Sets how strongly the street lines show, whatever their size on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A merged block spans the lines between its squares, so the lines of the whole map must be gone before blocks merge. A tilted view shows larger squares at its near edge, where the fade by pixels alone would leave lines under merged blocks.</para>
    /// <para>When to use: By the strategic map as the view changes. A battle never sets it.</para>
    /// <para>Expected outcome: The lines show at that share of their strength. The tint stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strength">From 0 to 1.</param>
    public void SetLineStrength(double strength) => _material.Value.SetShaderParameter("line_strength", (float)strength);

    /// <inheritdoc/>
    public void Refresh(DrawnGround ground)
    {
        _heights = ((float)ground.MinHeight, (float)ground.MaxHeight);
        foreach ((MeshInstance3D node, Aabb box) in _nodes.Values)
        {
            node.CustomAabb = WithHeights(box);
        }
    }

    /// <inheritdoc/>
    public void ApplySwitches()
    {
        if (_material.IsValueCreated)
        {
            DimmingLayer.Switch(_material.Value);
        }

        bool on = LookSwitches.IsOn(LookEffect.Blocks);
        foreach ((MeshInstance3D node, _) in _nodes.Values)
        {
            node.Visible = on;
        }
    }

    /// <summary>Stretches a box over the whole range of the ground, which the shader lifts the corners to.</summary>
    /// <param name="box">The box on the ground plane.</param>
    private Aabb WithHeights(Aabb box) => new(new Vector3(box.Position.X, _heights.Low - 1f, box.Position.Z), new Vector3(box.Size.X, _heights.High - _heights.Low + 2f, box.Size.Z));

    /// <summary>Makes one chunk's mesh again from the patches of its explored hexes.</summary>
    /// <param name="key">The column and chunk row.</param>
    private void Rebuild((int Column, int Row) key)
    {
        if (_nodes.Remove(key, out (MeshInstance3D Node, Aabb Ground) old))
        {
            old.Node.GetParent()?.RemoveChild(old.Node);
            old.Node.QueueFree();
        }

        List<Vector3> vertices = [];
        List<Vector2> grid = [];
        List<Vector2> lifts = [];
        List<int> indices = [];
        foreach (StreetPatch patch in _chunks[key].Where(patch => !_hidden.Contains(patch.Hex)))
        {
            int first = vertices.Count;
            foreach (StreetVertex corner in patch.Vertices)
            {
                vertices.Add(new Vector3((float)corner.X, 0f, (float)corner.Z));
                grid.Add(new Vector2((float)corner.U, (float)corner.V));
                lifts.Add(new Vector2((float)corner.Lift, 0f));
            }

            indices.AddRange(patch.Indices.Select(index => first + index));
        }

        if (indices.Count == 0)
        {
            return;
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = grid.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = lifts.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var box = new Aabb(vertices[0], Vector3.Zero);
        foreach (Vector3 corner in vertices)
        {
            box = box.Expand(corner);
        }

        var node = new MeshInstance3D { Name = $"Streets{key.Column}_{key.Row}", Mesh = mesh, MaterialOverride = _material.Value, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = WithHeights(box), Visible = LookSwitches.IsOn(LookEffect.Blocks) };
        GC.KeepAlive(mesh);
        _terrain.ColumnAt(key.Column).AddChild(node);
        _nodes[key] = (node, box);
    }
}
