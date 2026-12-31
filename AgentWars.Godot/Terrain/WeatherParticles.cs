using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The falling rain and snow around the point that the camera looks at.</summary>
/// <remarks>
/// <para>Purpose: A window of tiles that each hold the same particles. The shaders show them only where their weather lies.</para>
/// <para>When to use: A child of <see cref="MapWeather"/>, which calls <see cref="Follow"/> and <see cref="Show"/>.</para>
/// <para>Expected outcome: Particles show only when the motion strength is above 0, some chunk holds rain or snow and the Precipitation switch is on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class WeatherParticles : Node3D
{
    /// <summary>The extra room of a tile's box for the slant and the sway.</summary>
    private const float BoxMargin = 3f;

    private readonly TerrainView _terrain;

    private readonly List<(MultiMeshInstance3D Node, int Column, int Row)> _tiles = [];

    private bool _falling;

    private bool _moving;

    private (double X, double Z) _origin = (double.NaN, double.NaN);

    /// <summary>Makes the particles of a built terrain, hidden.</summary>
    /// <param name="terrain">The terrain, with its cell textures set.</param>
    public WeatherParticles(TerrainView terrain)
    {
        _terrain = terrain;
        Name = "Particles";
        AddKind(MakeRain());
        AddKind(MakeSnow());
        Refresh();
    }

    /// <summary>Tells whether any rain or snow is on the map.</summary>
    /// <param name="cloudy">Whether each chunk holds rain or snow.</param>
    public void Show(ImmutableArray<bool> cloudy)
    {
        _falling = cloudy.Contains(true);
        Reveal();
    }

    /// <summary>Moves the window to the camera's look point and shows or hides it.</summary>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="motion">The strength of the moving effects.</param>
    public void Follow(CameraPose pose, double motion)
    {
        bool moving = motion > 0.0;
        if (moving != _moving)
        {
            _moving = moving;
            Reveal();
        }

        (double X, double Z) origin = ParticleField.WindowOrigin(pose.TargetX, pose.TargetZ);
        if (origin != _origin)
        {
            _origin = origin;
            foreach ((MultiMeshInstance3D node, int column, int row) in _tiles)
            {
                node.Position = new Vector3((float)(origin.X + (column * ParticleField.TileSize)), 0f, (float)(origin.Z + (row * ParticleField.TileSize)));
            }
        }
    }

    /// <summary>Shows or hides the tiles for the Falling rain and snow switch.</summary>
    public void ApplySwitches() => Reveal();

    /// <summary>Fits the tiles' boxes to the ground's heights, which takes a scan of every height, and applies the switch.</summary>
    public void Refresh()
    {
        DrawnGround ground = _terrain.Ground!;
        (double low, double high) = ground.HeightRange(0, ground.Mesh.Columns, 0, ground.Mesh.Rows);
        float size = (float)ParticleField.TileSize;
        var box = new Aabb(
            new Vector3(-BoxMargin, (float)low, -BoxMargin),
            new Vector3(size + (2f * BoxMargin), (float)(high - low + WeatherLook.ParticleColumn + WeatherLook.RainLength), size + (2f * BoxMargin)));
        foreach ((MultiMeshInstance3D node, int _, int _) in _tiles)
        {
            node.CustomAabb = box;
        }

        Reveal();
    }

    private void Reveal() => Visible = _moving && _falling && LookSwitches.IsOn(LookEffect.Precipitation);

    /// <summary>Makes one kind's tiles, which share one set of particles.</summary>
    /// <param name="kind">The particles of one tile.</param>
    private void AddKind(MultiMesh kind)
    {
        for (int column = 0; column < ParticleField.Tiles; column++)
        {
            for (int row = 0; row < ParticleField.Tiles; row++)
            {
                var node = new MultiMeshInstance3D { Multimesh = kind, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = MapLayers.Drawn };
                AddChild(node);
                _tiles.Add((node, column, row));
            }
        }

        GC.KeepAlive(kind);
    }

    private MultiMesh MakeRain()
    {
        // Two points, the bottom end of a streak and its top, told apart by UV.y.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = new[] { Vector3.Zero, Vector3.Up };
        arrays[(int)Mesh.ArrayType.TexUV] = new[] { Vector2.Zero, Vector2.Down };
        var line = new ArrayMesh();
        line.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
        ShaderMaterial material = MakeMaterial("res://Terrain/rain.gdshader");
        material.SetShaderParameter("streak", TerrainUniforms.SourceColorOf(WeatherLook.RainStreakColor));
        material.SetShaderParameter("fall_speed", (float)WeatherLook.RainSpeed);
        material.SetShaderParameter("streak_length", (float)WeatherLook.RainLength);
        material.SetShaderParameter("slant", (float)Math.Tan(WeatherLook.RainSlantDegrees * Math.PI / 180.0));
        material.SetShaderParameter("top_opacity", (float)WeatherLook.RainTopOpacity);
        material.SetShaderParameter("bottom_opacity", (float)WeatherLook.RainBottomOpacity);
        line.SurfaceSetMaterial(0, material);
        GC.KeepAlive(material);
        return Scatter(line, "rain", WeatherLook.RainPerHex);
    }

    private MultiMesh MakeSnow()
    {
        var quad = new QuadMesh { Size = Vector2.One };
        ShaderMaterial material = MakeMaterial("res://Terrain/snow.gdshader");
        material.SetShaderParameter("fall_speed", (float)WeatherLook.SnowSpeed);
        material.SetShaderParameter("sway", (float)WeatherLook.SnowSway);
        material.SetShaderParameter("size_from", (float)WeatherLook.SnowflakeMin);
        material.SetShaderParameter("size_to", (float)WeatherLook.SnowflakeMax);
        material.SetShaderParameter("least_pixels", (float)WeatherLook.SnowflakeMinPixels);
        material.SetShaderParameter("flake_opacity", (float)WeatherLook.SnowflakeOpacity);
        quad.Material = material;
        GC.KeepAlive(material);
        return Scatter(quad, "snow", WeatherLook.SnowPerHex);
    }

    private ShaderMaterial MakeMaterial(string path)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>(path), RenderPriority = MapDrawOrder.WeatherParticles };
        GroundLineMaterials.CopySurface(_terrain, material);
        material.SetShaderParameter("column_height", (float)WeatherLook.ParticleColumn);
        _terrain.RegisterLineMaterial(material);
        _terrain.Weather.Register(material);
        return material;
    }

    private static MultiMesh Scatter(Mesh mesh, string name, int perHex)
    {
        ImmutableArray<ParticleSpot> spots = ParticleField.Offsets(name, ParticleField.CountPerTile(perHex));
        var particles = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = spots.Length };
        for (int index = 0; index < spots.Length; index++)
        {
            particles.SetInstanceTransform(index, new Transform3D(Basis.Identity, new Vector3((float)spots[index].X, 0f, (float)spots[index].Z)));
            particles.SetInstanceCustomData(index, new Color((float)spots[index].Seed, 0f, 0f, 0f));
        }

        GC.KeepAlive(mesh);

        return particles;
    }
}
