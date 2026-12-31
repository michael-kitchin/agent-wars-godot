using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The weather of one drawn map.</summary>
/// <remarks>
/// <para>Purpose: Takes each cell's weather, uploads it for the shaders, builds the coarse grid on a worker and moves the strengths, the clock and the clouds' drift with the camera.</para>
/// <para>When to use: A child of each <see cref="MapScene"/>. Its owner calls <see cref="Show"/> when the weather may have changed and <see cref="Follow"/> each frame.</para>
/// <para>Expected outcome: The registered materials show the weather. While a grid is being built the node is in the group <see cref="MapMeasurement.LoadingGroup"/>, so that a picture does not show half of the weather.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapWeather : Node3D, IGroundLayer, ILookSwitchLayer
{
    /// <summary>The frames that are drawn with a new grid before a picture may be taken.</summary>
    private const int SettleFrames = 2;

    private readonly TerrainView _terrain;

    private readonly MapSurface _surface;

    private readonly CameraLimitsCache _limits = new();

    private ImmutableArray<WeatherState> _shown;

    private readonly Image _cellsImage;

    private readonly ImageTexture _cellsTexture;

    private readonly CloudDecks _clouds;

    private readonly WeatherParticles _particles;

    private readonly HeatShimmer _shimmer;

    private ImageTexture? _gridTexture;

    /// <summary>The grid being built, with its picture, which is made on the worker too because a copy of it takes milliseconds.</summary>
    private Task<(WeatherGridImage Grid, Image Picture)>? _build;

    private int _settle;

    private bool _logged;

    private double _clock;

    private double _drift;

    private double _motion;

    /// <summary>The strength of the rain, snow and smoke that the camera's distance calls for, before Reduce motion.</summary>
    public double FallNearness { get; private set; }

    /// <summary>Makes the weather of a built terrain, mild everywhere.</summary>
    /// <param name="terrain">The terrain, with its material built.</param>
    public MapWeather(TerrainView terrain)
    {
        _terrain = terrain;
        _surface = terrain.Ground!.Surface;
        _shown = [.. Enumerable.Repeat(WeatherState.Mild, _surface.Cells.Length)];
        byte[] cells = WeatherCellTable.Encode(_shown);
        _cellsImage = Image.CreateFromData(cells.Length / 4, 1, false, Image.Format.Rgba8, cells);
        _cellsTexture = ImageTexture.CreateFromImage(_cellsImage);
        WeatherUniforms uniforms = terrain.Weather;
        uniforms.SetMap(new Vector2((float)_surface.Frame.WorldWidth, (float)_surface.Frame.WorldDepth), _surface.Frame.Wraps);
        uniforms.SetCells(_cellsTexture);
        uniforms.Register(terrain.Material!);
        _clouds = new CloudDecks(terrain);
        _particles = new WeatherParticles(terrain);
        AddChild(_particles);
        _shimmer = new HeatShimmer(terrain);
        AddChild(_shimmer);
    }

    /// <inheritdoc/>
    public void ApplySwitches()
    {
        _clouds.ApplySwitches();
        _particles.ApplySwitches();
        _shimmer.Refresh();
    }

    /// <inheritdoc/>
    public void Refresh(DrawnGround ground)
    {
        _clouds.Refresh();
        _particles.Refresh();
        _shimmer.Refresh();
    }

    /// <summary>Shows the weather of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: The ground changes at once, and the soft effects follow when the worker has built the grid. A newer call drops the result of an older one.</para>
    /// <para>When to use: With each view of a match or a battle.</para>
    /// <para>Expected outcome: Nothing happens when the weather is the one shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="byCell">The weather of each cell, in cell number order.</param>
    public void Show(ImmutableArray<WeatherState> byCell)
    {
        if (byCell.SequenceEqual(_shown))
        {
            return;
        }

        _shown = byCell;
        byte[] cells = WeatherCellTable.Encode(byCell);
        _cellsImage.SetData(cells.Length / 4, 1, false, Image.Format.Rgba8, cells);
        _cellsTexture.Update(_cellsImage);
        MapSurface surface = _surface;
        _build = Task.Run(() =>
        {
            WeatherGridImage built = WeatherGrid.Build(surface, byCell, TerrainView.Split);
            return (built, Image.CreateFromData(built.Columns, built.Rows, false, Image.Format.Rgba8, built.Rgba));
        });
        _settle = SettleFrames;
        AddToGroup(MapMeasurement.LoadingGroup);
    }

    /// <summary>Sets the strengths for the camera's pose.</summary>
    /// <remarks>
    /// <para>Purpose: The weather is quieter from far off, and the moving parts show only near. Reduce motion hides them.</para>
    /// <para>When to use: Each frame that the map is shown.</para>
    /// <para>Expected outcome: The materials hold the strengths.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The view's width over its height.</param>
    public void Follow(CameraPose pose, double aspect)
    {
        double closeness = WeatherZoom.Closeness(pose.Distance, _limits.Of(_surface.Frame, aspect).MaxDistance, aspect);
        _motion = Chrome.MotionSetting.Reduced ? 0.0 : WeatherZoom.MotionStrength(closeness);
        FallNearness = WeatherZoom.FallStrength(closeness);
        double fall = Chrome.MotionSetting.Reduced ? 0.0 : FallNearness;
        _terrain.Weather.SetStrengths((float)WeatherZoom.GroundStrength(closeness), (float)WeatherZoom.CloudStrength(closeness), (float)_motion, (float)fall);
        _particles.Follow(pose, fall);
        _shimmer.Follow(_motion);
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        if (!Chrome.MotionSetting.Reduced)
        {
            _clock += delta;
            _drift += delta * _motion * WeatherLook.CloudDrift;
            _terrain.Weather.SetClock((float)_clock, new Vector2((float)_drift, 0f));
        }

        Upload();
    }

    /// <summary>Uploads a finished grid and leaves the loading group a little later.</summary>
    /// <remarks>
    /// <para>Purpose: Polled here and not in <see cref="Follow"/>, because a map that a battle covers is not followed.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The newest grid is on the materials.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Upload()
    {
        if (_build is { IsCompleted: true } finished)
        {
            _build = null;
            if (finished.IsFaulted)
            {
                GameLog.Error(TaskFaults.CauseOf(finished, "The weather grid failed"), "The weather grid could not be built");
            }
            else
            {
                Apply(finished.Result.Grid, finished.Result.Picture);
            }
        }

        if (_build is null && IsInGroup(MapMeasurement.LoadingGroup) && --_settle < 0)
        {
            RemoveFromGroup(MapMeasurement.LoadingGroup);
            if (!_logged)
            {
                _logged = true;
                GameLog.Info("Weather drawn by {0} materials", _terrain.Weather.Count);
            }
        }
    }

    /// <summary>Uploads a grid.</summary>
    /// <param name="built">The grid.</param>
    /// <param name="image">Its picture.</param>
    private void Apply(WeatherGridImage built, Image image)
    {
        if (_gridTexture is null)
        {
            _gridTexture = ImageTexture.CreateFromImage(image);
        }
        else
        {
            _gridTexture.Update(image);
        }

        // The texture holds its own copy, so the picture, many megabytes on a large map, goes now and not at a later collection.
        image.Dispose();
        _terrain.Weather.SetGrid(_gridTexture);
        _clouds.Show(built.CloudChunks);
        _particles.Show(built.CloudChunks);
        _shimmer.Show(_shown.Contains(WeatherState.Heat));
    }
}
