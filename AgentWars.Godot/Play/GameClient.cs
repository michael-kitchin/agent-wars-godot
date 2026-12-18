using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Replay;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The client's game: the new-game screen, the loading screen and a match.</summary>
/// <remarks>
/// <para>Purpose: Switches between the three screens. It reads the installed maps on a worker, and on Start loads the map once, starts a <see cref="MatchSession"/> with that same map, and shows the map when the first view arrives. Every worker result is polled in <see cref="_Process"/>, and nothing posts to the main thread from a worker.</para>
/// <para>When to use: <see cref="Main"/> adds one when the launch options do not ask for the map proof.</para>
/// <para>Expected outcome: With <c>match=</c> the match starts at once, and otherwise the new-game screen opens.</para>
/// <para>Exceptions: None. A failure shows one sentence on the loading screen and is logged.</para>
/// </remarks>
public sealed partial class GameClient : Node
{
    /// <summary>The launch options.</summary>
    private MapLaunchOptions _options = new();

    /// <summary>The gate for engine calls from workers.</summary>
    private readonly EngineGate _gate = new();

    /// <summary>The folder that holds the packs.</summary>
    private string _packs = string.Empty;

    /// <summary>The new-game screen.</summary>
    private LobbyScreen _lobby = null!;

    /// <summary>The root of the interface.</summary>
    private Control _lobbyRoot = null!;

    /// <summary>The loading screen.</summary>
    private LoadingScreen _loading = null!;

    /// <summary>The screen the client opens on.</summary>
    private TitleScreen _title = null!;

    /// <summary>The map behind the new-game screen.</summary>
    private LobbyPreview _preview = null!;

    /// <summary>The questions asked before a match starts.</summary>
    private StartQuestions _questions = null!;

    /// <summary>The keys, model list and last game of the commanders.</summary>
    private CommanderDesk _commanders = null!;

    /// <summary>The Settings dialog that works without a match.</summary>
    private SettingsDialog _settingsDialog = null!;

    /// <summary>The maps that are installed, once read.</summary>
    private ImmutableArray<MapSummary> _maps = [];

    /// <summary>The running read of the installed maps, or null.</summary>
    private Task<ImmutableArray<MapSummary>>? _reading;

    /// <summary>Opens, shows and closes recordings.</summary>
    private RecordingHost? _recordings;

    /// <summary>The model of the screen at the time of Start, kept for Cancel.</summary>
    private LobbyModel? _chosen;

    /// <summary>Opens and closes the new-game screen over a match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the file short and holds the rules of the screen over a running or finished match.</para>
    /// <para>When to use: When the game menu, the close control or a finished match asks for the screen.</para>
    /// <para>Expected outcome: Set at creation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private NewGameOverMatch _overMatch = null!;

    /// <summary>The running start of a match.</summary>
    private readonly BackgroundLoad<Started> _start = new(started =>
    {
        started.Session.Close();
        started.Loaded.Pack.Dispose();
    });

    /// <summary>The match on screen, or null.</summary>
    private PlayedMatch? _match;

    /// <summary>The layer that shows every tip.</summary>
    private TooltipLayer? _tips;

    /// <summary>The player's saved display choices.</summary>
    private ClientSettings _settings = null!;

    /// <summary>Whether a launch option could not be carried out.</summary>
    private bool _failed;

    /// <summary>Tells whether the first view of the match is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for it.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: True once the map has drawn a board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _match?.IsDrawn == true || _recordings?.IsDrawn == true;

    /// <summary>Tells whether the match of the launch options could not be started.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot run must stop instead of waiting for a picture that never comes.</para>
    /// <para>When to use: By the screenshot node.</para>
    /// <para>Expected outcome: False until a start fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFailed => _failed || _recordings?.HasFailed == true || _match?.HasFailed == true;

    /// <summary>Builds the screens and starts reading the installed maps.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the options, adds the themed interface, and starts the worker that lists the maps.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The new-game screen with a "looking for maps" line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _options = MapLaunchOptions.Parse(OS.GetCmdlineUserArgs());
        _settings = ClientSettings.Load();
        _commanders = new CommanderDesk(_settings, _options.Models);
        if (_options.Screenshot is null && _options.Measure is null)
        {
            WindowModes.Apply(GetWindow(), _settings.Current.Window);
        }

        _settings.Changed += preferences => WindowModes.Apply(GetWindow(), preferences.Window);
        foreach (string problem in _options.Problems)
        {
            GameLog.Error(new ArgumentException(problem), "Launch option problem");
        }

        GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        var layer = new CanvasLayer { Name = "Interface" };
        var root = new Control { Name = "InterfaceRoot", Theme = ChromeTheme.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _lobby = new LobbyScreen { Name = "Lobby" };
        _lobby.StartRequested += Start;
        _loading = new LoadingScreen { Name = "Loading", Visible = false };
        _loading.Cancelled += Cancel;
        _lobbyRoot = root;
        _recordings = new RecordingHost { Name = "Recordings", InterfaceRoot = root, Lobby = _lobby, Loading = _loading, Gate = _gate, Settings = _settings };
        AddChild(_recordings);
        _recordings.Closed += ReturnToLobbyScreen;
        _lobby.RecordingChosen += path =>
        {
            if (_reading is not null)
            {
                _recordings.Wait(path);
            }
            else if (!_start.IsRunning)
            {
                _recordings.Open(path, RecordingSetupNow());
            }
        };
        _title = new TitleScreen { Name = "Title" };
        _title.Chosen += ChooseTitle;
        _lobby.BackRequested += ShowTitle;
        _overMatch = new NewGameOverMatch(_lobby, _lobbyRoot, () => _chosen);
        _lobby.CloseRequested += () => _overMatch.Close();
        _preview = new LobbyPreview { Name = "Preview", Gate = _gate, Options = () => _options with { Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) } };
        _preview.StatusChanged += _lobby.SetPreviewStatus;
        AddChild(_preview);
        _lobby.ModelChanged += _ => SyncPreview();
        _lobby.VisibilityChanged += SyncPreview;
        _lobby.SettingsRequested += () => _settingsDialog.Toggle();
        _lobby.SavedNickname = _settings.Current.Nickname;
        _commanders.Attach(_lobby);
        _lobby.NicknameKept += _settings.SaveNickname;
        bool titleFirst = _options.Match is null && _options.Recording is null && _options.Load is null && !_options.NewGameScreenRequested;
        _lobby.Visible = !titleFirst;
        _title.Visible = titleFirst;
        root.AddChild(_title);
        root.AddChild(_lobby);
        root.AddChild(_loading);
        _settingsDialog = new SettingsDialog { Name = "Settings", Preferences = _settings };
        _settingsDialog.ReliefChosen += relief => _settings.Save(relief);
        root.AddChild(_settingsDialog);
        _questions = new StartQuestions(root, BeginStart);
        _settingsDialog.Show(_settings.Relief);
        layer.AddChild(root);
        AddChild(layer);
        _tips = new TooltipLayer { Name = "Tips" };
        AddChild(_tips);
        _recordings.Tips = _tips;
        string[] starts = [ProjectSettings.GlobalizePath("res://"), System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? string.Empty];
        try
        {
            _packs = PackFolderLocator.Find(starts);
            _preview.Packs = _packs;
            string packs = _packs;
            _reading = Task.Run(() => InstalledMaps.Read(packs));
        }
        catch (DirectoryNotFoundException exception)
        {
            GameLog.Error(exception, "The map packs were not found");
            _lobby.Show([], _options.Sides, _options.Observe);
            _failed = true;
        }

        if (_options.Screenshot is string picture)
        {
            AddChild(new MapScreenshot { Path = picture, IsReady = () => IsDrawn || (_options.Match is null && _options.Recording is null && _options.Load is null && (_lobby.Visible || _title.Visible) && _maps.Length > 0), HasFailed = () => HasFailed });
        }
    }

    /// <summary>Polls the workers and reads the match's updates.</summary>
    /// <remarks>
    /// <para>Purpose: Finishes the map read and the start on the main thread, copies the step to the loading screen, and draws the newest view.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The screens follow the workers and the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_reading is { IsCompleted: true } read)
        {
            _reading = null;
            FinishReading(read);
        }

        if (_start.IsRunning)
        {
            _loading.SetStep(_start.Step);
            if (_start.Poll() is { } start)
            {
                FinishStart(start);
            }
        }

    }

    /// <summary>Stops the work and frees the match when the node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the gate, cancels the start, closes the match, which <see cref="ProgramExit"/> waits for, and frees the elevation pack.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Nothing blocks the main thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _gate.Close();
        _start.Cancel();
        _commanders.Dispose();
        _match?.QueueFree();
        _match = null;
    }

    /// <summary>Shows the maps, or starts the match of the launch options.</summary>
    /// <remarks>
    /// <para>Purpose: With <c>match=</c>, checks the map and the number of sides against the summary and starts at once.</para>
    /// <para>When to use: When the worker's read has finished.</para>
    /// <para>Expected outcome: The new-game screen, or a started match, or a logged problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="read">The finished read.</param>
    private void FinishReading(Task<ImmutableArray<MapSummary>> read)
    {
        if (read.IsFaulted)
        {
            GameLog.Error(read.Exception?.GetBaseException() ?? new InvalidOperationException("The read failed"), "The installed maps could not be read");
            _lobby.Show([], _options.Sides, _options.Observe);
            _failed = true;
            return;
        }

        _maps = read.Result;
        _lobby.Show(_maps, _options.Sides, _options.Observe);
        if ((_recordings!.TakeWaiting() ?? _options.Recording) is string recording)
        {
            _recordings.Open(recording, RecordingSetupNow());
            return;
        }

        if (_options.Load is not null)
        {
            BeginLoad();
            return;
        }

        if (_options.Match is not string id)
        {
            return;
        }

        MapSummary? summary = _maps.FirstOrDefault(map => string.Equals(map.Id, id, StringComparison.Ordinal));
        if (summary is null)
        {
            Refuse($"The map '{id}' is not installed.");
            return;
        }

        if (_options.Sides > summary.MaxSides)
        {
            Refuse($"The map '{id}' takes at most {summary.MaxSides} sides, and sides={_options.Sides} was given.");
            return;
        }

        LobbyModel model = LobbyModel.Create(_maps, id);
        while (model.Rows.Length < _options.Sides)
        {
            model = model.AddSide();
        }

        BeginStart(_options.Battles.Applied(_options.Observe ? model.WithObserveOnly(true) : model));
    }

    /// <summary>Loads the saved match of <c>load=</c> in the background.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the loading screen and starts <see cref="SavedMatchStarter"/>. Planning stays off until the player presses Start.</para>
    /// <para>When to use: When the worker's read of the maps has finished and <c>load=</c> was given.</para>
    /// <para>Expected outcome: The loading screen shows until <see cref="FinishStart"/> runs. The remembered last game does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void BeginLoad()
    {
        _lobby.Visible = false;
        _loading.Visible = true;
        _loading.Begin("the saved game");
        var plan = new SavedMatchPlan(_packs, _options with { Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) }, _commanders.List.Shelf, _commanders.Keys.Remembered);
        EngineGate gate = _gate;
        _start.Begin("Reading the saved game", (token, step) => SavedMatchStarter.RunAsync(plan, gate, step, token));
    }

    /// <summary>Reports a launch option that cannot be carried out.</summary>
    /// <remarks>
    /// <para>Purpose: Logs it, shows it on the loading screen, and lets a waiting screenshot stop.</para>
    /// <para>When to use: When <c>match=</c> names an unknown map or too many sides.</para>
    /// <para>Expected outcome: One sentence on screen and one error in the log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    private void Refuse(string sentence)
    {
        GameLog.Error(new ArgumentException(sentence), "Launch option problem");
        _lobby.Visible = false;
        _loading.Visible = true;
        _loading.Begin("the match");
        _loading.Fail(sentence);
        _failed = true;
    }

    /// <summary>Starts the load and the match on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the map once with its terrain, then starts the host's match with the same map and takes the seat.</para>
    /// <para>When to use: When Start is pressed, or at once for <c>match=</c>.</para>
    /// <para>Expected outcome: The loading screen shows until <see cref="FinishStart"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The chosen map, sides and homes.</param>
    private void Start(LobbyModel model)
    {
        if (_start.IsRunning || model.Map is null)
        {
            return;
        }

        _questions.Ask(model, _match is { IsRunning: true });
    }

    /// <summary>Stops the old match, if any, and starts loading the chosen one.</summary>
    /// <remarks>
    /// <para>Purpose: Two matches' maps are never held together, and the global map alone takes about 1.9 GB.</para>
    /// <para>When to use: When Start is pressed and the question, if there was one, is answered.</para>
    /// <para>Expected outcome: The old match is freed, then the loading screen shows and the new match loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices.</param>
    private void BeginStart(LobbyModel model)
    {
        if (model.Map is not MapSummary summary)
        {
            return;
        }

        if (_match is not null)
        {
            _match.Free();
            _match = null;
        }

        _lobby.SetOverMatch(false);
        PreviewTake? take = _preview.Take(summary.Id);
        _chosen = model;
        _lobby.Visible = false;
        _loading.Visible = true;
        _loading.Begin(summary.DisplayName);
        MapLaunchOptions options = _options with { MapId = summary.Id, Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) };
        LocalMatchRequest request = _commanders.Equip(new LocalMatchRequest(model.ToSeatRequests(), _options.Seed ?? (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue), _options.Matches) { Settings = model.Options.ToMatchSettings(model.ObserveOnly), FullDetail = _options.FullDetail }, model);
        var plan = new StartPlan(_packs, options, request, model.ObserveOnly, take);
        EngineGate gate = _gate;
        _start.Begin("Reading the map data", (token, step) => MatchStarter.RunAsync(plan, gate, step, token));
    }

    /// <summary>Makes what the recording host needs from this client.</summary>
    /// <remarks>
    /// <para>Purpose: The pack folder, the options with the relief that applies, and the installed maps.</para>
    /// <para>When to use: When a recording opens.</para>
    /// <para>Expected outcome: A setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private RecordingSetup RecordingSetupNow() =>
        new(_packs, _options with { Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) }, _maps);

    /// <summary>Does what a title button says.</summary>
    /// <remarks>
    /// <para>Purpose: Leads from the title screen to the new-game screen, the recording dialog, Settings or the exit.</para>
    /// <para>When to use: When the title screen raises a choice.</para>
    /// <para>Expected outcome: The matching screen shows. Watch a recording opens the system's file dialog through the new-game screen's own button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The button's action.</param>
    private void ChooseTitle(TitleAction action)
    {
        switch (action)
        {
            case TitleAction.NewGame:
                _title.Visible = false;
                _lobby.Visible = true;
                _lobby.ResetOptions();
                break;
            case TitleAction.WatchRecording:
                _lobby.PickRecording();
                break;
            case TitleAction.Settings:
                _settingsDialog.Toggle();
                break;
            case TitleAction.Quit:
                ProgramExit.Quit(this);
                break;
        }
    }

    /// <summary>Shows the map preview while the new-game screen shows without a match, and frees it otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Two terrains need too much memory, so the preview exists only behind the bare new-game screen.</para>
    /// <para>When to use: When the screen's choices or its visibility change.</para>
    /// <para>Expected outcome: The preview follows the choices, or is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SyncPreview()
    {
        if (_lobby.IsVisibleInTree() && !_lobby.OverMatch && _lobby.Model is { } model)
        {
            _preview.Use(model);
        }
        else
        {
            _preview.Close();
        }
    }

    /// <summary>Shows the title screen again.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen's Back.</para>
    /// <para>When to use: When Back is pressed.</para>
    /// <para>Expected outcome: The title shows and the new-game screen hides with its choices kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowTitle()
    {
        _lobby.Visible = false;
        _title.Visible = true;
    }

    /// <summary>Shows the new-game screen again after a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Close recording, P and Escape return with the choices kept.</para>
    /// <para>When to use: When the recording host raises <c>Closed</c>.</para>
    /// <para>Expected outcome: The new-game screen shows the model of the last start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ReturnToLobbyScreen()
    {
        _lobby.Visible = true;
        if (_chosen is not null)
        {
            _lobby.Use(_chosen);
        }
    }

    /// <summary>Goes back to the new-game screen with its choices kept.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel on the loading screen, and Back after an error.</para>
    /// <para>When to use: When the loading screen raises <c>Cancelled</c>.</para>
    /// <para>Expected outcome: The running start is cancelled and freed once it ends, and the screen shows the same model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Cancel()
    {
        _start.Cancel();
        _recordings?.Cancel();
        _loading.Visible = false;
        _lobby.Visible = true;
        if (_chosen is not null)
        {
            _lobby.Use(_chosen);
        }
    }

    /// <summary>Shows the match or the error when the start has finished.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the map on the main thread from the content that the worker made.</para>
    /// <para>When to use: From <see cref="_Process"/>.</para>
    /// <para>Expected outcome: The match's map is on screen and its first view is on its way, or the loading screen shows an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The finished start.</param>
    private void FinishStart(Task<Started> start)
    {
        if (start.IsCanceled)
        {
            return;
        }

        if (start.IsFaulted)
        {
            Exception error = start.Exception?.GetBaseException() ?? new InvalidOperationException("The start failed");
            string sentence;
            if (_options.Load is null)
            {
                GameLog.Error(error, "The match could not be started");
                sentence = Presentation.Diagnostics.FailureTexts.ForStart(start.Exception);
            }
            else
            {
                // The load's own sentences name no path, and neither does the log.
                sentence = Presentation.Diagnostics.FailureTexts.ForLoad(start.Exception);
                GameLog.Error(new InvalidOperationException(sentence), "The saved match could not be loaded ({0})", error.GetType().Name);
            }

            _loading.Fail(sentence);
            _failed = true;
            return;
        }

        Started started = start.Result;
        if (_chosen is not null && _options.Match is null)
        {
            _commanders.Started(_chosen, _lobby);
        }

        var played = new PlayedMatch
        {
            Name = "PlayedMatch",
            Start = started,
            Options = _options,
            Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief),
            Settings = _settings,
            InterfaceRoot = _lobbyRoot,
            Look = _options.Look is string look ? HexCell.TryParse(look) : null,
            Desk = _commanders,
            CommanderSeeds = !started.Seeds.IsDefault ? started.Seeds : _chosen is not null && _options.Match is null ? _commanders.SeedsOf(_chosen) : default,
            RememberCommanders = (last, key) => _commanders.Remember(last, key, _lobby),
            Tips = _tips,
            NewGameIsOpen = () => _lobby.Visible && _lobby.OverMatch,
        };
        played.LeaveChosen += ReturnToLobby;
        played.NewGameRequested += () => _overMatch.Open(_match is not null);
        played.ResultReady += result => _overMatch.ShowResult(_match is not null, result);
        _match = played;
        AddChild(played);
        if (_options.Battles.Mode != AgentWars.Core.Battles.AiOnlyBattles.None && _options.Screenshot is not null)
        {
            played.AutoAdvance();
        }

        if (_options.Measure is string file)
        {
            played.AutoAdvance();
            AddChild(new MapMeasurement { View = new MeasuredMatch(this, played.Map, started.Loaded.Map), Options = _options with { MapId = started.Loaded.Map.Profile.Id }, File = file });
        }

        _loading.Visible = false;
    }

    /// <summary>Ends the match and returns to the new-game screen.</summary>
    /// <remarks>
    /// <para>Purpose: Leave of the knocked-out dialog frees the match, its map and its interface, and shows the screen with its choices kept.</para>
    /// <para>When to use: When one of those buttons is pressed.</para>
    /// <para>Expected outcome: The terrain, the interface and the match are freed, and the new-game screen shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ReturnToLobby()
    {
        _match?.QueueFree();
        _match = null;
        _lobby.SetOverMatch(false);
        _lobby.Visible = true;
        _lobby.Reopen(_chosen);
    }
}
