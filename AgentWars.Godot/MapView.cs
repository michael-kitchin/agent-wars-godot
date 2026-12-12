using System.Collections.Immutable;
using AgentWars.Core.Geometry;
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

    /// <summary>The label that describes the selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the hex ID, its terrain and its height.</para>
    /// <para>When to use: By <see cref="Select"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>, empty with no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _info = null!;

    /// <summary>The textures that hold each hex's look.</summary>
    /// <remarks>
    /// <para>Purpose: Updated when the selection changes.</para>
    /// <para>When to use: By <see cref="Select"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CellLookLayer? _looks;

    /// <summary>The made-up board that gives hexes their sides and fog.</summary>
    /// <remarks>
    /// <para>Purpose: Sample content until seat views drive the map.</para>
    /// <para>When to use: By <see cref="Select"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SampleBoard? _board;

    /// <summary>The sample coins.</summary>
    /// <remarks>
    /// <para>Purpose: Hover over the highest ground within their radius.</para>
    /// <para>When to use: By <see cref="SetRelief"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TokenLayer? _tokens;

    /// <summary>The trees on forest hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Stand on the drawn ground.</para>
    /// <para>When to use: By <see cref="SetRelief"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TreeLayer? _trees;

    /// <summary>The sample route.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the drawn ground.</para>
    /// <para>When to use: By <see cref="SetRelief"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private RouteLayer? _route;

    /// <summary>The picker of the loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a click's ray into a hex.</para>
    /// <para>When to use: By <see cref="OnClicked"/>.</para>
    /// <para>Expected outcome: Set when the load completes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SurfacePicker? _picker;

    /// <summary>The selected hex, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the selection flag.</para>
    /// <para>When to use: By <see cref="Select"/>.</para>
    /// <para>Expected outcome: Null at start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexCell? _selected;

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
        _info = new Label { Position = new Vector2(16f, 40f) };
        layer.AddChild(_info);
        AddChild(layer);
        _rig.Clicked += OnClicked;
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
        _rig.Clicked -= OnClicked;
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

        _board = SampleBoard.Create(loaded.Map);
        _picker = new SurfacePicker(loaded.Ground.Surface);
        ImmutableArray<CellLook> looks = _board.Looks(loaded.Ground.Surface.Cells, null);
        var offMap = new CellLook(TerrainPalette.OffMap, default, 0.0, false, false);
        _looks = new CellLookLayer(terrain.Material!, CellLookTable.EncodeColors(looks, offMap), CellLookTable.EncodeFlags(looks));
        _tokens = new TokenLayer();
        _tokens.Build(terrain, _board.Coins, _board.SideColors);
        _trees = new TreeLayer();
        _trees.Build(terrain, loaded.Map, _board.Coins);
        _route = new RouteLayer { Name = "Route" };
        AddChild(_route);
        _route.Build(terrain, RouteLine.Build(terrain.Ground!, _board.Route));
        if (_options.Select is string chosen)
        {
            SelectText(chosen);
        }

        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, _options.View, target, _options.Turn);
        _message.Text = string.Empty;
        GameLog.Info("Map {0} ready", _options.MapId);
    }

    /// <summary>Selects the hex under a click.</summary>
    /// <remarks>
    /// <para>Purpose: Casts the ray through the picker, which accepts any X on a wrapping map. A click off the map clears the selection.</para>
    /// <para>When to use: Called by the camera rig for a press that moved less than 5 pixels.</para>
    /// <para>Expected outcome: The selection and the label change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The pointer position in the viewport.</param>
    private void OnClicked(Vector2 screen)
    {
        if (_terrain?.Ground is not DrawnGround ground || _picker is null)
        {
            return;
        }

        Select(_picker.CellAt(ground, _rig.RayAt(screen)));
    }

    /// <summary>Selects a hex given as text, as the <c>select</c> option does.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a launch option select a hex as a click would.</para>
    /// <para>When to use: After the map is built.</para>
    /// <para>Expected outcome: The hex is selected, or an error is logged when it is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The H3 text.</param>
    private void SelectText(string text)
    {
        try
        {
            var cell = HexCell.Parse(text);
            if (_loaded?.Ground.Surface.Cells.Contains(cell) == true)
            {
                Select(cell);
                return;
            }
        }
        catch (ArgumentException)
        {
            // Reported below with the same message.
        }

        GameLog.Error(new ArgumentException(text), "The select option is not a hex of this map");
    }

    /// <summary>Selects a hex or clears the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Updates only the flags texture, and shows the hex ID, its terrain and its height.</para>
    /// <para>When to use: On a click or the select option.</para>
    /// <para>Expected outcome: The hex shows its selection band.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex, or null to clear.</param>
    private void Select(HexCell? cell)
    {
        if (_board is null || _looks is null || _loaded is null)
        {
            return;
        }

        _selected = cell;
        MapSurface surface = _loaded.Ground.Surface;
        _looks.UpdateFlags(CellLookTable.EncodeFlags(_board.Looks(surface.Cells, _selected)));
        _info.Text = cell is HexCell chosen ? CellDescription.Describe(_loaded.Map, surface, chosen) : string.Empty;
    }

    /// <summary>Changes the relief setting.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the terrain's height scale, and then every layer that stands on the ground, in the same frame.</para>
    /// <para>When to use: When the player picks another relief setting.</para>
    /// <para>Expected outcome: The ground, coins, trees and route follow the new height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setting">The relief setting.</param>
    public void SetRelief(ReliefExaggeration setting)
    {
        if (_terrain is null || _loaded is null || _board is null)
        {
            return;
        }

        _terrain.SetExaggeration(ExaggerationTable.Factor(setting, _loaded.Resolution, battle: false));
        DrawnGround ground = _terrain.Ground!;
        _tokens?.Refresh(ground);
        _trees?.Refresh(ground);
        _route?.Build(_terrain, RouteLine.Build(ground, _board.Route));
    }
}
