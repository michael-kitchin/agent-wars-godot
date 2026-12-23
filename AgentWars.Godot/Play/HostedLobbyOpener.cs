using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Network;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Opens the lobby of a match that this player hosts: a new one, or a saved match with seats to claim.</summary>
/// <remarks>
/// <para>Purpose: Keeps the start of a hosted lobby, and the Load saved match dialog that replaces it, apart from the flow that joins other people's lobbies. It reads the flow's state through the delegates it is given and owns no connection.</para>
/// <para>When to use: Built once by <see cref="JoinFlow"/> after the lobby's reader exists. The title screen's Host multiplayer, <c>host=on</c> and the lobby's Load saved match end here.</para>
/// <para>Expected outcome: The hosted game is started on a worker through <see cref="HostedLobbyStage"/>, and the host player's name is handed back to the flow.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class HostedLobbyOpener : Node
{
    /// <summary>Picks a saved match for the lobby, and asks who sits where.</summary>
    private HostLoadFlow? _loadFlow;

    /// <summary>The saved match that waits for the ended match to let go of its file, and the seats to hand over.</summary>
    private (string File, LoadHandover Handover)? _afterClosings;

    /// <summary>The start of the lobby and its controls, which the flow polls.</summary>
    public required HostedLobbyStage Stage { get; init; }

    /// <summary>The multiplayer lobby screen.</summary>
    public required NetworkLobbyScreen Screen { get; init; }

    /// <summary>Reads the lobby's updates and draws the lobby.</summary>
    public required JoinedLobby Joined { get; init; }

    /// <summary>The host player's commander keys and model list.</summary>
    public required CommanderDesk Commanders { get; init; }

    /// <summary>The saved choices of the player, which hold the name.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The folder of the map packs.</summary>
    public required Func<string> Packs { get; init; }

    /// <summary>The launch options, whose match folder the match file goes to.</summary>
    public required Func<MapLaunchOptions> Options { get; init; }

    /// <summary>The maps that are installed, or none while they are read.</summary>
    public required Func<ImmutableArray<MapSummary>> Maps { get; init; }

    /// <summary>Whether the door listens on this computer only.</summary>
    public required Func<bool> ThisComputerOnly { get; init; }

    /// <summary>Whether the flow holds no session and no attempt, so that a lobby may open.</summary>
    public required Func<bool> FlowIsIdle { get; init; }

    /// <summary>The hosted session of the flow, or null.</summary>
    public required Func<HostingMatchSession?> Session { get; init; }

    /// <summary>Closes the flow's session and connection and clears its lobby, before a saved match replaces them.</summary>
    public required Action ResetFlow { get; init; }

    /// <summary>Takes the host player's cleaned name.</summary>
    public required Action<string> NameChosen { get; init; }

    /// <summary>The loading screen, which shows while a saved match is read and says why a lobby could not open.</summary>
    public required LoadingScreen Loading { get; init; }

    /// <summary>Tells the flow that the loading screen is its own, so that Cancel and Back leave the flow.</summary>
    public required Action LoadingShown { get; init; }

    /// <summary>Whether the last start of a lobby failed.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot run that opens a lobby must stop with a failure instead of waiting for a picture that never comes.</para>
    /// <para>When to use: By the client's failure check.</para>
    /// <para>Expected outcome: True from the failure until the next start begins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Failed => Stage.Problem.Length > 0;

    /// <summary>Shows the loading screen for a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: Reading the map of a saved match takes seconds, and the lobby before it is closed by then.</para>
    /// <para>When to use: Just before the start.</para>
    /// <para>Expected outcome: The loading screen names the saved game.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowLoading()
    {
        LoadingShown();
        Loading.Visible = true;
        Loading.Begin("the saved game", AgentWars.Presentation.Progress.LoadKind.SavedGame);
        Loading.SetStep(string.Empty);
    }

    /// <summary>Says why the lobby could not open.</summary>
    /// <remarks>
    /// <para>Purpose: Without it the player would land on the title screen with no reason.</para>
    /// <para>When to use: When the start failed.</para>
    /// <para>Expected outcome: The loading screen shows the sentence and Back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ShowFailure()
    {
        ShowLoading();
        Loading.Fail(Stage.Problem);
    }

    /// <summary>Opens the lobby of a match that this player hosts.</summary>
    /// <remarks>
    /// <para>Purpose: Host multiplayer on the title screen. The host's own client sits in the lobby like a guest, with the host's controls on top. The door stays shut until the player opens it.</para>
    /// <para>When to use: When Host multiplayer is chosen, or <c>host=on</c> is given.</para>
    /// <para>Expected outcome: True when the lobby starts, and the lobby screen shows when the hosted game is up. False, with nothing done, while a lobby or a connection exists or the maps are still being read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OpenHosted()
    {
        if (!CanOpen())
        {
            return false;
        }

        Prepare();
        Stage.SeatAtFirst();
        Stage.FullDetail = Options().FullDetail;
        Stage.Begin(Packs(), Maps(), Options().Matches, Commanders);
        return true;
    }

    /// <summary>Opens the lobby of a saved match that this player hosts, with no dialog.</summary>
    /// <remarks>
    /// <para>Purpose: <c>host=on</c> together with <c>load=</c> opens the file in a lobby at once, with the launch options' hand-overs and the host player at the first human seat.</para>
    /// <para>When to use: When the client starts with both options.</para>
    /// <para>Expected outcome: True when the lobby starts. False, with nothing done, while a lobby or a connection exists or the maps are still being read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The saved match.</param>
    /// <param name="toAi">The human seats that the AI takes.</param>
    /// <param name="toHuman">The AI seats that humans take.</param>
    public bool OpenHostedLoad(string file, ImmutableArray<int> toAi, ImmutableArray<int> toHuman)
    {
        if (!CanOpen())
        {
            return false;
        }

        Prepare();
        int? host = null;
        try
        {
            MatchFileHeader header = MatchFileInspector.Inspect(file);
            LoadHandover defaults = LoadHandoverModel.Resolve(header, LoadHandoverModel.Defaults(LoadHandoverModel.Rows(header)));
            host = defaults.HostSeat;
        }
        catch (MatchStorageException)
        {
            host = null;
        }

        ShowLoading();
        Stage.FullDetail = Options().FullDetail;
        Stage.BeginLoaded(Packs(), Maps(), Options().Matches, Commanders, file, new LoadHandover(toAi, toHuman, host));
        return true;
    }

    /// <summary>Tells whether a lobby may be opened now.</summary>
    /// <remarks>
    /// <para>Purpose: One lobby or connection at a time, and not before the maps are read.</para>
    /// <para>When to use: Before opening a lobby.</para>
    /// <para>Expected outcome: True when nothing is running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool CanOpen() => !Stage.IsStarting && FlowIsIdle() && !Maps().IsDefaultOrEmpty;

    /// <summary>Connects the lobby's parts and takes the host player's name.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by a new lobby and a saved match.</para>
    /// <para>When to use: Just before a hosted game is started.</para>
    /// <para>Expected outcome: The driver exists, the name is given to the flow and Load saved match is wired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Prepare()
    {
        Stage.Ensure(Screen, Joined, Session, Commanders, ThisComputerOnly());
        if (_loadFlow is null)
        {
            _loadFlow = new HostLoadFlow(Maps);
            _loadFlow.Opened += ReplaceWithSaved;
            AddChild(_loadFlow);
            Screen.AddChild(_loadFlow.Dialog);
            Screen.LoadRequested += _loadFlow.Pick;
        }

        string cleaned = Nicknames.Normalize(Settings.Current.Nickname);
        NameChosen(cleaned.Length > 0 ? cleaned : "Player");
    }

    /// <summary>Closes the lobby that is open and opens the saved match in a new one.</summary>
    /// <remarks>
    /// <para>Purpose: Load saved match in the host's lobby. The people who joined are told that the host left, and join again.</para>
    /// <para>When to use: When the host player opens the lobby in the load dialog.</para>
    /// <para>Expected outcome: The old hosted game is closed and the new one starts on a worker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The saved match.</param>
    /// <param name="handover">What the host player decided for each seat.</param>
    private void ReplaceWithSaved(string file, LoadHandover handover)
    {
        if (Stage.IsStarting)
        {
            return;
        }

        ResetFlow();
        Stage.Driver?.Reset();
        ShowLoading();
        Stage.FullDetail = Options().FullDetail;
        Stage.BeginLoaded(Packs(), Maps(), Options().Matches, Commanders, file, handover);
    }

    /// <summary>Opens the lobby of a saved match in place of the hosted match that has just been freed.</summary>
    /// <remarks>
    /// <para>Purpose: The host player's Load game… during a hosted match ends that match for everyone, then opens the saved match in a new lobby, as Load saved match does in the lobby. The old match's file and listener close on worker threads, so the new match waits for them.</para>
    /// <para>When to use: After the client freed the running match, from <see cref="SoloLoadFlow"/>.</para>
    /// <para>Expected outcome: The loading screen shows, and the lobby of the saved match opens once the old match has closed. A failure shows on the loading screen, and the old match's file keeps its open turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The saved match.</param>
    /// <param name="handover">The seats to hand over.</param>
    public void ReplaceMatchWithSaved(string file, LoadHandover handover)
    {
        if (Stage.IsStarting)
        {
            GameLog.Info("A saved match was not opened because a hosted lobby was already starting");
            return;
        }

        Prepare();
        ShowLoading();
        _afterClosings = (file, handover);
    }

    /// <summary>Starts the saved match once the ended match has let go of its file.</summary>
    /// <remarks>
    /// <para>Purpose: Reading the saved match before the old one closed could find its file in use.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Nothing while a match still closes. A wait that Cancel on the loading screen ended opens nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_afterClosings is not { } waiting)
        {
            return;
        }

        if (!Loading.Visible)
        {
            // Cancel on the loading screen left the flow, which hides the screen, while the ended match still closed.
            GameLog.Info("The load of a saved match was cancelled before the ended match had closed");
            _afterClosings = null;
            return;
        }

        if (MatchSession.Closings.Count > 0)
        {
            return;
        }

        _afterClosings = null;
        ReplaceWithSaved(waiting.File, waiting.Handover);
    }

    /// <summary>Gives what a hosted match needs from this computer.</summary>
    /// <remarks>
    /// <para>Purpose: The match's Players tab needs the door's launch limit and the stand-in that only this computer knows.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: A record for a hosted session, and null for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The match's session.</param>
    public NetworkPlay? PlayFor(IMatchSession session) => session is HostingMatchSession ? new NetworkPlay(ThisComputerOnly(), DescribeStandIn) : null;

    private string? DescribeStandIn() =>
        Stage.Setup.StandIn() is { } stand ? $"{CommanderTexts.ModelDisplayName(stand.ModelId)} · {CommanderTexts.DoctrineName(stand.Doctrine)}" : null;

    /// <summary>Seats the host player in the lobby that came up, under their own name.</summary>
    /// <remarks>
    /// <para>Purpose: The host's own client sits in the lobby like a guest.</para>
    /// <para>When to use: When the hosted game's session is taken.</para>
    /// <para>Expected outcome: A take-seat request, when a seat was chosen, and a rename are sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The hosted session.</param>
    /// <param name="seat">The seat the lobby was opened for, or null.</param>
    /// <param name="name">The host player's cleaned name.</param>
    public static void SeatHost(HostingMatchSession session, int? seat, string name)
    {
        if (seat is { } number)
        {
            JoinedLobby.Send(session, client => client.Lobby.TakeSeatAsync(number));
        }

        JoinedLobby.Send(session, client => client.Lobby.RenameAsync(name));
    }
}
