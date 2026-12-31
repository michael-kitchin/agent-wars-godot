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
/// <para>Expected outcome: Lights on the roofs, fading out as the view widens past seven hexes, held steady under Reduce motion, and hidden while the Urban blocks and rubble effect is off.</para>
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
    private readonly List<(MultiMeshInstance3D Node, ImmutableArray<CityLight> Lights)> _nodes = [];

    /// <summary>The lights and colors shown.</summary>
    private ImmutableArray<(CityLight Light, RgbColor Color)> _shown = [];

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
    public void Show(ImmutableArray<(CityLight Light, RgbColor Color)> lights)
    {
        if (lights.SequenceEqual(_shown))
        {
            return;
        }

        _shown = lights;
        Rebuild();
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
        foreach ((MultiMeshInstance3D node, ImmutableArray<CityLight> lights) in _nodes)
        {
            Place(node, lights, ground);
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

    /// <summary>Shows the meshes while the effect is on and the view is close enough.</summary>
    private void ShowNodes()
    {
        bool shown = _strength > 0.0 && LookSwitches.IsOn(LookEffect.Blocks);
        foreach ((MultiMeshInstance3D node, _) in _nodes)
        {
            node.Visible = shown;
        }
    }

    /// <summary>Makes the meshes again from the lights shown.</summary>
    private void Rebuild()
    {
        foreach ((MultiMeshInstance3D node, _) in _nodes)
        {
            node.GetParent()?.RemoveChild(node);
            node.QueueFree();
        }

        _nodes.Clear();
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        foreach (IGrouping<int, (CityLight Light, RgbColor Color)> column in _shown.GroupBy(entry => TerrainColumns.IndexOf(frame, entry.Light.X)))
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
                    multi.SetInstanceCustomData(index, new Color((float)lights[index].Period, (float)lights[index].Phase, 0f, 0f));
                }

                var node = new MultiMeshInstance3D { Name = $"CityLights{column.Key}", Multimesh = multi, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                GC.KeepAlive(multi);
                _terrain.ColumnAt(column.Key).AddChild(node);
                Place(node, lights, _terrain.Ground!);
                _nodes.Add((node, lights));
            }
        }

        ShowNodes();
    }

    /// <summary>Stands each light over its roof at the current relief.</summary>
    /// <param name="node">The mesh.</param>
    /// <param name="lights">Its lights.</param>
    /// <param name="ground">The drawn ground.</param>
    private void Place(MultiMeshInstance3D node, ImmutableArray<CityLight> lights, DrawnGround ground)
    {
        var box = default(Aabb);
        for (int index = 0; index < lights.Length; index++)
        {
            CityLight light = lights[index];
            var origin = new Vector3((float)light.X, (float)(ground.HeightAt(light.X, light.Z) + CityLightLook.HeightAboveGround(light, _scale)), (float)light.Z);
            node.Multimesh.SetInstanceTransform(index, new Transform3D(Basis.Identity, origin));
            box = index == 0 ? new Aabb(origin, Vector3.Zero) : box.Expand(origin);
        }

        node.CustomAabb = box.Grow((float)(CityLightLook.HaloBright * _scale) + 0.1f);
    }
}
