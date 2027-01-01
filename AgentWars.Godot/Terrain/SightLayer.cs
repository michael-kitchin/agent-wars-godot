using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Surface;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the sight lines of a recorded turn on the ground.</summary>
/// <remarks>
/// <para>Purpose: The stage that opens an animation in a replay. The lines of a turn are merged into one mesh for each terrain column and pass (the white casing, then the color), and the rings of the new contacts are one <see cref="MultiMeshInstance3D"/> for each column. The geometry is computed on a worker by <see cref="SightMesh"/>, which reads only the ground, and the main thread only makes the meshes from its arrays. While the stage plays, each frame sets two numbers on each material: how far the lines are drawn in, and how far they have faded.</para>
/// <para>When to use: The map owns one. <see cref="Prepare"/> is called when a turn that has sight lines is loaded or starts, <see cref="Poll"/> every frame, and <see cref="Show"/> with the time into the stage.</para>
/// <para>Expected outcome: In a live match there are no sight lines, so nothing is built and nothing is drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SightLayer : IGroundLayer, IDisposable
{
    /// <summary>Half the width of a sight line. A sight line keeps the width that order lines had before they were halved.</summary>
    private const double CoreHalfWidth = 0.45;

    /// <summary>Half the width of the casing under a sight line.</summary>
    private const double CasingHalfWidth = 0.8;

    /// <summary>The shaders' name for how far the lines are drawn. One object, because a text would make a new name in every frame.</summary>
    private static readonly StringName Progress = new("progress");

    /// <summary>The shaders' name for the opacity of the whole stage.</summary>
    private static readonly StringName Fade = new("fade");

    /// <summary>The ring shader's name for how far the rings have grown.</summary>
    private static readonly StringName RingProgress = new("ring_progress");

    /// <summary>The terrain that holds the columns.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The material of the white casing. Casing, color and rings share a material each, so a frame sets two numbers on each.</summary>
    private readonly ShaderMaterial _casing = LineMaterial(MapDrawOrder.OrderLines);

    /// <summary>The material of the colored lines.</summary>
    private readonly ShaderMaterial _color = LineMaterial(MapDrawOrder.SightLines);

    /// <summary>The material of the rings.</summary>
    private readonly ShaderMaterial _ring = new() { Shader = KeptResources.Load<Shader>("res://Terrain/sight_ring.gdshader"), RenderPriority = MapDrawOrder.Playback };

    /// <summary>The meshes of the lines.</summary>
    private readonly List<MeshInstance3D> _lineNodes = [];

    /// <summary>The rings.</summary>
    private readonly List<MultiMeshInstance3D> _ringNodes = [];

    /// <summary>The lines that were prepared, or null.</summary>
    private SightLines? _lines;

    /// <summary>The worker that makes the geometry, or null.</summary>
    private Task<SightGeometry>? _task;

    /// <summary>Whether the nodes are visible.</summary>
    private bool _linesShown;

    /// <summary>Whether the rings are visible.</summary>
    private bool _ringsShown;

    /// <summary>Creates the layer.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the size of the rings once.</para>
    /// <para>When to use: Once, with the map.</para>
    /// <para>Expected outcome: A layer with nothing prepared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    public SightLayer(TerrainView terrain)
    {
        _terrain = terrain;
        _ring.SetShaderParameter("piece_radius", (float)PieceGeometry.Radius);
        _ring.SetShaderParameter("half_size", RingHalfSize);
    }

    /// <summary>Half the side of a ring's square, in world units.</summary>
    private static float RingHalfSize => (float)PieceGeometry.Radius * 3f;

    /// <summary>Starts to make the geometry of a turn's lines.</summary>
    /// <remarks>
    /// <para>Purpose: The work is done during the hold before the animation, so the stage has its lines when it starts. Lines that were prepared already are kept.</para>
    /// <para>When to use: When a turn that plays is loaded, and when its animation starts.</para>
    /// <para>Expected outcome: A worker runs, or nothing happens when the lines are the same or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines of the turn.</param>
    public void Prepare(SightLines lines)
    {
        if (ReferenceEquals(_lines, lines))
        {
            return;
        }

        Clear();
        _lines = lines;
        Start();
    }

    /// <summary>Makes the meshes when the worker is done.</summary>
    /// <remarks>
    /// <para>Purpose: Only the engine objects are made on the main thread.</para>
    /// <para>When to use: Every frame.</para>
    /// <para>Expected outcome: The nodes exist once the geometry is ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Poll()
    {
        if (_task is not { IsCompleted: true } task)
        {
            return;
        }

        _task = null;
        if (task.IsCompletedSuccessfully)
        {
            Build(task.Result);
        }
    }

    /// <summary>Draws the stage at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Sets how far the lines are drawn in and how far they have faded. Outside the stage nothing shows.</para>
    /// <para>When to use: With each moment of the playback.</para>
    /// <para>Expected outcome: The lines and rings show as <see cref="SightFrame"/> says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sightMs">The time into the sight stage, or null outside it.</param>
    public void Show(double? sightMs)
    {
        if (_lineNodes.Count == 0 && _ringNodes.Count == 0)
        {
            return;
        }

        if (sightMs is not { } elapsed)
        {
            SetVisible(false, false);
            return;
        }

        SightFrame frame = SightFrame.At(elapsed, Chrome.MotionSetting.Reduced);
        foreach (ShaderMaterial material in new[] { _casing, _color })
        {
            material.SetShaderParameter(Progress, (float)frame.Progress);
            material.SetShaderParameter(Fade, (float)frame.Alpha);
        }

        _ring.SetShaderParameter(RingProgress, (float)(frame.RingProgress ?? 0.0));
        _ring.SetShaderParameter(Fade, (float)frame.Alpha);
        SetVisible(true, frame.RingProgress is not null);
    }

    /// <summary>Frees the nodes and forgets the lines.</summary>
    /// <remarks>
    /// <para>Purpose: The playback is over or abandoned. A worker that is still running has its result dropped.</para>
    /// <para>When to use: When the playback ends.</para>
    /// <para>Expected outcome: Nothing of the lines is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        FreeNodes();
        _task = null;
        _lines = null;
    }

    /// <summary>Makes the geometry again for the new ground.</summary>
    /// <remarks>
    /// <para>Purpose: A change of the relief changes the heights that the lines follow. The lines of the turn stay off until the worker is ready.</para>
    /// <para>When to use: Called by the scene when the ground is drawn again.</para>
    /// <para>Expected outcome: The meshes are freed and a worker starts for the same lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The new ground.</param>
    public void Refresh(DrawnGround ground)
    {
        FreeNodes();
        Start();
    }

    /// <summary>Frees the nodes and the materials.</summary>
    /// <remarks>
    /// <para>Purpose: The materials are engine objects that the layer made.</para>
    /// <para>When to use: When the map leaves the tree.</para>
    /// <para>Expected outcome: Nothing is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        Clear();
        _casing.Dispose();
        _color.Dispose();
        _ring.Dispose();
    }

    /// <summary>Starts the worker for the prepared lines.</summary>
    /// <remarks>
    /// <para>Purpose: The geometry reads the ground and nothing of the scene.</para>
    /// <para>When to use: After <see cref="Prepare"/> and <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: A task, unless there are no lines or no ground yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Start()
    {
        if (_lines is not { IsEmpty: false } lines || _terrain.Ground is not { } ground)
        {
            return;
        }

        _task = Task.Run(() => SightMesh.Build(lines, ground, CoreHalfWidth, CasingHalfWidth, PieceGeometry.Radius));
    }

    /// <summary>Makes the meshes of a geometry.</summary>
    /// <remarks>
    /// <para>Purpose: One mesh for each part and one multimesh for each column of rings, under the terrain column that they lie in.</para>
    /// <para>When to use: By <see cref="Poll"/>.</para>
    /// <para>Expected outcome: The nodes exist and are hidden until <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="geometry">The geometry.</param>
    private void Build(SightGeometry geometry)
    {
        FreeNodes();
        foreach (SightPart part in geometry.Parts)
        {
            ArrayMesh shape = MeshOf(part);
            var node = new MeshInstance3D
            {
                Mesh = shape,
                MaterialOverride = part.IsCasing ? _casing : _color,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb = BoxOf(part),
                Position = new Vector3(0f, part.IsCasing ? 0f : (float)OrderLineLook.CoreLift, 0f),
                Visible = false,
            };
            GC.KeepAlive(shape);
            _terrain.ColumnAt(part.Column).AddChild(node);
            _lineNodes.Add(node);
        }

        foreach (IGrouping<int, SightRingPlace> column in geometry.Rings.GroupBy(ring => ring.Column))
        {
            SightRingPlace[] places = [.. column];
            var quad = new QuadMesh { Size = new Vector2(RingHalfSize * 2f, RingHalfSize * 2f), Orientation = PlaneMesh.OrientationEnum.Y };
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = quad, InstanceCount = places.Length };
            GC.KeepAlive(quad);
            for (int index = 0; index < places.Length; index++)
            {
                multi.SetInstanceTransform(index, new Transform3D(Basis.Identity, new Vector3((float)places[index].X, (float)places[index].Y, (float)places[index].Z)));
                multi.SetInstanceColor(index, TokenLayer.ToColor(places[index].Color));
            }

            var node = new MultiMeshInstance3D
            {
                Multimesh = multi,
                MaterialOverride = _ring,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb = RibbonMeshes.Box([.. places.SelectMany(place => new[] { (place.X - RingHalfSize, place.Y, place.Z - RingHalfSize), (place.X + RingHalfSize, place.Y, place.Z + RingHalfSize) })]),
                Visible = false,
            };
            GC.KeepAlive(multi);
            _terrain.ColumnAt(column.Key).AddChild(node);
            _ringNodes.Add(node);
        }

        _linesShown = false;
        _ringsShown = false;
    }

    /// <summary>Shows or hides the nodes when that changes.</summary>
    /// <remarks>
    /// <para>Purpose: A frame that changes nothing touches no node.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The visibility of the nodes matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">Whether the lines show.</param>
    /// <param name="rings">Whether the rings show.</param>
    private void SetVisible(bool lines, bool rings)
    {
        if (lines != _linesShown)
        {
            _linesShown = lines;
            _lineNodes.ForEach(node => node.Visible = lines);
        }

        if (rings != _ringsShown)
        {
            _ringsShown = rings;
            _ringNodes.ForEach(node => node.Visible = rings);
        }
    }

    /// <summary>Frees every node.</summary>
    /// <remarks>
    /// <para>Purpose: The meshes belong to one turn.</para>
    /// <para>When to use: When the lines end, change or are made again.</para>
    /// <para>Expected outcome: No node is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FreeNodes()
    {
        _lineNodes.ForEach(node => node.QueueFree());
        _ringNodes.ForEach(node => node.QueueFree());
        _lineNodes.Clear();
        _ringNodes.Clear();
        _linesShown = false;
        _ringsShown = false;
    }

    /// <summary>Makes a mesh from a part.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the arrays into the engine's.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A mesh with vertex colors and texture coordinates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    private static ArrayMesh MeshOf(SightPart part)
    {
        int count = part.Positions.Length / 3;
        var vertices = new Vector3[count];
        var uvs = new Vector2[count];
        var colors = new Color[count];
        for (int index = 0; index < count; index++)
        {
            vertices[index] = new Vector3(part.Positions[index * 3], part.Positions[(index * 3) + 1], part.Positions[(index * 3) + 2]);
            uvs[index] = new Vector2(part.Uvs[index * 2], part.Uvs[(index * 2) + 1]);
            colors[index] = new Color(part.Colors[index * 4], part.Colors[(index * 4) + 1], part.Colors[(index * 4) + 2], part.Colors[(index * 4) + 3]);
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new GodotArray();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = part.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Gives the box around a part, with room to spare.</summary>
    /// <remarks>
    /// <para>Purpose: The meshes are merged and follow the terrain, so each carries its own box, which keeps the engine from culling a line that is on screen.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    private static Aabb BoxOf(SightPart part) =>
        RibbonMeshes.Box([.. Enumerable.Range(0, part.Positions.Length / 3).Select(index => ((double)part.Positions[index * 3], (double)part.Positions[(index * 3) + 1], (double)part.Positions[(index * 3) + 2]))]);

    /// <summary>Makes the material of the lines.</summary>
    /// <remarks>
    /// <para>Purpose: Casing and color share the shader and differ in their draw order.</para>
    /// <para>When to use: By the field initializers.</para>
    /// <para>Expected outcome: A material with its priority.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="priority">The render priority.</param>
    private static ShaderMaterial LineMaterial(int priority) => new() { Shader = KeptResources.Load<Shader>("res://Terrain/sight_line.gdshader"), RenderPriority = priority };
}
