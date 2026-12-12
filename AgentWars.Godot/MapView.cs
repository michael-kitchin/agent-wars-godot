using AgentWars.Core.Logging;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;
using Environment = Godot.Environment;

namespace AgentWars.Godot;

/// <summary>The 3D map screen.</summary>
/// <remarks>
/// <para>Purpose: Holds the light, the environment, the camera and the terrain. It loads the map on a worker with <c>Task.Run</c>, checks each frame whether the load has completed, and then builds the nodes. Nothing posts from the worker to the main thread, so closing the program cannot crash the engine through a deferred call. A plain "Loading" label shows until the map is there, and a missing or bad pack logs an error and shows one sentence.</para>
/// <para>When to use: One instance sits under <c>Main</c>. The launch options come from the arguments after <c>--</c>.</para>
/// <para>Expected outcome: The map of the <c>map=</c> option drawn as raised ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class MapView : Node3D
{
    /// <summary>The light.</summary>
    /// <remarks>
    /// <para>Purpose: The sun, with one orthogonal shadow split whose distance follows the camera.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private DirectionalLight3D _sun = null!;

    /// <summary>The camera rig.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the camera pose and handles input.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CameraRig _rig = null!;

    /// <summary>The label for loading and errors.</summary>
    /// <remarks>
    /// <para>Purpose: One plain sentence on the screen.</para>
    /// <para>When to use: By the load.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _message = null!;

    /// <summary>The gate for engine calls from the worker.</summary>
    /// <remarks>
    /// <para>Purpose: Closed in <see cref="_ExitTree"/> before the work is cancelled.</para>
    /// <para>When to use: By the load.</para>
    /// <para>Expected outcome: One gate for the life of the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly EngineGate _gate = new();

    /// <summary>The cancellation of the load.</summary>
    /// <remarks>
    /// <para>Purpose: A newer request or closing cancels an older load.</para>
    /// <para>When to use: By the load.</para>
    /// <para>Expected outcome: Cancelled on exit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>The launch options.</summary>
    /// <remarks>
    /// <para>Purpose: What to load and how to show it.</para>
    /// <para>When to use: By the load and the build.</para>
    /// <para>Expected outcome: Parsed in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapLaunchOptions _options = new();

    /// <summary>The running load, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Polled each frame.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Null once the map is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task<LoadedMap?>? _load;

    /// <summary>The built terrain, or null before the load ends.</summary>
    /// <remarks>
    /// <para>Purpose: The ground that the camera scrolls.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TerrainView? _terrain;

    /// <summary>The loaded map, which owns the open pack.</summary>
    /// <remarks>
    /// <para>Purpose: Disposed in <see cref="_ExitTree"/>.</para>
    /// <para>When to use: By later layers.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private LoadedMap? _loaded;

    /// <summary>Tells whether the map is built and drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The screenshot waits for it.</para>
    /// <para>When to use: By <see cref="MapScreenshot"/>.</para>
    /// <para>Expected outcome: True once the terrain is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLoaded => _terrain is not null;

    /// <summary>Builds the scene parts and starts the load.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the light, the environment and the camera, reads the options, and starts the worker.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A "Loading" label and a running load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _options = MapLaunchOptions.Parse(OS.GetCmdlineUserArgs());
        foreach (string problem in _options.Problems)
        {
            GameLog.Error(new ArgumentException(problem), "Launch option problem");
        }

        GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Color,
                BackgroundColor = new Color(0.07f, 0.08f, 0.10f),
                AmbientLightSource = Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.72f, 0.76f, 0.85f),
                AmbientLightEnergy = 0.55f,
            },
        });
        _sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48f, 35f, 0f),
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            LightEnergy = 1.1f,
        };
        AddChild(_sun);
        _rig = new CameraRig { Name = "CameraRig" };
        AddChild(_rig);
        var layer = new CanvasLayer();
        _message = new Label { Text = "Loading", Position = new Vector2(16f, 12f) };
        layer.AddChild(_message);
        AddChild(layer);
        StartLoad();
        if (_options.Screenshot is string path)
        {
            AddChild(new MapScreenshot { Path = path, IsReady = () => IsLoaded });
        }
    }

    /// <summary>Builds the nodes when the load has completed, and follows the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Polls the task, so that nothing posts from the worker, and scrolls the terrain and the light with the camera.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The map appears when the load ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_load is { IsCompleted: true } finished)
        {
            _load = null;
            Finish(finished);
        }

        if (_terrain is null)
        {
            return;
        }

        _terrain.PlaceColumns(CameraFootprint.MiddleX(_rig.Pose, _rig.Aspect));
        _sun.DirectionalShadowMaxDistance = (float)(_rig.Pose.Distance * 2.5);
    }

    /// <summary>Stops the load and frees what it holds.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the gate under its lock, then cancels the work, so no engine call starts after this. The pack is disposed once the worker is done with it.</para>
    /// <para>When to use: Called by the engine when the node leaves the tree.</para>
    /// <para>Expected outcome: Closing waits for at most one image.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _gate.Close();
        _cancellation.Cancel();
        _loaded?.Pack.Dispose();
        _loaded = null;
        if (_load is not null)
        {
            _ = _load.ContinueWith(task => task.Result?.Pack.Dispose(), TaskScheduler.Default);
        }
    }

    /// <summary>Starts the load on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the packs and loads the map without blocking the main thread.</para>
    /// <para>When to use: In <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: <c>_load</c> holds the running task.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StartLoad()
    {
        string[] starts = [ProjectSettings.GlobalizePath("res://"), System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? string.Empty];
        MapLaunchOptions options = _options;
        CancellationToken token = _cancellation.Token;
        _load = Task.Run(() => MapLoader.Load(PackFolderLocator.Find(starts), options, _gate, token), token);
    }

    /// <summary>Handles a finished load.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the terrain and camera, or logs the error and shows one sentence.</para>
    /// <para>When to use: By <see cref="_Process"/> on the main thread.</para>
    /// <para>Expected outcome: The map is drawn, or the sentence is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="finished">The completed task.</param>
    private void Finish(Task<LoadedMap?> finished)
    {
        if (finished.IsCanceled)
        {
            return;
        }

        if (finished.IsFaulted)
        {
            Exception error = finished.Exception?.GetBaseException() ?? new InvalidOperationException("The load failed");
            GameLog.Error(error, "The map {0} could not be loaded", _options.MapId);
            _message.Text = $"The map '{_options.MapId}' could not be loaded. Its data may be missing or damaged.";
            return;
        }

        if (finished.Result is not LoadedMap loaded)
        {
            return;
        }

        _loaded = loaded;
        var terrain = new TerrainView { Name = "Terrain" };
        AddChild(terrain);
        terrain.Build(loaded.Images, loaded.Ground);
        _terrain = terrain;
        SurfaceFrame frame = loaded.Ground.Surface.Frame;
        ((double X, double Z) target, string? problem) = MapLoader.LookTarget(_options.Look, frame);
        if (problem is not null)
        {
            GameLog.Error(new ArgumentException(problem), "Launch option problem");
        }

        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, _options.View, target, _options.Turn);
        _message.Text = string.Empty;
        GameLog.Info("Map {0} ready", _options.MapId);
    }
}
