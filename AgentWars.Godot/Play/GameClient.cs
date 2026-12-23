using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Replay;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Clients;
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

    /// <summary>Joins a match on another computer.</summary>
    private JoinFlow _join = null!;

    /// <summary>The title's choices.</summary>
    private TitleRouter _titles = null!;

    /// <summary>Whether the match on screen runs on another computer.</summary>
    private bool _joined;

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

    /// <summary>What follows the result of a match between computers: the strip and the way back to the lobby.</summary>
    private NetworkResultFlow _netResult = null!;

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

    /// <summary>Starts a load of a saved match.</summary>
    private SoloLoadFlow _soloLoad = null!;

    /// <summary>Finds the match that Continue opens.</summary>
    private TitleContinue _titleContinue = null!;

    /// <summary>The faint map behind the title screen.</summary>
    private TitleBackdrop _backdrop = null!;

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
    public bool HasFailed => _failed || _join.Hosting.Failed || _recordings?.HasFailed == true || _match?.HasFailed == true;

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
        _settings = ClientSettings.Load().FollowingPalette(_options.PaletteGiven);
        _commanders = new CommanderDesk(_settings, _options.Models);
        WindowModes.Start(GetWindow(), _settings.Current.Window, _options.Screenshot is null && _options.Measure is null);
        _settings.Changed += preferences => WindowModes.Follow(GetWindow(), preferences.Window);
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
        _title = new TitleScreen { Name = "Title", Entries = TitleModel.EntriesFor(null, true, true, DateTimeOffset.Now) };
        _overMatch = new NewGameOverMatch(_lobby, _lobbyRoot, () => _chosen);
        _lobby.CloseRequested += () => _overMatch.Close();
        _preview = new LobbyPreview { Name = "Preview", Gate = _gate, Options = () => _options with { Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) } };
        _preview.StatusChanged += _lobby.SetPreviewStatus;
        _settings.Changed += preferences =>
        {
            if (!_options.ReliefGiven)
            {
                _preview.SetRelief(preferences.Relief);
            }
        };
        AddChild(_preview);
        _backdrop = new TitleBackdrop(_title, _preview, () => _lobby.Visible);
        _lobby.ModelChanged += _ => _preview.Sync(_lobby);
        _lobby.VisibilityChanged += () => _preview.Sync(_lobby);
        _lobby.SettingsRequested += () => _settingsDialog.Toggle();
        _lobby.SavedNickname = _settings.Current.Nickname;
        _commanders.Attach(_lobby);
        _lobby.NicknameKept += _settings.SaveNickname;
        bool joining = _options.Network.Join is not null;
        bool titleFirst = _options.Match is null && _options.Recording is null && _options.Load is null && !_options.NewGameScreenRequested && !joining;
        _lobby.Visible = !titleFirst && !joining && !_options.Network.Host;
        _title.Visible = titleFirst;
        root.AddChild(_title);
        root.AddChild(_lobby);
        var joinScreen = new JoinScreen { Name = "Join", Visible = false };
        var networkLobby = new NetworkLobbyScreen { Name = "NetworkLobby", Visible = false };
        root.AddChild(joinScreen);
        root.AddChild(networkLobby);
        root.AddChild(_loading);
        _settingsDialog = new SettingsDialog { Name = "Settings", Preferences = _settings };
        _settingsDialog.ReliefChosen += relief => _settings.Save(relief);
        root.AddChild(_settingsDialog);
        _questions = new StartQuestions(root, BeginStart);
        _soloLoad = new SoloLoadFlow(new SoloLoadParts { Lobby = _lobby, Loading = _loading, Start = _start, Gate = _gate, Settings = _settings, Commanders = _commanders, Options = () => _options, Packs = () => _packs, Maps = () => _maps, Facts = LoadFacts, FreeMatch = FreeMatch, HostedLoad = (file, handover) => _join.Hosting.ReplaceMatchWithSaved(file, handover) });
        root.AddChild(_soloLoad.Flow);
        _settingsDialog.Show(_settings.Relief);
        _join = new JoinFlow { Name = "JoinFlow", Join = joinScreen, Lobby = networkLobby, Loading = _loading, Preview = _preview, Recent = new RecentGames(ProjectSettings.GlobalizePath("user://")), Settings = _settings, Gate = _gate, Commanders = _commanders, Options = () => _options with { Relief = _options.ReliefGiven ? _options.Relief : ClientSettings.NameOf(_settings.Relief) }, Maps = () => _maps };
        _join.MatchReady += started => ShowMatch(started, true);
        var resultStrip = new NetworkResultStrip();
        root.AddChild(resultStrip);
        _netResult = new NetworkResultFlow(resultStrip, _join, _lobby, () => _match = null);
        AddChild(_join);
        _titleContinue = new TitleContinue(_title, _loading, _soloLoad.Flow, (() => AgentWars.Host.Saving.SavedMatch.FolderOf(_options.Matches), () => _maps));
        AddChild(_titleContinue);
        _titles = new TitleRouter(_title, _lobby, _settingsDialog, _join, this, _titleContinue);
        _title.Chosen += _titles.Choose;
        _join.Closed += _titles.Show;
        _lobby.BackRequested += _titles.Show;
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
            _join.Packs = _packs;
            _join.ThisComputerOnly = _options.Network.ThisComputerOnly;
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
            AddChild(new MapScreenshot { Path = picture, Panel = _options.Panel, IsReady = () => IsDrawn || (_options.Match is null && _options.Recording is null && _options.Load is null && (_lobby.Visible || (_title.Visible && _backdrop.IsSettled)) && _maps.Length > 0), HasFailed = () => HasFailed });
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
        _backdrop.SetMaps(_maps);
        if (_options.Network.Join is not null)
        {
            _join.StartFromOptions(_options.Network);
            return;
        }

        if (_options.Network.Host && _options.Load is null)
        {
            _title.Visible = !_join.Hosting.OpenHosted();
            return;
        }

        if (_options.Network.Host && _options.Load is { } saved)
        {
            _title.Visible = !_join.Hosting.OpenHostedLoad(saved, [.. _options.AiSeats], [.. _options.HumanSeats]);
            return;
        }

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

        if (_options.Match is null)
        {
            return;
        }

        if (MatchLaunch.ModelOf(_options, _maps, out string? refusal) is { } model)
        {
            BeginStart(model);
        }
        else
        {
            Refuse(refusal!);
        }
    }

    /// <summary>Loads the saved match of <c>load=</c> in the background.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the loading screen and starts <see cref="SavedMatchStarter"/>. Planning stays off until the player presses Start.</para>
    /// <para>When to use: When the worker's read of the maps has finished and <c>load=</c> was given.</para>
    /// <para>Expected outcome: The loading screen shows until <see cref="FinishStart"/> runs. The remembered last game does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void BeginLoad() => _soloLoad.Begin(_options.Load!, new LoadHandover(_options.AiSeats, _options.HumanSeats, null));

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

        _questions.Ask(model);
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

        FreeMatch();
        _soloLoad.Reset();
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
        if (_join.IsLoading)
        {
            _join.Leave();
            return;
        }

        _start.Cancel();
        _recordings?.Cancel();
        _loading.Visible = false;
        if (_titleContinue.TakeOrigin())
        {
            _titles.Show();
            return;
        }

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
            // The load's own sentences name no path, and neither does the log.
            _loading.Fail(MatchLaunch.FailureSentence(start, _soloLoad.IsLoading));
            _failed = true;
            return;
        }

        Started started = start.Result;
        if (_chosen is not null && _options.Match is null && !_soloLoad.IsLoading)
        {
            _commanders.Started(_chosen, _lobby);
        }

        ShowMatch(started, false);
    }

    /// <summary>Shows a started match.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the match screen on the main thread for a match of this process and for a joined one alike.</para>
    /// <para>When to use: When a start or a join has finished with no failure.</para>
    /// <para>Expected outcome: The match's map is on screen and its first view is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="started">The started match.</param>
    /// <param name="joined">Whether the match runs on another computer.</param>
    private void ShowMatch(Started started, bool joined)
    {
        _joined = joined;
        _titleContinue.TakeOrigin();
        PlayedMatch played = MatchLaunch.Build(started, joined ? null : _chosen, new MatchLaunchContext { Options = _options, Settings = _settings, InterfaceRoot = _lobbyRoot, Commanders = _commanders, Lobby = _lobby, Tips = _tips, OverMatch = _overMatch, HasMatch = () => _match is not null, Leave = ReturnToLobby, Network = _join.Hosting.PlayFor(started.Session), FileLinks = !joined ? _soloLoad.Links() : started.Session is HostingMatchSession ? _soloLoad.Links() with { LoadedName = null } : null });
        _match = played;
        _netResult.Attach(played, started.Session);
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

    /// <summary>Frees the match that runs, if any.</summary>
    /// <remarks>
    /// <para>Purpose: A saved match replaces it, and two matches' maps are never held together.</para>
    /// <para>When to use: When a load starts.</para>
    /// <para>Expected outcome: The match and the screen's over-match state are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FreeMatch()
    {
        _match?.Free();
        _match = null;
        _lobby.SetOverMatch(false);
    }

    /// <summary>Gives the facts of the match under the new-game screen, for the question of a load.</summary>
    /// <remarks>
    /// <para>Purpose: The Load game flow asks "Load a saved game?" only over a match that runs.</para>
    /// <para>When to use: When Load game… is chosen.</para>
    /// <para>Expected outcome: A record that names the match, whether it ended, and whether the screen lies over it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SaveLoadInput LoadFacts() => new(_match is not null, _match is { IsRunning: false }, false, _lobby.Visible && _lobby.OverMatch, _joined && _match?.Network is null ? AgentWars.Presentation.Players.LeaveKind.Guest : AgentWars.Presentation.Players.LeaveKind.Solo, false) { Hosted = _match?.Network is not null };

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
        if (_joined)
        {
            _joined = false;
            _titles.Show();
            return;
        }

        _lobby.Visible = true;
        _lobby.Reopen(_chosen);
    }
}
