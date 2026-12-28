using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot;

/// <summary>The 3D map screen.</summary>
/// <remarks>
/// <para>Purpose: Holds the light, the environment, the camera and the terrain. It loads the map on a worker with <c>Task.Run</c>, checks each frame whether the load has completed, and then builds the nodes. Nothing posts from the worker to the main thread, so closing the program cannot crash the engine through a deferred call. A plain "Loading" label shows until the map is there, and a missing or bad pack logs an error and shows one sentence.</para>
/// <para>When to use: One instance sits under <c>Main</c>. The launch options come from the arguments after <c>--</c>.</para>
/// <para>Expected outcome: The map of the <c>map=</c> option drawn as raised ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class MapView : Node3D, IMeasuredScreen
{
    /// <summary>The look bands of the lights.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the sun's shadow reach with the camera and switches the ambient occlusion by its band.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private LookBands _bands = null!;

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
    /// <para>Purpose: Closing the program cancels the running load.</para>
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

    /// <summary>The scene that is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic map or the open battle. Clicks, selection and relief act on it.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: Null until the map loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapScene? _scene;

    /// <summary>The strategic map scene.</summary>
    /// <remarks>
    /// <para>Purpose: Kept in memory and hidden while a battle is open.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: Null until the map loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapScene? _strategic;

    /// <summary>The camera state of the strategic map.</summary>
    /// <remarks>
    /// <para>Purpose: Saved when a battle opens and restored when it closes.</para>
    /// <para>When to use: By <see cref="CloseBattle"/>.</para>
    /// <para>Expected outcome: Set while a battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CameraState _strategicCamera;

    /// <summary>The open battle scene.</summary>
    /// <remarks>
    /// <para>Purpose: Freed when the battle closes.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: Null when no battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapScene? _battle;

    /// <summary>The battle that is loading.</summary>
    /// <remarks>
    /// <para>Purpose: A worker builds the battle, and <see cref="_Process"/> polls it.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: Null when none is loading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Task<SceneContent?>? _battleLoad;

    /// <summary>The hex that the loading battle opens from.</summary>
    /// <remarks>
    /// <para>Purpose: Names the battle camera target.</para>
    /// <para>When to use: By <see cref="FinishBattle"/>.</para>
    /// <para>Expected outcome: Set while a battle loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexCell _battleHex;

    /// <summary>The relief setting in use.</summary>
    /// <remarks>
    /// <para>Purpose: A new scene starts at the same setting.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: Starts as the launch option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ReliefExaggeration _relief;

    /// <summary>Tells whether the map is built and drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The screenshot waits for it.</para>
    /// <para>When to use: By <see cref="MapScreenshot"/>.</para>
    /// <para>Expected outcome: True once the terrain is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLoaded => _scene is not null && (_options.Battle is null || _battle is not null);

    /// <summary>Tells whether the map or the battle of the launch options could not be shown.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="IsLoaded"/> then never becomes true, so a run that waits for it must stop instead of waiting forever.</para>
    /// <para>When to use: By <see cref="MapScreenshot"/> and <see cref="MapMeasurement"/>.</para>
    /// <para>Expected outcome: False until a load fails or the battle option names no hex of the map, and false again when another map is picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFailed { get; private set; }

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
        _bands = new LookBands(MapLighting.AddTo(this));
        _rig = new CameraRig { Name = "CameraRig" };
        AddChild(_rig);
        var layer = new CanvasLayer();
        _message = new Label { Text = "Loading", Position = new Vector2(16f, 12f) };
        layer.AddChild(_message);
        _info = new Label { Position = new Vector2(16f, 40f) };
        layer.AddChild(_info);
        AddChild(layer);
        _relief = MapLoader.ParseRelief(_options.Relief);
        _rig.Clicked += OnClicked;
        StartLoad();
        MapLaunchActions.Attach(this, _options);
    }

    /// <summary>Polls the loads and keeps the ground columns under the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes a map or battle load on the main thread, then places the columns of the scene and sets the shadow distance.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The scene follows the camera.</para>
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

        if (_battleLoad is { IsCompleted: true } battle)
        {
            _battleLoad = null;
            FinishBattle(battle);
        }

        if (_scene is null)
        {
            return;
        }

        _scene.Terrain.PlaceColumns(_scene.Ground.Surface.Frame.Wraps ? CameraFootprint.MiddleX(_rig.Pose, _rig.Aspect) : 0.0);
        _bands.Update(_rig.Pose, _rig.Aspect, _scene.Ground.Surface.Frame, _scene.Terrain);
        _scene.ShowHintsFor(_rig.Pose.Distance);
        _scene.Weather.Follow(_rig.Pose, _rig.Aspect);
        _scene.TurnSamples(_rig.Pose);
    }

    /// <summary>Stops the work when the node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the gate for engine calls, cancels the loads and disposes the elevation pack once no worker uses it.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No worker waits on the main thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _rig.Clicked -= OnClicked;
        _gate.Close();
        _cancellation.Cancel();
        MapLoader.DisposeWhenIdle(_loaded, _load, _battleLoad);
        _loaded = null;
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

    /// <summary>Finishes the strategic load on the main thread.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the scene from the content that the worker made, points the camera and shows the selection or battle of the launch options.</para>
    /// <para>When to use: From <see cref="_Process"/> when the load task completes.</para>
    /// <para>Expected outcome: The map is drawn and the message is cleared, or an error is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="finished">The completed load.</param>
    private void Finish(Task<LoadedMap?> finished)
    {
        if (finished.IsCanceled)
        {
            return;
        }

        if (finished.IsFaulted)
        {
            GameLog.Error(TaskFaults.CauseOf(finished, "The load failed"), "The map {0} could not be loaded", _options.MapId);
            _message.Text = $"The map '{_options.MapId}' could not be loaded. Its data may be missing or damaged.";
            HasFailed = true;
            return;
        }

        if (finished.Result is not LoadedMap loaded)
        {
            return;
        }

        _loaded = loaded;
        var scene = new MapScene { Name = "Strategic" };
        AddChild(scene);
        scene.Build(loaded.Content);
        scene.Repainted += () =>
        {
            _bands.Repaint();
            scene.ApplyLooks(loaded.Content.Looks(scene.Selected));
        };
        _strategic = scene;
        _scene = scene;
        SurfaceFrame frame = scene.Ground.Surface.Frame;
        ((double X, double Z) target, string? problem) = MapLoader.LookTarget(_options.Look, frame);
        if (problem is not null)
        {
            GameLog.Error(new ArgumentException(problem), "Launch option problem");
        }

        if (_options.Select is string chosen)
        {
            SelectText(chosen);
        }

        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, _options.View, target, _options.Turn);
        if (_options.Weather is { } weather)
        {
            scene.Weather.Show(ProofWeatherField.For(scene.Cells, HexCell.TryParse(_options.Look ?? string.Empty), weather));
        }

        _message.Text = string.Empty;
        GameLog.Info("Map {0} ready", _options.MapId);
        if (_options.Battle is string battle)
        {
            OpenBattleText(battle);
        }
    }

    /// <summary>Handles a click on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the cell under the click and selects it.</para>
    /// <para>When to use: When the camera rig reports a click that was not a drag.</para>
    /// <para>Expected outcome: The cell is selected, or the selection is cleared on empty ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The click position in the window.</param>
    private void OnClicked(Vector2 screen)
    {
        if (_scene is null)
        {
            return;
        }

        Select(_scene.PickAt(_rig.RayAt(screen)));
    }

    /// <summary>Selects the cell named by a launch option.</summary>
    /// <remarks>
    /// <para>Purpose: Parses the text and selects the cell when it is on the scene.</para>
    /// <para>When to use: At start, for the select option.</para>
    /// <para>Expected outcome: The cell is selected, or an error is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The H3 text of the cell.</param>
    private void SelectText(string text)
    {
        if (HexCell.TryParse(text) is HexCell cell && _scene?.Cells.Contains(cell) == true)
        {
            Select(cell);
            return;
        }

        GameLog.Error(new ArgumentException(text), "The select option is not a hex of this map");
    }

    /// <summary>Selects a cell or clears the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Updates the scene and the info label.</para>
    /// <para>When to use: On a click and for the select option.</para>
    /// <para>Expected outcome: The selected cell is highlighted and described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell, or null to clear.</param>
    private void Select(HexCell? cell) => _info.Text = _scene?.Select(cell) ?? string.Empty;

    /// <summary>Tells whether a battle is open or loading.</summary>
    /// <remarks>
    /// <para>Purpose: A battle cannot open while another is open or loading.</para>
    /// <para>When to use: By <see cref="OpenBattle"/>.</para>
    /// <para>Expected outcome: True from the request until the battle is closed with Escape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle => _battle is not null || _battleLoad is not null;

    /// <summary>Opens a battle on a strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the battle surface on a worker. When it is done, the strategic map is hidden and the battle is shown.</para>
    /// <para>When to use: By the option or a future screen.</para>
    /// <para>Expected outcome: The battle appears after its load, or an error is logged. Nothing happens while another battle loads or is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    public void OpenBattle(HexCell hex)
    {
        if (_loaded is not LoadedMap loaded || InBattle || _strategic?.Cells.Contains(hex) != true)
        {
            return;
        }

        _battleHex = hex;
        _message.Text = "Loading the battle";
        CancellationToken token = _cancellation.Token;
        ReliefExaggeration relief = _relief;
        _battleLoad = Task.Run(() => BattleLoader.Load(loaded.Map, loaded.Pack, hex, relief, _gate, token), token);
    }

    /// <summary>Opens the battle that a launch option names.</summary>
    /// <remarks>
    /// <para>Purpose: Parses the text and calls <see cref="OpenBattle"/>.</para>
    /// <para>When to use: At start, for the battle option.</para>
    /// <para>Expected outcome: A battle opens, or an error is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The H3 text of the hex.</param>
    private void OpenBattleText(string text)
    {
        if (HexCell.TryParse(text) is HexCell cell && _strategic?.Cells.Contains(cell) == true)
        {
            OpenBattle(cell);
            return;
        }

        GameLog.Error(new ArgumentException(text), "The battle option is not a hex of this map");
        HasFailed = true;
    }

    /// <summary>Shows a loaded battle.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the strategic scene, builds the battle scene and points the camera at the hex.</para>
    /// <para>When to use: From <see cref="_Process"/> when the battle load completes.</para>
    /// <para>Expected outcome: The battle is on screen, or an error is logged and the map stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="finished">The completed battle load.</param>
    private void FinishBattle(Task<SceneContent?> finished)
    {
        _message.Text = string.Empty;
        if (finished.IsCanceled)
        {
            return;
        }

        if (finished.IsFaulted)
        {
            GameLog.Error(TaskFaults.CauseOf(finished, "The load failed"), "The battle {0} could not be loaded", _battleHex);
            _message.Text = "The battle could not be loaded. The map's data may be missing or damaged.";
            HasFailed = true;
            return;
        }

        if (finished.Result is not SceneContent content || _strategic is null)
        {
            return;
        }

        _strategicCamera = _rig.Capture();
        _strategic.Visible = false;
        _strategic.Terrain.ProcessMode = ProcessModeEnum.Disabled;
        var battle = new MapScene { Name = "Battle" };
        AddChild(battle);
        battle.Build(content);
        battle.Terrain.Weather.SetSnowCover((float)WeatherLook.BattleSnowCover);
        if (_options.Weather is { } weather)
        {
            battle.Weather.Show([.. Enumerable.Repeat(ProofWeatherField.ForBattle(weather), battle.Cells.Length)]);
        }

        _battle = battle;
        _scene = battle;
        _info.Text = string.Empty;
        SurfaceFrame frame = content.Ground.Surface.Frame;
        ((double X, double Z) target, _) = MapLoader.LookTarget(_battleHex.ToString(), frame);
        _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, _options.View, target, 0.0);
        GameLog.Info("Battle {0} ready", _battleHex);
    }

    /// <summary>Closes the battle and shows the strategic map again.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the battle scene and restores the map and the camera as they were.</para>
    /// <para>When to use: On Escape.</para>
    /// <para>Expected outcome: The strategic map is shown with its old view and selection. Does nothing when no battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void CloseBattle()
    {
        if (_battle is null || _strategic is null)
        {
            return;
        }

        _battle.QueueFree();
        _battle = null;
        _strategic.Visible = true;
        _strategic.Terrain.ProcessMode = ProcessModeEnum.Inherit;
        _scene = _strategic;
        _rig.Restore(_strategicCamera);
        Select(_strategic.Selected);
    }

    /// <summary>The camera rig.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement moves it.</para>
    /// <para>When to use: After the map is loaded.</para>
    /// <para>Expected outcome: The rig.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CameraRig Camera => _rig;

    /// <summary>Moves the camera to a named test place.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement puts the camera at its wide, middle, close and closest views.</para>
    /// <para>When to use: By <see cref="MapMeasurement"/> and the launch actions.</para>
    /// <para>Expected outcome: The camera moves. An unknown name does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="command">The place: steep, steep-closest, flat, meridian, middle or widest.</param>
    public void OnCommand(string command)
    {
        if (_loaded is not LoadedMap loaded || _scene is null)
        {
            return;
        }

        SurfaceFrame frame = _scene.Ground.Surface.Frame;
        if (TestPlaces.Of(command, loaded.Map, frame) is ({ } view, var target))
        {
            _rig.Configure(frame.WorldWidth, frame.WorldDepth, frame.Wraps, view, target, 0.0);
        }
    }

    /// <summary>Closes an open battle on Escape.</summary>
    /// <remarks>
    /// <para>Purpose: A battle opened with the <c>battle</c> option needs a way back to the map now that the test panel is gone.</para>
    /// <para>When to use: Called by the engine for keys that nothing else took.</para>
    /// <para>Expected outcome: The strategic map shows again. Other keys do nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape } && _battle is not null)
        {
            CloseBattle();
            GetViewport().SetInputAsHandled();
        }
    }
}
