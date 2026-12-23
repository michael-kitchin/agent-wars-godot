using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Map;
using Godot;
using System.Collections.Immutable;

namespace AgentWars.Godot.Replay;

/// <summary>What the host needs from the client each time a recording opens.</summary>
/// <remarks>
/// <para>Purpose: Keeps the values that the client owns and that change, so the host never reads the client's fields.</para>
/// <para>When to use: Made by the client when a recording is chosen.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Packs">The folder of the map packs.</param>
/// <param name="Options">The launch options, with the relief that applies.</param>
/// <param name="Installed">The installed maps.</param>
internal sealed record RecordingSetup(string Packs, MapLaunchOptions Options, ImmutableArray<MapSummary> Installed);

/// <summary>Opens, shows and closes the recording of the client's game.</summary>
/// <remarks>
/// <para>Purpose: Keeps the recording's glue out of the match's file. A recording opens from the new-game screen's button or from <c>recording=</c>, loads on a worker, and is shown by a <see cref="ReplayScreen"/> until the player leaves. A refusal is shown on the loading screen and logged without the file's path.</para>
/// <para>When to use: The game client makes one once, after the screens exist, and calls <see cref="Process"/> every frame.</para>
/// <para>Expected outcome: The loading screen shows while the file and the map load, then the recording, or one sentence with Back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class RecordingHost : Node
{
    /// <summary>The running open of a recording. A recording that arrives after Cancel frees its pack.</summary>
    private readonly BackgroundLoad<RecordingOpening> _opening = new(opening => opening.Opened?.Loaded.Pack.Dispose());

    /// <summary>The recording on screen, or null.</summary>
    private ReplayScreen? _replay;

    /// <summary>The setup of the open that runs or last ran.</summary>
    private RecordingSetup? _setup;

    /// <summary>A recording chosen before the list of installed maps was read, or null.</summary>
    private string? _waiting;

    /// <summary>The root that the interface goes into.</summary>
    public Control InterfaceRoot { get; init; } = null!;

    /// <summary>The new-game screen.</summary>
    public LobbyScreen Lobby { get; init; } = null!;

    /// <summary>The loading screen.</summary>
    public LoadingScreen Loading { get; init; } = null!;

    /// <summary>The gate for engine calls from workers.</summary>
    public EngineGate Gate { get; init; } = null!;

    /// <summary>The player's saved display choices.</summary>
    public ClientSettings Settings { get; init; } = null!;

    /// <summary>The layer that shows tips, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A replay gives it the hex tooltip's source.</para>
    /// <para>When to use: Set by the client when it creates the host.</para>
    /// <para>Expected outcome: The replay sets and clears the layer's hex source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal TooltipLayer? Tips { get; set; }

    /// <summary>Raised after the recording is closed.</summary>
    /// <remarks>
    /// <para>Purpose: The client shows the new-game screen with its choices kept.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each recording that the player leaves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Closed;

    /// <summary>Whether a recording is loading or on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A second open or a match start is refused meanwhile.</para>
    /// <para>When to use: Before a start.</para>
    /// <para>Expected outcome: True from <see cref="Open"/> until the player leaves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsBusy => _opening.IsRunning || _replay is not null;

    /// <summary>Whether a recording could not be opened.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot run stops instead of waiting for a picture.</para>
    /// <para>When to use: By the client's <c>HasFailed</c>.</para>
    /// <para>Expected outcome: False until an open fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFailed { get; private set; }

    /// <summary>Whether the recording's first frame is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot waits for it.</para>
    /// <para>When to use: By the client's <c>IsDrawn</c>.</para>
    /// <para>Expected outcome: True once the map has drawn a board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsDrawn => _replay?.IsDrawn == true;

    /// <summary>Takes the recording that was chosen before the maps were read.</summary>
    /// <remarks>
    /// <para>Purpose: The check of the map needs the list of installed maps, so an early choice waits for it.</para>
    /// <para>When to use: When the list has been read.</para>
    /// <para>Expected outcome: The path once, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TakeWaiting()
    {
        string? path = _waiting;
        _waiting = null;
        return path;
    }

    /// <summary>Waits for the list of installed maps before opening a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the loading screen at once, so the button answers while the maps are still read.</para>
    /// <para>When to use: When a recording is chosen before the list is read. The path is never logged.</para>
    /// <para>Expected outcome: The loading screen shows, and <see cref="TakeWaiting"/> gives the path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    public void Wait(string path)
    {
        if (IsBusy)
        {
            return;
        }

        _waiting = path;
        ShowLoading("Looking for the installed maps");
    }

    /// <summary>Opens a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the loading screen and starts the open on a worker.</para>
    /// <para>When to use: When the picker raises a file, and for <c>recording=</c>. The path is never logged.</para>
    /// <para>Expected outcome: The loading screen shows until the open has finished.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    /// <param name="setup">The values of the client.</param>
    public void Open(string path, RecordingSetup setup)
    {
        if (IsBusy)
        {
            return;
        }

        _setup = setup;
        ShowLoading("Reading the recording");
        var request = new RecordingRequest(path, setup.Packs, setup.Options, setup.Installed, setup.Options.RecordingTurn);
        _opening.Begin("Reading the recording", (token, step) => Task.FromResult(RecordingLoader.Load(request, Gate, step, token)));
    }

    /// <summary>Polls the worker.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the step to the loading screen and finishes the open on the main thread.</para>
    /// <para>When to use: Called by the engine every frame.</para>
    /// <para>Expected outcome: The recording is on screen, or the loading screen shows one sentence with Back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!_opening.IsRunning)
        {
            return;
        }

        Loading.SetStep(_opening.Step);
        if (_opening.Poll() is { } opening)
        {
            Finish(opening);
        }
    }

    /// <summary>Cancels a running open.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel on the loading screen. A recording that arrives later is freed by the load.</para>
    /// <para>When to use: When the loading screen raises Cancel or Back, and on exit.</para>
    /// <para>Expected outcome: Nothing is left running for the main thread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Cancel()
    {
        _opening.Cancel();
        _waiting = null;
    }

    /// <summary>Stops everything and frees the recording on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Closing the window must not freeze it or leave a pack open.</para>
    /// <para>When to use: Called by the engine when the client leaves the tree.</para>
    /// <para>Expected outcome: The open is cancelled and the screen is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        Cancel();
        _replay?.Close();
        _replay = null;
    }

    /// <summary>Shows the loading screen for a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the new-game screen and shows the first step.</para>
    /// <para>When to use: When an open or a wait starts.</para>
    /// <para>Expected outcome: The loading screen reads "Loading recording".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The first step.</param>
    private void ShowLoading(string step)
    {
        Lobby.Visible = false;
        Loading.Visible = true;
        Loading.Begin("recording", AgentWars.Presentation.Progress.LoadKind.Recording);
        Loading.SetStep(step);
    }

    /// <summary>Shows the recording or the sentence that says why not.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the replay screen on the main thread. A damaged or unreadable file shows the fixed sentence, and only the type of an unexpected error is logged.</para>
    /// <para>When to use: When the open has finished.</para>
    /// <para>Expected outcome: The recording is on screen, or the loading screen shows one sentence with Back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opening">The finished open.</param>
    private void Finish(Task<RecordingOpening> opening)
    {
        if (opening.IsCanceled)
        {
            return;
        }

        if (opening.IsFaulted)
        {
            GameLog.Info("A recording could not be opened ({0})", opening.Exception?.GetBaseException().GetType().Name ?? "unknown");
            Fail(RecordingMessages.For(RecordingProblem.Damaged));
            return;
        }

        if (opening.Result.Opened is not { } opened)
        {
            Fail(opening.Result.Refusal ?? RecordingMessages.For(RecordingProblem.Damaged));
            return;
        }

        _replay = new ReplayScreen { Name = "Replay", Opened = opened, Options = _setup!.Options, InterfaceRoot = InterfaceRoot, Settings = Settings, Tips = Tips };
        _replay.LeaveRequested += Leave;
        AddChild(_replay);
        Loading.Visible = false;
    }

    /// <summary>Shows a sentence with Back.</summary>
    /// <remarks>
    /// <para>Purpose: One sentence from <see cref="RecordingMessages"/>.</para>
    /// <para>When to use: When an open fails.</para>
    /// <para>Expected outcome: The loading screen shows the sentence and the host counts as failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    private void Fail(string sentence)
    {
        Loading.Fail(sentence);
        HasFailed = true;
    }

    /// <summary>Closes the recording and tells the client.</summary>
    /// <remarks>
    /// <para>Purpose: Close recording, P and Escape leave at once, also while a turn plays or loads.</para>
    /// <para>When to use: When the replay screen raises <c>LeaveRequested</c>.</para>
    /// <para>Expected outcome: The replay is freed and <see cref="Closed"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Leave()
    {
        _replay?.Close();
        _replay = null;
        Closed?.Invoke();
    }
}
