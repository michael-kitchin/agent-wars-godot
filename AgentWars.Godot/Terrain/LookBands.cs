using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Turns the camera's pose into the strengths of the map's lighting effects.</summary>
/// <remarks>
/// <para>Purpose: One place that sets, each frame, the sun's shadow reach, whether ambient occlusion is on, and the terrain shader's glint, materials, haze and waves, from the distance bands in <see cref="MapLookBands"/>, <see cref="MapHaze"/> and <see cref="SeaLook"/>. It sets a value only when it changed, so a still camera costs nothing, and it gives the engine's fade-out for the occlusion again only when the map's limits or the window's shape change it.</para>
/// <para>When to use: Make one with the lights of <see cref="MapLighting.AddTo"/>, and call <see cref="Update"/> in the map's per-frame update.</para>
/// <para>Expected outcome: The sun reaches 1.5 times the camera's distance, and the occlusion is on inside its band. A new terrain, such as a battle's, gets every value again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LookBands
{
    /// <summary>The lights.</summary>
    private readonly MapLights _lights;

    /// <summary>The camera limits of the last frame, kept so that a still map and window build none per frame.</summary>
    private readonly CameraLimitsCache _limits = new();

    /// <summary>The window's shape when the fade-out was last set, or 0.</summary>
    private double _fadeAspect;

    /// <summary>The map's largest camera distance when the fade-out was last set.</summary>
    private double _fadeMax;

    /// <summary>The terrain that the values below were last written to, or null.</summary>
    private TerrainView? _terrain;

    /// <summary>The glint's strength when it was last set, or -1.</summary>
    private double _glint = -1.0;

    /// <summary>Whether the materials were on when last set, or null before the first write.</summary>
    private bool? _materials;

    /// <summary>The haze's strength when it was last set, or -1.</summary>
    private double _haze = -1.0;

    /// <summary>The pose distance that the haze was last given, or -1.</summary>
    private double _hazePose = -1.0;

    /// <summary>The waves' strength when it was last set, or -1.</summary>
    private double _waves = -1.0;

    /// <summary>Makes the bands for some lights.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the lights to change.</para>
    /// <para>When to use: Once, with the lights of the map.</para>
    /// <para>Expected outcome: A tracker with nothing set yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lights">The sun and the environment.</param>
    public LookBands(MapLights lights) => _lights = lights;

    /// <summary>The place in the year, or null before a board was shown, which leaves the light untinted.</summary>
    private double? _season;

    /// <summary>The tint on its way to the season's, or null to take the season's at once.</summary>
    private (double R, double G, double B)? _tint;

    /// <summary>The tint that the lights have, or null to set it again.</summary>
    private (double R, double G, double B)? _applied = (1.0, 1.0, 1.0);

    /// <summary>The engine's time at the last tint step.</summary>
    private ulong _ticks;

    /// <summary>Sets the place in the year that the light takes its tint from.</summary>
    /// <remarks>
    /// <para>Purpose: A new turn, a Playback step or a recording's step changes the light.</para>
    /// <para>When to use: Each time the map or a battle shows a view, with <see cref="SeasonLight.ShareFor"/>.</para>
    /// <para>Expected outcome: The first call sets the light at once, and a later one lets it fade over about two seconds, or at once under Reduce motion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yearShare">The share of the year.</param>
    public void SetSeason(double yearShare) => _season = yearShare;

    /// <summary>Moves the lights' tint toward the season's at the latitude in the middle of the view.</summary>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="frame">The surface's frame.</param>
    private void FollowSeason(CameraPose pose, SurfaceFrame frame)
    {
        ulong ticks = Time.GetTicksMsec();
        double seconds = _ticks == 0 ? 0.0 : Math.Min((ticks - _ticks) / 1000.0, 0.25);
        _ticks = ticks;
        (double R, double G, double B) goal = (1.0, 1.0, 1.0);
        if (_season is { } season && LookSwitches.IsOn(LookEffect.Season))
        {
            goal = SeasonLight.At(season, frame.LatLngAtWorld(pose.TargetX, pose.TargetZ).Latitude);
        }

        bool atOnce = _tint is null || MotionSetting.Reduced;
        (double R, double G, double B) tint = atOnce ? goal : SeasonLight.Toward(_tint!.Value, goal, seconds);
        _tint = _season is null ? null : tint;
        if (_applied is not { } applied || Math.Max(Math.Abs(tint.R - applied.R), Math.Max(Math.Abs(tint.G - applied.G), Math.Abs(tint.B - applied.B))) > 0.002)
        {
            _applied = tint;
            MapLighting.Tint(_lights, tint);
        }
    }

    /// <summary>Colors the view's lighting again from the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: A palette change moves the background sea color.</para>
    /// <para>When to use: On the main thread, after the palette changed.</para>
    /// <para>Expected outcome: The background matches the palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Repaint()
    {
        MapLighting.Recolor(_lights);
        MapLighting.ApplyShadows(_lights);
        // The lights were set anew, and a switch may have changed, so the next update sets the tint at once.
        (_tint, _applied) = (null, null);
        (_glint, _haze, _hazePose, _waves) = (-1.0, -1.0, -1.0, -1.0);
    }

    /// <summary>Sets the terrain shader's glint, materials, haze and waves from the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: The first call for a terrain also gives its shader the sun's direction and forgets the values written to an earlier terrain, so a battle's terrain, and the map's again after it, get them all. A strength is written only when it changed by more than 0.01, and each <c>effects-off=</c> switch holds its effect at 0.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The terrain holds the strengths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="maxDistance">The map's largest camera distance.</param>
    /// <param name="terrain">The terrain.</param>
    private void SetShaderBands(double distance, double maxDistance, TerrainView terrain)
    {
        if (terrain.Material is null)
        {
            return;
        }

        if (!ReferenceEquals(terrain, _terrain))
        {
            _terrain = terrain;
            (_glint, _materials, _haze, _hazePose, _waves) = (-1.0, null, -1.0, -1.0, -1.0);
            terrain.SetSunDirection(_lights.Sun.Basis.Z);
        }

        double strength = LookSwitches.IsOn(LookEffect.Glint) ? SeaLook.GlintStrength(distance, maxDistance) : 0.0;
        if (Math.Abs(strength - _glint) > 0.01 || (strength != _glint && (strength == 0.0 || strength == 1.0)))
        {
            _glint = strength;
            terrain.SetGlintStrength(strength);
        }

        bool materials = MapLookBands.MaterialsOn(distance, maxDistance);
        if (materials != _materials)
        {
            _materials = materials;
            terrain.SetMaterialsOn(materials);
        }

        double haze = LookSwitches.IsOn(LookEffect.Haze) ? MapHaze.Strength(distance, maxDistance) : 0.0;
        if (Math.Abs(haze - _haze) > 0.002 || Math.Abs(distance - _hazePose) > distance * 0.002)
        {
            _haze = haze;
            _hazePose = distance;
            terrain.SetHaze(haze, distance);
        }

        double waves = LookSwitches.IsOn(LookEffect.Waves) ? SeaLook.WaveStrength(distance) : 0.0;
        if (Math.Abs(waves - _waves) > 0.01 || (waves != _waves && (waves == 0.0 || waves == 1.0)))
        {
            _waves = waves;
            terrain.SetWaveStrength(waves);
        }
    }

    /// <summary>Sets the strengths for the camera's pose.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the shadow reach with the camera, sets the terrain shader's bands, and switches the occlusion at the edge of its band.</para>
    /// <para>When to use: Each frame, after the camera moved.</para>
    /// <para>Expected outcome: Only changed values are written to the engine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    /// <param name="frame">The map's frame, which gives its largest camera distance.</param>
    /// <param name="terrain">The terrain shown now, which takes the shader's bands.</param>
    public void Update(CameraPose pose, double aspect, SurfaceFrame frame, TerrainView terrain)
    {
        float reach = (float)(pose.Distance * MapLight.ShadowReach);
        if (_lights.Sun.DirectionalShadowMaxDistance != reach)
        {
            _lights.Sun.DirectionalShadowMaxDistance = reach;
        }

        FollowSeason(pose, frame);
        double max = _limits.Of(frame, aspect).MaxDistance;
        SetShaderBands(pose.Distance, max, terrain);
        if (!_lights.OcclusionAvailable)
        {
            return;
        }

        bool on = LookSwitches.IsOn(LookEffect.Ssao) && MapLookBands.AmbientOcclusionOn(pose.Distance, max);
        if (on && (Math.Abs(aspect - _fadeAspect) > 1e-6 || Math.Abs(max - _fadeMax) > 1e-6))
        {
            _fadeAspect = aspect;
            _fadeMax = max;
            RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Medium, true, 0.5f, 2, (float)MapLookBands.AmbientOcclusionFadeStart(max, aspect), (float)MapLookBands.AmbientOcclusionFadeEnd(max, aspect));
        }

        if (_lights.Environment.SsaoEnabled != on)
        {
            _lights.Environment.SsaoEnabled = on;
        }
    }
}
