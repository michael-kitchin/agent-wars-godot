using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Keeps the shader values of every material that shows the weather.</summary>
/// <remarks>
/// <para>Purpose: The terrain, the models and the effects over them must read the same weather, strengths and clock, so each is set in one place.</para>
/// <para>When to use: A map's terrain holds one. Register every material that includes <c>weather_look.gdshaderinc</c> and is to show weather.</para>
/// <para>Expected outcome: A registered material holds the current values at once and follows every change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class WeatherUniforms
{
    /// <summary>The smallest change of a strength that is written.</summary>
    private const float Step = 0.005f;

    private readonly List<ShaderMaterial> _materials = [];

    private Texture2D? _cells;

    private Texture2D? _grid;

    private Vector2 _mapSize = Vector2.One;

    private bool _wraps;

    private float _ground;

    private float _cloud;

    private float _motion;

    private float _fall;

    private float _clock;

    private Vector2 _drift;

    private float _snowCover = (float)WeatherLook.SnowCover;

    /// <summary>The number of registered materials.</summary>
    public int Count => _materials.Count;

    /// <summary>Adds a material and gives it everything current.</summary>
    /// <remarks>
    /// <para>Purpose: The fixed numbers of <see cref="WeatherLook"/> go once, and the changing ones follow later.</para>
    /// <para>When to use: When a weather material is made.</para>
    /// <para>Expected outcome: The material draws the weather now in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    public void Register(ShaderMaterial material)
    {
        _materials.Add(material);
        material.SetShaderParameter("snow_color", TerrainUniforms.SourceColorOf(WeatherLook.SnowColor));
        material.SetShaderParameter("sheen_color", TerrainUniforms.SourceColorOf(WeatherLook.SheenColor));
        material.SetShaderParameter("rain_terrain_brightness", (float)WeatherLook.RainTerrainBrightness);
        material.SetShaderParameter("rain_model_brightness", (float)WeatherLook.RainModelBrightness);
        material.SetShaderParameter("rain_roughness", (float)WeatherLook.RainRoughness);
        material.SetShaderParameter("sheen_base", (float)WeatherLook.SheenBase);
        material.SetShaderParameter("sheen_shallow", (float)WeatherLook.SheenShallow);
        material.SetShaderParameter("snow_bare_up", (float)WeatherLook.SnowBareUp);
        material.SetShaderParameter("snow_full_up", (float)WeatherLook.SnowFullUp);
        material.SetShaderParameter("snow_cover", _snowCover);
        material.SetShaderParameter("heat_tint", new Vector3((float)WeatherLook.HeatRed, 1f, (float)WeatherLook.HeatBlue));
        material.SetShaderParameter("heat_add", new Vector3((float)WeatherLook.HeatAddRed, (float)WeatherLook.HeatAddGreen, 0f));
        ApplyMap(material);
        ApplyTextures(material);
        ApplyStrengths(material);
        ApplyClock(material);
    }

    /// <summary>Gives the row of each cell's weather.</summary>
    /// <param name="cells">The texture.</param>
    public void SetCells(Texture2D cells)
    {
        _cells = cells;
        _materials.ForEach(ApplyTextures);
    }

    /// <summary>Gives the coarse picture of the whole map's weather.</summary>
    /// <param name="grid">The texture.</param>
    public void SetGrid(Texture2D grid)
    {
        _grid = grid;
        _materials.ForEach(ApplyTextures);
    }

    /// <summary>Gives the map's size, which turns a place into a place on the grid.</summary>
    /// <param name="worldSize">The map's width and depth in world units.</param>
    /// <param name="wraps">Whether the map wraps.</param>
    public void SetMap(Vector2 worldSize, bool wraps)
    {
        _mapSize = worldSize;
        _wraps = wraps;
        _materials.ForEach(ApplyMap);
    }

    /// <summary>Sets how much of the color snow hides at most.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's map keeps more of its terrain's color under snow than the world map does.</para>
    /// <para>When to use: Once, when the map is built.</para>
    /// <para>Expected outcome: Every registered material, and every later one, uses the share.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cover">The share, from 0 to 1.</param>
    public void SetSnowCover(float cover)
    {
        _snowCover = cover;
        _materials.ForEach(material => material.SetShaderParameter("snow_cover", _snowCover));
    }

    /// <summary>Gives the strengths of the ground treatment, the cloud, the moving effects and the falling rain and snow.</summary>
    /// <remarks>
    /// <para>Purpose: A camera that glides changes them a little every frame.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The materials are written only on a change that shows, or when a strength reaches 0 or 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground's strength.</param>
    /// <param name="cloud">The cloud's strength.</param>
    /// <param name="motion">The strength of the shimmer.</param>
    /// <param name="fall">The strength of the falling particles.</param>
    public void SetStrengths(float ground, float cloud, float motion, float fall)
    {
        if (!Differs(ground, _ground) && !Differs(cloud, _cloud) && !Differs(motion, _motion) && !Differs(fall, _fall))
        {
            return;
        }

        (_ground, _cloud, _motion, _fall) = (ground, cloud, motion, fall);
        _materials.ForEach(ApplyStrengths);
    }

    /// <summary>Gives the weather's clock and the clouds' drift.</summary>
    /// <param name="seconds">The clock.</param>
    /// <param name="drift">How far the clouds have drifted, in world units.</param>
    public void SetClock(float seconds, Vector2 drift)
    {
        if (seconds == _clock && drift == _drift)
        {
            return;
        }

        (_clock, _drift) = (seconds, drift);
        _materials.ForEach(ApplyClock);
    }

    /// <summary>Tells whether a strength changed enough to be written.</summary>
    /// <param name="next">The new strength.</param>
    /// <param name="last">The written strength.</param>
    private static bool Differs(float next, float last) => Math.Abs(next - last) > Step || (next != last && (next is 0f or 1f));

    private void ApplyMap(ShaderMaterial material)
    {
        material.SetShaderParameter("weather_map_size", _mapSize);
        material.SetShaderParameter("weather_wraps", _wraps);
    }

    private void ApplyTextures(ShaderMaterial material)
    {
        if (_cells is not null)
        {
            material.SetShaderParameter("weather_cells", _cells);
        }

        if (_grid is not null)
        {
            material.SetShaderParameter("weather_grid", _grid);
        }
    }

    private void ApplyStrengths(ShaderMaterial material)
    {
        material.SetShaderParameter("weather_ground", _ground);
        material.SetShaderParameter("weather_cloud", _cloud);
        material.SetShaderParameter("weather_motion", _motion);
        material.SetShaderParameter("weather_fall", _fall);
    }

    private void ApplyClock(ShaderMaterial material)
    {
        material.SetShaderParameter("weather_clock", _clock);
        material.SetShaderParameter("cloud_drift", _drift);
    }
}
