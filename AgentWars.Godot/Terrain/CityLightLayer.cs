using System.Collections.Immutable;
using AgentWars.Core.State;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the pulsing clearance lights on the tall blocks of the cities.</summary>
/// <remarks>
/// <para>Purpose: A bead and a halo for each light, as two multimeshes for each terrain column, so they follow the columns across the date line. The lights pulse in the shaders (<c>city_light_bead.gdshader</c> and <c>city_light_halo.gdshader</c>), so the layer rebuilds only when the lights or their colors change.</para>
/// <para>When to use: Make one for a match map or a battle, call <see cref="Show"/> or <see cref="ShowBattle"/> with the lights, <see cref="Follow"/> each frame, and add it to the scene's layers.</para>
/// <para>Expected outcome: Lights on the roofs, fading out as the view widens past seven hexes, held steady under Reduce motion, and hidden while the Urban blocks and rubble effect is off. A match map holds a set for each merge step and shows those of <see cref="ShowSteps"/>, larger on merged blocks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CityLightLayer : IGroundLayer, ILookSwitchLayer
{
    /// <summary>The terrain that the lights stand over.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The block scale of the scene: 1 on the world map and the battle's block scale in a battle.</summary>
    private readonly double _scale;

    /// <summary>The bead's and the halo's materials.</summary>
    private readonly Lazy<ShaderMaterial[]> _materials;

    /// <summary>The meshes that stand now.</summary>
    private readonly List<(MultiMeshInstance3D Node, ImmutableArray<CityLight> Lights, int Step)> _nodes = [];

    /// <summary>The lights and colors given, by merge step.</summary>
    private readonly Dictionary<int, ImmutableArray<(CityLight Light, RgbColor Color)>> _shown = [];

    /// <summary>Which merge steps show, at rest step 1 until the city view says otherwise.</summary>
    private CityMergeBlend _merge = new();

    /// <summary>The lights of a battle map.</summary>
    private ImmutableArray<CityLight> _battle = [];

    /// <summary>The color of a battle's lights, by the battle hex's controller.</summary>
    private RgbColor _battleColor = CityLightLook.ColorFor(null);

    /// <summary>The strength that the materials hold.</summary>
    private double _strength;

    /// <summary>Makes an empty layer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the materials for the life of the scene.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: A layer with no lights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="scale">The scene's block scale.</param>
    public CityLightLayer(TerrainView terrain, double scale)
    {
        _terrain = terrain;
        _scale = scale;
        _materials = new Lazy<ShaderMaterial[]>(() => [MaterialOf("res://Terrain/city_light_bead.gdshader", scale), MaterialOf("res://Terrain/city_light_halo.gdshader", scale)]);
    }

    /// <summary>Shows the lights of a match map, each in its own color.</summary>
    /// <param name="lights">The lights of the explored hexes.</param>
    /// <param name="step">The merge step whose blocks carry them.</param>
    public void Show(ImmutableArray<(CityLight Light, RgbColor Color)> lights, int step = 1)
    {
        if (lights.SequenceEqual(_shown.GetValueOrDefault(step, [])))
        {
            return;
        }

        _shown[step] = lights;
        Rebuild(step);
    }

    /// <summary>Shows the lights of the merge steps that a blend holds.</summary>
    /// <remarks>
    /// <para>Purpose: The lights of every step are built with the board, and a zoom only shows and hides them.</para>
    /// <para>When to use: On each frame of a change of step, and once on the frame that ends it.</para>
    /// <para>Expected outcome: The lights of the shown and leaving steps show, by their presence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="merge">The blend, which is kept for the lights that are made later.</param>
    public void ShowSteps(CityMergeBlend merge)
    {
        _merge = merge;
        ShowNodes();
    }

    /// <summary>Shows the lights of a battle map, in the battle hex's color.</summary>
    /// <param name="lights">The lights.</param>
    public void ShowBattle(ImmutableArray<CityLight> lights)
    {
        _battle = lights;
        Show([.. lights.Select(light => (light, _battleColor))]);
    }

    /// <summary>Colors a battle's lights by the battle hex's controller.</summary>
    /// <param name="controller">The controller, or null for none.</param>
    public void TintBattle(Owner? controller)
    {
        _battleColor = CityLightLook.ColorFor(controller);
        ShowBattle(_battle);
    }

    /// <summary>Fades the lights by the view's width and holds them steady under Reduce motion.</summary>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The view's aspect.</param>
    public void Follow(CameraPose pose, double aspect)
    {
        double strength = CityLightLook.Strength(WeatherZoom.HexesAcross(pose.Distance, aspect));
        if (strength != _strength)
        {
            _strength = strength;
            ShowNodes();
        }

        if (_materials.IsValueCreated)
        {
            foreach (ShaderMaterial material in _materials.Value)
            {
                material.SetShaderParameter("strength", (float)strength);
                material.SetShaderParameter("steady", MotionSetting.Reduced);
            }
        }
    }

    /// <inheritdoc/>
    public void Refresh(DrawnGround ground)
    {
        foreach ((MultiMeshInstance3D node, ImmutableArray<CityLight> lights, int step) in _nodes)
        {
            Place(node, lights, step, ground);
        }
    }

    /// <inheritdoc/>
    public void ApplySwitches() => ShowNodes();

    /// <summary>Makes one material with the numbers of <see cref="CityLightLook"/>.</summary>
    /// <param name="path">The shader.</param>
    /// <param name="scale">The scene's block scale.</param>
    private static ShaderMaterial MaterialOf(string path, double scale)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>(path), RenderPriority = MapDrawOrder.CityLights };
        material.SetShaderParameter("floor_brightness", (float)CityLightLook.Floor);
        material.SetShaderParameter("steady_brightness", (float)CityLightLook.SteadyBrightness);
        material.SetShaderParameter("size_scale", (float)scale);
        material.SetShaderParameter("bead_size", (float)CityLightLook.BeadSize);
        material.SetShaderParameter("halo_dim", (float)CityLightLook.HaloDim);
        material.SetShaderParameter("halo_bright", (float)CityLightLook.HaloBright);
        return material;
    }

    /// <summary>Shows the meshes of the steps that show while the effect is on and the view is close enough.</summary>
    private void ShowNodes()
    {
        bool shown = _strength > 0.0 && LookSwitches.IsOn(LookEffect.Blocks);
        foreach ((MultiMeshInstance3D node, _, int step) in _nodes)
        {
            node.Visible = shown && (step == _merge.Shown || step == _merge.Leaving);
            node.SetInstanceShaderParameter("presence", (float)_merge.PresenceOf(step));
        }
    }

    /// <summary>Makes the meshes of one step again from its lights.</summary>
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
        foreach (IGrouping<int, (CityLight Light, RgbColor Color)> column in _shown[step].GroupBy(entry => TerrainColumns.IndexOf(frame, entry.Light.X)))
        {
            ImmutableArray<CityLight> lights = [.. column.Select(entry => entry.Light)];
            RgbColor[] colors = [.. column.Select(entry => entry.Color)];
            foreach (ShaderMaterial material in _materials.Value)
            {
                var quad = new QuadMesh { Size = Vector2.One };
                var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = quad, InstanceCount = lights.Length };
                GC.KeepAlive(quad);
                for (int index = 0; index < lights.Length; index++)
                {
                    RgbColor color = colors[index];
                    multi.SetInstanceColor(index, new Color(color.R / 255f, color.G / 255f, color.B / 255f).SrgbToLinear());
                }

                var node = new MultiMeshInstance3D { Name = $"CityLights{column.Key}{(step > 1 ? $"_{step}" : string.Empty)}", Multimesh = multi, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                GC.KeepAlive(multi);
                node.SetInstanceShaderParameter("growth", (float)CityMergeScale.Growth(step));
                _terrain.ColumnAt(column.Key).AddChild(node);
                Place(node, lights, step, _terrain.Ground!);
                _nodes.Add((node, lights, step));
            }
        }

        ShowNodes();
    }

    /// <summary>Stands each light over its roof at the current relief.</summary>
    /// <param name="node">The mesh.</param>
    /// <param name="lights">Its lights.</param>
    /// <param name="step">Their merge step.</param>
    /// <param name="ground">The drawn ground.</param>
    private void Place(MultiMeshInstance3D node, ImmutableArray<CityLight> lights, int step, DrawnGround ground)
    {
        double growth = CityMergeScale.Growth(step);
        var box = default(Aabb);
        for (int index = 0; index < lights.Length; index++)
        {
            CityLight light = lights[index];
            var origin = new Vector3((float)light.X, (float)(ground.HeightAt(light.X, light.Z) + CityLightLook.HeightAboveGround(light, _scale * growth)), (float)light.Z);
            node.Multimesh.SetInstanceTransform(index, new Transform3D(Basis.Identity, origin));

            // The height that the block is drawn with, by which the light sinks with it while the merge step changes.
            double drawn = light.Block is { } block ? SlopedBase.Of(ground, block, HintKinds.BlockWidth * _scale).Height : light.Top;
            node.Multimesh.SetInstanceCustomData(index, new Color((float)light.Period, (float)light.Phase, (float)drawn, 0f));
            box = index == 0 ? new Aabb(origin, Vector3.Zero) : box.Expand(origin);
        }

        node.CustomAabb = box.Grow((float)(CityLightLook.HaloBright * _scale * growth) + 0.1f);
    }
}
