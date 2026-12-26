using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The terrain of the chosen map behind the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Shows the whole map as raised terrain with each chosen home outlined and quietly filled, so the player sees what they choose. It owns the loaded map until it frees it or hands it to a start.</para>
/// <para>When to use: One for the client, shown while the new-game screen shows and no match runs under it.</para>
/// <para>Expected outcome: A choice of map settles for 400 ms, loads once on a worker and replaces the scene. Changing a home or a side changes only the looks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LobbyPreview : Node3D
{
    /// <summary>Decides when the chosen map settles and loads.</summary>
    private readonly PreviewChoice _choice = new();

    /// <summary>The clock in milliseconds that the choice reads.</summary>
    private readonly Func<long> _clock = () => (long)Time.GetTicksMsec();

    /// <summary>The load of the map in flight, or none.</summary>
    private Task<LoadedMap?>? _load;

    /// <summary>Cancels the load in flight.</summary>
    private CancellationTokenSource? _cancel;

    /// <summary>The ID of the map that the load in flight reads.</summary>
    private string? _loadingId;

    /// <summary>The step that the load in flight last reported.</summary>
    private string? _step;

    /// <summary>The map that the picture shows, or none.</summary>
    private LoadedMap? _loaded;

    /// <summary>The scene's build while it runs, or none.</summary>
    private PreviewBuild? _build;

    /// <summary>The node that holds the picture's scene.</summary>
    private Node3D? _root;

    /// <summary>The scene of the previewed map.</summary>
    private MapScene? _scene;

    private PreviewWeatherLayer? _weather;

    /// <summary>The camera of the previewed map, which dragging and the wheel move.</summary>
    private CameraRig? _rig;

    /// <summary>The look bands of the preview's lights, so the preview shows the effects of its camera distance as a match does.</summary>
    private LookBands? _bands;

    /// <summary>The lobby model that the preview last followed.</summary>
    private LobbyModel? _model;

    /// <summary>Whether the preview is shown now.</summary>
    private bool _active;

    /// <summary>The folder of the map packs.</summary>
    /// <remarks>
    /// <para>Purpose: Where the maps are read from.</para>
    /// <para>When to use: Set when the client has found it.</para>
    /// <para>Expected outcome: A folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Packs { get; set; } = string.Empty;

    /// <summary>The launch options that the load reads its relief from.</summary>
    /// <remarks>
    /// <para>Purpose: The preview draws with the same relief as the match will.</para>
    /// <para>When to use: Set before the first choice.</para>
    /// <para>Expected outcome: The options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<MapLaunchOptions> Options { get; set; } = () => new MapLaunchOptions();

    /// <summary>The gate that guards engine calls from a worker.</summary>
    /// <remarks>
    /// <para>Purpose: The same gate as the start's.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: The gate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required EngineGate Gate { get; init; }

    /// <summary>The step of the load in flight, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The startup splash moves its bar by it.</para>
    /// <para>When to use: Read on the main thread. The load writes it from its worker.</para>
    /// <para>Expected outcome: A step text of the map load, then of the scene's build. Null before the first step, after the build and after a cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? LoadStep => Volatile.Read(ref _step);

    /// <summary>Raised when the name of the map that is loading changes, and when a map shows or goes.</summary>
    /// <remarks>
    /// <para>Purpose: A dark ground and the map's name show until the map is there.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The display name of the chosen map while nothing shows for it, then null, and whether a map is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string?, bool>? StatusChanged;

    /// <summary>Whether a map is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The screen's ground is clear only while the map is drawn.</para>
    /// <para>When to use: Read by the client.</para>
    /// <para>Expected outcome: True while the scene exists. False while it is still being built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _scene is not null && _active;

    /// <summary>Tells whether a map is drawn and can be handed to a start as it is.</summary>
    /// <remarks>
    /// <para>Purpose: A start on a drawn map has no load to wait for.</para>
    /// <para>When to use: Before <see cref="Take"/>.</para>
    /// <para>Expected outcome: True when the scene shows that map and its loaded data is still the preview's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    /// <returns>Whether it is drawn.</returns>
    public bool HasDrawn(string mapId) => IsDrawn && _loaded is not null && string.Equals(_choice.Loaded, mapId, StringComparison.Ordinal);

    /// <summary>Raised when a map load failed, so the title screen stops waiting for its backdrop.</summary>
    /// <remarks>
    /// <para>Purpose: A failed load leaves the plain background, so whoever waits for a picture must be told.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised after the failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Failed;

    /// <summary>The map that the title screen asked for, while no lobby model is shown.</summary>
    private string? _titleMap;

    /// <summary>Shows a map behind the title screen.</summary>
    /// <remarks>
    /// <para>Purpose: The title screen's faint backdrop is this preview. When the new-game screen opens on the same map, <see cref="Use"/> keeps the loaded scene, so the map is not loaded twice.</para>
    /// <para>When to use: When the title screen shows and the installed maps are known.</para>
    /// <para>Expected outcome: The map loads in the background after the settle time and is announced through <see cref="StatusChanged"/> when drawn. Without a map nothing loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map, or null for none.</param>
    public void UseForTitle(string? mapId)
    {
        _active = true;
        _model = null;
        _titleMap = mapId;
        PreviewStep step = _choice.Choose(mapId, _clock());
        if (step.Cancel)
        {
            CancelLoad();
        }

        Announce();
    }

    /// <summary>Shows the preview for some choices.</summary>
    /// <remarks>
    /// <para>Purpose: A new map restarts the settle wait. A new home or side changes the looks.</para>
    /// <para>When to use: Whenever the new-game screen's model changes while it shows without a match.</para>
    /// <para>Expected outcome: The choice is noted, and the looks follow if the map is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The screen's choices.</param>
    public void Use(LobbyModel model)
    {
        _active = true;
        _titleMap = null;
        _model = model;
        if (_root is not null)
        {
            _root.Visible = true;
        }

        PreviewStep step = _choice.Choose(model.Map?.Id, _clock());
        if (step.Cancel)
        {
            CancelLoad();
        }

        ApplyLooks();
        Announce();
    }

    /// <summary>Shows the preview while the new-game screen shows without a match, and frees it otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Two terrains need too much memory, so the preview exists only behind the bare new-game screen.</para>
    /// <para>When to use: When the screen's choices or its visibility change.</para>
    /// <para>Expected outcome: The preview follows the choices, or is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lobby">The new-game screen.</param>
    public void Sync(LobbyScreen lobby)
    {
        if (lobby.IsVisibleInTree() && !lobby.OverMatch && lobby.Model is { } model)
        {
            Use(model);
        }
        else if (_titleMap is null)
        {
            Close();
        }
    }

    /// <summary>Frees the preview and its map.</summary>
    /// <remarks>
    /// <para>Purpose: Two terrains need too much memory, so the preview is gone whenever another screen or a match shows.</para>
    /// <para>When to use: When the new-game screen hides for anything but a start, and before a match under it.</para>
    /// <para>Expected outcome: No scene, no load, no pack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        _active = false;
        _titleMap = null;
        CancelLoad();
        FreeScene();
        _choice.Released();
        StatusChanged?.Invoke(null, false);
    }

    /// <summary>Gives the chosen map to a start.</summary>
    /// <remarks>
    /// <para>Purpose: Start reuses the loaded map or the running load, so no map is loaded twice and the elevation pack has one owner.</para>
    /// <para>When to use: When Start is pressed, before the match's own scene exists.</para>
    /// <para>Expected outcome: The preview's scene is gone, also one still being built. Null when nothing fits and the start loads for itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map the start is for.</param>
    /// <returns>The map to reuse, or null.</returns>
    public PreviewTake? Take(string mapId)
    {
        PreviewTake? take = null;
        switch (_choice.Start(mapId))
        {
            case PreviewStartKind.UseLoaded when _loaded is { } loaded:
                _loaded = null;
                take = new PreviewTake(Task.FromResult<LoadedMap?>(loaded), true);
                break;
            case PreviewStartKind.UseRunning when _load is { } running:
                _load = null;
                _cancel = null;
                take = new PreviewTake(running, false);
                break;
            default:
                break;
        }

        FreeScene();
        _active = false;
        CancelLoad();
        _choice.Released();
        StatusChanged?.Invoke(null, false);
        return take;
    }

    /// <summary>Starts a load after the choice has settled, and shows a load that finished.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the settle rule against the clock, moves a finished map into a scene a step a frame, and gives the shown scene the effects and hints of its camera distance.</para>
    /// <para>When to use: Each frame, by the engine.</para>
    /// <para>Expected outcome: At most one load runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">Seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_load is { IsCompleted: true } done)
        {
            FinishLoad(done);
        }
        else if (_build is { } build)
        {
            Advance(build);
        }

        if (_active && _load is null && _choice.Tick(_clock()).Load is string mapId)
        {
            BeginLoad(mapId);
        }

        if (_scene is not null && _rig is not null && _bands is not null)
        {
            _bands.Update(_rig.Pose, _rig.Aspect, _scene.Ground.Surface.Frame, _scene.Terrain);
            _scene.ShowHintsFor(_rig.Pose.Distance);
            if (GetViewport().GetCamera3D() is { } camera)
            {
                _weather?.Update(camera, _rig);
            }
        }
    }

    /// <summary>Frees everything when the node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: A closing client leaves no pack open.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The load is cancelled and the map disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => Close();

    /// <summary>Starts loading a map on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the map and builds its terrain without the player waiting on the main thread.</para>
    /// <para>When to use: When the settled choice asks for it.</para>
    /// <para>Expected outcome: One load runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    private void BeginLoad(string mapId)
    {
        _cancel = new CancellationTokenSource();
        CancellationToken token = _cancel.Token;
        MapLaunchOptions options = Options() with { MapId = mapId };
        string packs = Packs;
        EngineGate gate = Gate;
        _loadingId = mapId;
        _loadingRelief = MapLoader.ParseRelief(options.Relief);
        GameLog.Info("Previewing map {0}", mapId);

        // A cancelled load can still be running, and it must not write a step over a later load's.
        Action<string> step = text =>
        {
            if (!token.IsCancellationRequested)
            {
                Volatile.Write(ref _step, text);
            }
        };
        _load = Task.Run(() => MapLoader.Load(packs, options, gate, token, proof: false, step: step), token);
    }

    /// <summary>Shows a load that has finished.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the old scene with the new map's, on the main thread.</para>
    /// <para>When to use: From <see cref="_Process"/>.</para>
    /// <para>Expected outcome: The scene's build starts when the map is still the chosen one. A map that is no longer wanted is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="done">The finished task.</param>
    private void FinishLoad(Task<LoadedMap?> done)
    {
        _load = null;
        _cancel = null;
        string? id = _loadingId;
        _loadingId = null;
        if (done.IsCanceled || done.IsFaulted || done.Result is not { } loaded)
        {
            if (done.IsFaulted)
            {
                GameLog.Error(TaskFaults.CauseOf(done, "The preview failed"), "The map preview could not be loaded");
            }

            ClearStep();
            _choice.Released();
            Failed?.Invoke();
            return;
        }

        if (!_active || id is null)
        {
            ClearStep();
            loaded.Pack.Dispose();
            return;
        }

        FreeScene();
        _loaded = loaded;

        // The map counts as loaded from here, so a start that comes while the scene is built takes it and does not load it again.
        _choice.Finished(id);
        Volatile.Write(ref _step, LoadSteps.DrawingTheMap);
        _build = new PreviewBuild(this, id, loaded);
    }

    /// <summary>Runs one step of the scene's build, and shows the scene after the last one.</summary>
    /// <remarks>
    /// <para>Purpose: The scene is built over several frames, so the splash bar keeps moving. Until the last step the map counts as not drawn, and
    /// nothing reads the half-built scene.</para>
    /// <para>When to use: From <see cref="_Process"/>, while a build runs.</para>
    /// <para>Expected outcome: After the last step the scene takes the current relief, the looks and the announcement of the drawn map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="build">The build.</param>
    private void Advance(PreviewBuild build)
    {
        build.RunNext();
        if (!build.IsDone)
        {
            return;
        }

        _root = build.Root;
        _scene = build.Scene;
        _rig = build.Rig;
        _bands = build.Bands;
        _build = null;
        _relief = _loadingRelief;

        // The relief may have changed in Settings while the map loaded, and the scene was built with the old one.
        SetRelief(MapLoader.ParseRelief(Options().Relief));
        _scene.Repainted += () =>
        {
            _bands?.Repaint();
            ApplyLooks();
        };
        _weather = new PreviewWeatherLayer(_root, _scene);
        ClearStep();
        ApplyLooks();
        Announce();
    }

    /// <summary>Forgets the step, unless a newer load is writing it.</summary>
    private void ClearStep()
    {
        if (_load is null)
        {
            Volatile.Write(ref _step, null);
        }
    }

    /// <summary>The relief setting that the drawn scene shows, or null before a scene exists.</summary>
    private ReliefExaggeration? _relief;

    /// <summary>The relief setting that the running load builds the scene with.</summary>
    private ReliefExaggeration _loadingRelief;

    /// <summary>Follows the saved relief from now on, unless a launch option named one.</summary>
    /// <remarks>
    /// <para>Purpose: A relief picked in Settings reaches the new-game preview and the title backdrop at once.</para>
    /// <para>When to use: Once, when the client builds the preview.</para>
    /// <para>Expected outcome: Each preference change passes its relief to <see cref="SetRelief"/>, which ignores the relief already shown. Nothing is followed when <paramref name="launchGiven"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The saved choices.</param>
    /// <param name="launchGiven">Whether the <c>relief=</c> launch option named a relief for this run.</param>
    public void FollowRelief(ClientSettings settings, bool launchGiven)
    {
        if (!launchGiven)
        {
            settings.Changed += preferences => SetRelief(preferences.Relief);
        }
    }

    /// <summary>Changes the relief of the drawn map, at once.</summary>
    /// <remarks>
    /// <para>Purpose: A relief picked in Settings reaches the new-game preview and the title backdrop without a reload.</para>
    /// <para>When to use: When the saved relief changes and no launch option names one.</para>
    /// <para>Expected outcome: The ground is exaggerated as set. Nothing happens with no scene, or when the setting is the one already shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The setting.</param>
    public void SetRelief(ReliefExaggeration relief)
    {
        if (_scene is null || _relief == relief)
        {
            return;
        }

        _relief = relief;
        _scene.SetRelief(relief);
    }

    /// <summary>Gives the cells the looks of the chosen homes.</summary>
    /// <remarks>
    /// <para>Purpose: Changing a home or a side changes only the looks, never the terrain.</para>
    /// <para>When to use: When the choices change and when the map is drawn.</para>
    /// <para>Expected outcome: Nothing when no map is drawn or the drawn map is not the chosen one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyLooks()
    {
        if (_scene is null || _loaded is null || _model is not { Map: { } map } || !string.Equals(_choice.Loaded, map.Id, StringComparison.Ordinal))
        {
            return;
        }

        _scene.ApplyLooks(PreviewBoard.Looks(_loaded.Map, _scene.Cells, _model.Rows));
        _weather?.Set(_loaded.Map, _model.Options);
    }

    /// <summary>Tells the screen which map is still loading.</summary>
    /// <remarks>
    /// <para>Purpose: The map's name shows over the dark ground until the map is there.</para>
    /// <para>When to use: When the choice or the drawn map changes.</para>
    /// <para>Expected outcome: The chosen map's name, or null when it is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Announce()
    {
        string? chosen = _model?.Map?.DisplayName;
        string? wanted = _model is null ? _titleMap : _model.Map?.Id;
        bool shown = _build is null && wanted is not null && string.Equals(_choice.Loaded, wanted, StringComparison.Ordinal);
        StatusChanged?.Invoke(shown ? null : chosen, shown);
        if (_root is not null)
        {
            _root.Visible = shown;
        }
    }

    /// <summary>Cancels the running load, if any.</summary>
    /// <remarks>
    /// <para>Purpose: A map that is no longer wanted must not load on, and its pack must not leak.</para>
    /// <para>When to use: When another map is chosen and when the preview closes.</para>
    /// <para>Expected outcome: The load is cancelled and its result, if it finishes, is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void CancelLoad()
    {
        _cancel?.Cancel();
        if (_load is { } task)
        {
            _ = task.ContinueWith(done =>
            {
                if (done.IsCompletedSuccessfully)
                {
                    done.Result?.Pack.Dispose();
                }
            }, TaskScheduler.Default);
        }

        _load = null;
        _cancel = null;
        _loadingId = null;
        if (_build is null)
        {
            Volatile.Write(ref _step, null);
        }
    }

    /// <summary>Frees the scene and disposes the loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: The preview is the pack's owner until a start takes the map.</para>
    /// <para>When to use: When a map replaces another, and on close.</para>
    /// <para>Expected outcome: The scene is freed at once, so its textures do not stay beside the next ones. A build still running is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FreeScene()
    {
        if (_build is not null)
        {
            _build.Drop();
            _build = null;
            ClearStep();
        }

        if (_root is not null)
        {
            _root.GetParent()?.RemoveChild(_root);
            _root.Free();
            _root = null;
            _scene = null;
            _weather = null;
            _rig = null;
            _bands = null;
        }

        _loaded?.Pack.Dispose();
        _loaded = null;
    }
}
