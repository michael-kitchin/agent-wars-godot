using System.Collections.Immutable;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the smoke that rises from rubble.</summary>
/// <remarks>
/// <para>Purpose: One multimesh of puffs for each terrain column that holds a plume, so the plumes follow the columns across the date line. The puffs move in <c>smoke.gdshader</c>, so the layer rebuilds only when the plumes change.</para>
/// <para>When to use: Make one for a match map or a battle, call <see cref="Show"/> with the plumes and <see cref="Follow"/> each frame, and add it to the scene's layers.</para>
/// <para>Expected outcome: Plumes from a little wider than the close view inward (<see cref="SmokeLook.Strength"/>), in every weather, slow under Reduce motion and hidden while the Smoke effect is off. A match map holds a set for each merge step and shows those of <see cref="ShowSteps"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SmokeLayer : IGroundLayer, ILookSwitchLayer
{
    private readonly TerrainView _terrain;

    private readonly double _scale;

    private readonly Lazy<ShaderMaterial> _material;

    /// <summary>The meshes that stand now, each with its plumes and merge step.</summary>
    private readonly List<(MultiMeshInstance3D Node, ImmutableArray<SmokePlume> Plumes, int Step)> _nodes = [];

    /// <summary>The plumes given, by merge step.</summary>
    private readonly Dictionary<int, ImmutableArray<SmokePlume>> _shown = [];

    /// <summary>Which merge steps show, at rest step 1 until the city view says otherwise.</summary>
    private CityMergeBlend _merge = new();

    private double _strength;

    private double _clock;

    private ulong _ticks;

    /// <summary>Makes an empty layer.</summary>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="scale">The size of a plume, 1 on the world map.</param>
    public SmokeLayer(TerrainView terrain, double scale)
    {
        _terrain = terrain;
        _scale = scale;
        _material = new Lazy<ShaderMaterial>(() => MaterialOf(scale));
    }

    /// <summary>Shows the plumes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one set of plumes for each merge step.</para>
    /// <para>When to use: When the plumes of a step change.</para>
    /// <para>Expected outcome: The meshes of that step are made again, and an equal set does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plumes">The plumes of the explored rubble.</param>
    /// <param name="step">The merge step whose heaps they rise from.</param>
    public void Show(ImmutableArray<SmokePlume> plumes, int step = 1)
    {
        if (plumes.SequenceEqual(_shown.GetValueOrDefault(step, [])))
        {
            return;
        }

        _shown[step] = plumes;
        Rebuild(step);
    }

    /// <summary>Shows the plumes of the merge steps that a blend holds.</summary>
    /// <remarks>
    /// <para>Purpose: The plumes of every step are built with the board, and a zoom only shows and hides them.</para>
    /// <para>When to use: On each frame of a change of step, and once on the frame that ends it.</para>
    /// <para>Expected outcome: The plumes of the shown and leaving steps show, by their presence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="merge">The blend, which is kept for the plumes that are made later.</param>
    public void ShowSteps(CityMergeBlend merge)
    {
        _merge = merge;
        ShowNodes();
    }

    /// <summary>Fades the smoke by the view and runs its clock.</summary>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The view's aspect.</param>
    public void Follow(CameraPose pose, double aspect)
    {
        double strength = SmokeLook.Strength(WeatherZoom.HexesAcross(pose.Distance, aspect), _scale);
        ulong ticks = Time.GetTicksMsec();
        double seconds = _ticks == 0 ? 0.0 : Math.Min((ticks - _ticks) / 1000.0, 0.25);
        _ticks = ticks;
        if (strength != _strength)
        {
            _strength = strength;
            ShowNodes();
        }

        if (_nodes.Count == 0 || !_material.IsValueCreated)
        {
            return;
        }

        _clock += seconds * (MotionSetting.Reduced ? SmokeLook.ReducedRate : 1.0);
        _material.Value.SetShaderParameter("smoke_clock", (float)_clock);
        _material.Value.SetShaderParameter("strength", (float)_strength);
    }

    /// <inheritdoc/>
    public void Refresh(DrawnGround ground)
    {
        foreach ((MultiMeshInstance3D node, ImmutableArray<SmokePlume> plumes, _) in _nodes)
        {
            Place(node, plumes, ground);
        }
    }

    /// <inheritdoc/>
    public void ApplySwitches() => ShowNodes();

    private static ShaderMaterial MaterialOf(double scale)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>("res://Terrain/smoke.gdshader"), RenderPriority = MapDrawOrder.Smoke };
        material.SetShaderParameter("size_scale", (float)scale);
        material.SetShaderParameter("rise", (float)SmokeLook.Rise);
        material.SetShaderParameter("drift", (float)SmokeLook.Drift);
        material.SetShaderParameter("start_width", (float)SmokeLook.StartWidth);
        material.SetShaderParameter("end_width", (float)SmokeLook.EndWidth);
        material.SetShaderParameter("greatest_opacity", (float)SmokeLook.Opacity);
        material.SetShaderParameter("dark_smoke", TerrainUniforms.SourceColorOf(SmokeLook.Dark));
        material.SetShaderParameter("pale_smoke", TerrainUniforms.SourceColorOf(SmokeLook.Pale));
        return material;
    }

    /// <summary>Shows the plumes of the merge steps that show, while the effect is on and the view is close enough.</summary>
    private void ShowNodes()
    {
        bool shown = _strength > 0.0 && LookSwitches.IsOn(LookEffect.Smoke);
        foreach ((MultiMeshInstance3D node, _, int step) in _nodes)
        {
            node.Visible = shown && (step == _merge.Shown || step == _merge.Leaving);
            node.SetInstanceShaderParameter("presence", (float)_merge.PresenceOf(step));
        }
    }

    /// <summary>Makes the meshes of one step again from its plumes.</summary>
    /// <param name="step">The merge step.</param>
    private void Rebuild(int step)
    {
        foreach ((MultiMeshInstance3D node, _, _) in _nodes.Where(entry => entry.Step == step))
        {
            node.GetParent()?.RemoveChild(node);
            node.QueueFree();
        }

        _nodes.RemoveAll(entry => entry.Step == step);
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        foreach (IGrouping<int, SmokePlume> column in _shown[step].GroupBy(plume => TerrainColumns.IndexOf(frame, plume.X)))
        {
            ImmutableArray<SmokePlume> plumes = [.. column];
            var quad = new QuadMesh { Size = Vector2.One };
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = quad, InstanceCount = plumes.Length * SmokeLook.PuffsPerPlume };
            GC.KeepAlive(quad);
            for (int index = 0; index < plumes.Length; index++)
            {
                SmokePlume plume = plumes[index];
                for (int puff = 0; puff < SmokeLook.PuffsPerPlume; puff++)
                {
                    // Puffs of one plume are spread evenly over its period, so that the plume is unbroken.
                    double phase = (plume.Phase + ((double)puff / SmokeLook.PuffsPerPlume)) % 1.0;
                    double seed = (plume.Seed + (puff * 0.6180339887)) % 1.0;
                    multi.SetInstanceCustomData((index * SmokeLook.PuffsPerPlume) + puff, new Color((float)seed, (float)phase, (float)plume.Period, (float)plume.Growth));
                }
            }

            var node = new MultiMeshInstance3D { Name = $"Smoke{column.Key}{(step > 1 ? $"_{step}" : string.Empty)}", Multimesh = multi, MaterialOverride = _material.Value, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = MapLayers.Drawn };
            GC.KeepAlive(multi);
            _terrain.ColumnAt(column.Key).AddChild(node);
            Place(node, plumes, _terrain.Ground!);
            _nodes.Add((node, plumes, step));
        }

        ShowNodes();
    }

    /// <summary>Stands each plume on its heap at the current relief, and gives the mesh a box that holds its largest plume.</summary>
    /// <param name="node">The mesh.</param>
    /// <param name="plumes">Its plumes.</param>
    /// <param name="ground">The drawn ground.</param>
    private void Place(MultiMeshInstance3D node, ImmutableArray<SmokePlume> plumes, DrawnGround ground)
    {
        var box = default(Aabb);
        for (int index = 0; index < plumes.Length; index++)
        {
            SmokePlume plume = plumes[index];
            var origin = new Vector3((float)plume.X, (float)(ground.HeightAt(plume.X, plume.Z) + plume.Base), (float)plume.Z);
            for (int puff = 0; puff < SmokeLook.PuffsPerPlume; puff++)
            {
                node.Multimesh.SetInstanceTransform((index * SmokeLook.PuffsPerPlume) + puff, new Transform3D(Basis.Identity, origin));
            }

            box = index == 0 ? new Aabb(origin, Vector3.Zero) : box.Expand(origin);
        }

        node.CustomAabb = box.Grow((float)((SmokeLook.Rise + SmokeLook.Drift + SmokeLook.EndWidth) * _scale * plumes.Max(plume => plume.Growth)));
    }
}
