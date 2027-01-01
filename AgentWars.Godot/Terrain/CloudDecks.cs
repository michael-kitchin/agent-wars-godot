using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The two cloud sheets over the chunks of a map that hold rain or snow.</summary>
/// <remarks>
/// <para>Purpose: A coarse copy of a terrain chunk for each sheet, in the chunk's column, so that the clouds wrap with the terrain.</para>
/// <para>When to use: By <see cref="MapWeather"/>, which gives it each new grid.</para>
/// <para>Expected outcome: Sheets over the cloudy chunks only, hidden when the Clouds switch is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CloudDecks
{
    private const string ShaderPath = "res://Terrain/cloud_deck.gdshader";

    /// <summary>The margin of a sheet's box for the ground around its chunk that its vertices rise with.</summary>
    private const float BoxMargin = 4f;

    private readonly TerrainView _terrain;

    private readonly ShaderMaterial[] _materials;

    private readonly Dictionary<int, MeshInstance3D[]> _chunks = [];

    private ImmutableArray<bool> _cloudy = [];

    private readonly int _step;

    /// <summary>Makes the sheets' materials for a built terrain.</summary>
    /// <param name="terrain">The terrain, with its cell textures set.</param>
    public CloudDecks(TerrainView terrain)
    {
        _terrain = terrain;
        SurfaceMesh mesh = terrain.Ground!.Mesh;
        double spacing = Math.Max(mesh.WorldWidth / mesh.Columns, mesh.WorldDepth / mesh.Rows);
        _step = Math.Max(1, (int)Math.Ceiling(1.0 / spacing));
        float ring = Math.Max((float)WeatherLook.CloudSmoothing, (float)(_step * spacing));
        _materials =
        [
            MakeMaterial(ring, (MapDrawOrder.LowerCloudSheet, WeatherLook.LowerCloudHeight, WeatherLook.LowerCloudOpacity), Vector2.Zero),
            MakeMaterial(ring, (MapDrawOrder.UpperCloudSheet, WeatherLook.UpperCloudHeight, WeatherLook.UpperCloudOpacity), new Vector2(37.2f, 11.7f)),
        ];
    }

    /// <summary>Shows sheets over the chunks that hold cloud.</summary>
    /// <remarks>
    /// <para>Purpose: A chunk's sheets are made the first time it holds cloud and kept, and only the new ones are fitted to the ground, because a scan of a chunk's heights takes milliseconds.</para>
    /// <para>When to use: With each new grid.</para>
    /// <para>Expected outcome: The sheets over cloudy chunks show, unless the Clouds switch is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cloudy">Whether each chunk holds rain or snow, by column times the split plus row.</param>
    public void Show(ImmutableArray<bool> cloudy)
    {
        _cloudy = cloudy;
        for (int index = 0; index < cloudy.Length; index++)
        {
            if (cloudy[index] && !_chunks.ContainsKey(index))
            {
                MeshInstance3D[] sheets = MakeChunk(index);
                Fit(index, sheets);
                _chunks[index] = sheets;
            }
        }

        ApplySwitches();
        int vertices = _chunks.Where(chunk => _cloudy[chunk.Key]).Sum(chunk => chunk.Value.Sum(sheet => ((ArrayMesh)sheet.Mesh).SurfaceGetArrayLen(0)));
        GameLog.Debug("Cloud sheets hold {0} vertices", vertices);
    }

    /// <summary>Shows or hides the sheets for the Clouds switch.</summary>
    public void ApplySwitches()
    {
        bool on = LookSwitches.IsOn(LookEffect.Clouds);
        foreach ((int index, MeshInstance3D[] sheets) in _chunks)
        {
            foreach (MeshInstance3D sheet in sheets)
            {
                sheet.Visible = on && _cloudy[index];
            }
        }
    }

    /// <summary>Fits every sheet's box to the ground again.</summary>
    /// <remarks>
    /// <para>Purpose: The vertex shader lifts the sheets over the ground, so their boxes follow the relief.</para>
    /// <para>When to use: After a relief change.</para>
    /// <para>Expected outcome: The boxes hold the sheets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Refresh()
    {
        foreach ((int index, MeshInstance3D[] sheets) in _chunks)
        {
            Fit(index, sheets);
        }
    }

    /// <summary>Fits a chunk's sheets' box to the ground under the chunk.</summary>
    /// <param name="index">The chunk, by column times the split plus row.</param>
    /// <param name="sheets">Its sheets.</param>
    private void Fit(int index, MeshInstance3D[] sheets)
    {
        SurfaceMesh mesh = _terrain.Ground!.Mesh;
        (int column, int row) = Math.DivRem(index, TerrainView.Split);
        int across = mesh.Columns / TerrainView.Split;
        int down = mesh.Rows / TerrainView.Split;
        (double low, double high) = _terrain.Ground.HeightRange(column * across, (column + 1) * across, row * down, (row + 1) * down);
        float x = (float)mesh.XAt(column * across);
        float z = (float)mesh.ZAt(row * down);
        var box = new Aabb(
            new Vector3(x, (float)low - BoxMargin, z),
            new Vector3((float)mesh.XAt((column + 1) * across) - x, (float)(high - low + WeatherLook.UpperCloudHeight) + (2f * BoxMargin), (float)mesh.ZAt((row + 1) * down) - z));
        foreach (MeshInstance3D sheet in sheets)
        {
            sheet.CustomAabb = box;
        }
    }

    /// <summary>Makes a sheet's material and registers it for the ground's numbers and the weather.</summary>
    /// <param name="ring">The search radius around a vertex.</param>
    /// <param name="sheet">The draw priority, the height above the ground and the greatest opacity.</param>
    /// <param name="shift">The shift of the patches.</param>
    private ShaderMaterial MakeMaterial(float ring, (int Priority, double Height, double Opacity) sheet, Vector2 shift)
    {
        var material = new ShaderMaterial { Shader = KeptResources.Load<Shader>(ShaderPath), RenderPriority = sheet.Priority };
        GroundLineMaterials.CopySurface(_terrain, material);
        material.SetShaderParameter("lift", (float)sheet.Height);
        material.SetShaderParameter("ring_radius", ring);
        material.SetShaderParameter("patch_frequency", (float)WeatherLook.CloudPatchFrequency);
        material.SetShaderParameter("patch_shift", shift);
        material.SetShaderParameter("greatest_opacity", (float)sheet.Opacity);
        material.SetShaderParameter("snow_thinning", (float)WeatherLook.SnowCloudThinning);
        material.SetShaderParameter("rain_edge", new Vector2((float)WeatherLook.RainCloudEdge.From, (float)WeatherLook.RainCloudEdge.To));
        material.SetShaderParameter("rain_shade", new Vector2((float)WeatherLook.RainCloudShade.Rim, (float)WeatherLook.RainCloudShade.Core));
        material.SetShaderParameter("rain_cloud", TerrainUniforms.SourceColorOf(WeatherLook.RainCloudColor));
        material.SetShaderParameter("snow_cloud", TerrainUniforms.SourceColorOf(WeatherLook.SnowCloudColor));
        _terrain.RegisterLineMaterial(material);
        _terrain.Weather.Register(material);
        return material;
    }

    /// <summary>Makes the two sheets of a chunk in its column.</summary>
    /// <param name="index">The chunk, by column times the split plus row.</param>
    private MeshInstance3D[] MakeChunk(int index)
    {
        (int column, int row) = Math.DivRem(index, TerrainView.Split);
        SurfaceMesh mesh = _terrain.Ground!.Mesh;
        int across = mesh.Columns / TerrainView.Split;
        int down = mesh.Rows / TerrainView.Split;
        ArrayMesh coarse = TerrainView.BuildChunk(mesh, column * across, row * down, across, down, _step);
        MeshInstance3D[] sheets =
        [
            .. _materials.Select(material =>
            {
                var sheet = new MeshInstance3D
                {
                    Mesh = coarse,
                    MaterialOverride = material,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Layers = MapLayers.Drawn,
                };
                _terrain.ColumnAt(column).AddChild(sheet);
                return sheet;
            }),
        ];
        GC.KeepAlive(coarse);
        return sheets;
    }
}
