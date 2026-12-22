using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Opens a saved match for solo play: the question, the list, the file dialog and the seat dialog.</summary>
/// <remarks>
/// <para>Purpose: Load game… on the game menu, the new-game bar and the title screen all run through this one flow. It never loads by itself: it raises <see cref="LoadChosen"/> and the client replaces the match.</para>
/// <para>When to use: One for the client, with its dialogs added under the interface root.</para>
/// <para>Expected outcome: A file is read on a worker, and a problem shows its sentence in the panel while the running match stays as it was. A file with several active human seats asks which seat the player takes.</para>
/// <para>Exceptions: None thrown to the caller.</para>
/// </remarks>
internal sealed partial class LoadGameFlow : Node
{
    /// <summary>The newest files the panel lists.</summary>
    private const int Listed = 8;

    /// <summary>The list.</summary>
    private readonly LoadGamePanel _panel = new();

    /// <summary>The seat dialog.</summary>
    private readonly LoadSavedDialog _seats = new();

    /// <summary>The question over a live match.</summary>
    private readonly ConfirmDialog _question = new();

    /// <summary>The question that the host of a match between computers is asked, after the seat dialog.</summary>
    private readonly ConfirmDialog _hostedQuestion = new();

    /// <summary>The system's Open dialog.</summary>
    private readonly FileDialog _browse = new()
    {
        Name = "LoadGameDialog",
        Title = "Load game",
        FileMode = FileDialog.FileModeEnum.OpenFile,
        Access = FileDialog.AccessEnum.Filesystem,
        UseNativeDialog = true,
    };

    /// <summary>This computer's settings, which remember the folder.</summary>
    private readonly ClientSettings _settings;

    /// <summary>Gives the facts that decide whether a load may start and whether it asks.</summary>
    private readonly Func<SaveLoadInput> _facts;

    /// <summary>Gives the matches folder.</summary>
    private readonly Func<string> _matches;

    /// <summary>Gives the maps that are installed, for their names.</summary>
    private readonly Func<ImmutableArray<MapSummary>> _maps;

    /// <summary>The list that is being read, or null.</summary>
    private Task<ImmutableArray<SavedMatchFile>>? _listing;

    /// <summary>The files that the panel shows.</summary>
    private ImmutableArray<SavedMatchFile> _listed = [];

    /// <summary>The file that is being inspected, or null.</summary>
    private Task<MatchFileHeader>? _inspecting;

    /// <summary>The path of the file that is being inspected or asked about.</summary>
    private string _file = string.Empty;

    /// <summary>The header of the file that waits for a seat choice.</summary>
    private MatchFileHeader? _header;

    /// <summary>Whether the seat dialog was opened for the host of a match between computers.</summary>
    private bool _hosted;

    /// <summary>The seats that the host chose, which wait for the answer to the question.</summary>
    private LoadHandover? _hostedHandover;

    /// <summary>Whether the file came from the panel, so that a problem shows there.</summary>
    private bool _viaPanel;

    /// <summary>Raised with the file and the seats to hand over when the player confirms a load.</summary>
    public event Action<string, LoadHandover>? LoadChosen;

    /// <summary>Raised with a sentence when a file chosen without the panel cannot be opened.</summary>
    public event Action<string>? Refused;

    /// <summary>Sets the flow up and adds its dialogs.</summary>
    /// <remarks>
    /// <para>Purpose: Takes what the flow reads.</para>
    /// <para>When to use: When the client is built.</para>
    /// <para>Expected outcome: A node to add to the tree, with its dialogs as children.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">This computer's settings.</param>
    /// <param name="facts">Gives the facts of the match under the screen, if any.</param>
    /// <param name="matches">Gives the matches folder.</param>
    /// <param name="maps">Gives the installed maps.</param>
    public LoadGameFlow(ClientSettings settings, Func<SaveLoadInput> facts, Func<string> matches, Func<ImmutableArray<MapSummary>> maps)
    {
        _settings = settings;
        _facts = facts;
        _matches = matches;
        _maps = maps;
        Name = "LoadGameFlow";
        AddChild(_panel);
        AddChild(_seats);
        AddChild(_question);
        AddChild(_hostedQuestion);
        AddChild(_browse);
        _browse.AddFilter("*.agentwars, *.sqlite", "Agent Wars save");
        _browse.AddFilter("*", "Any file");
        _browse.FileSelected += path => Inspect(path, true);
        _panel.BrowseRequested += Browse;
        _panel.LoadChosen += index =>
        {
            if (index >= 0 && index < _listed.Length)
            {
                Inspect(_listed[index].Path, true);
            }
        };
        _question.Confirmed += ShowPanel;
        _seats.Confirmed += SeatsConfirmed;
        _hostedQuestion.Confirmed += () =>
        {
            if (_hostedHandover is { } handover)
            {
                LoadChosen?.Invoke(_file, handover);
            }
        };
    }

    /// <summary>Starts Load game….</summary>
    /// <remarks>
    /// <para>Purpose: Asks first over a live match, then opens the panel.</para>
    /// <para>When to use: When Load game… is chosen on the menu or a bar.</para>
    /// <para>Expected outcome: Nothing when the rules refuse a load. Otherwise the question or the panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Open()
    {
        SaveLoadInput facts = _facts();
        if (!SaveLoadAvailability.Load(facts).Enabled)
        {
            return;
        }

        if (SaveLoadAvailability.NeedsConfirm(facts))
        {
            _question.Ask(SaveLoadMessages.LoadQuestionHeading, SaveLoadMessages.LoadQuestionBody, SaveLoadMessages.LoadQuestionConfirm);
            return;
        }

        ShowPanel();
    }

    /// <summary>Opens a file that the player chose without the panel, such as the title screen's Continue.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the file and asks about seats when needed, with no panel.</para>
    /// <para>When to use: When the title screen's Continue is pressed.</para>
    /// <para>Expected outcome: <see cref="LoadChosen"/>, the seat dialog, or <see cref="Refused"/> with the file's problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    public void OpenFile(string path) => Inspect(path, false);

    /// <summary>Reads the finished work.</summary>
    /// <remarks>
    /// <para>Purpose: The list and the header are read on workers and handled here, on the main thread.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The panel fills, or the seat dialog opens, or a load is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            ShowList(listed);
        }

        if (_inspecting is { IsCompleted: true } done)
        {
            _inspecting = null;
            Inspected(done);
        }
    }

    /// <summary>Reads the newest files on a worker and opens the panel.</summary>
    private void ShowPanel()
    {
        _panel.Begin();
        string folder = _matches();
        _listing = Task.Run(() => SavedMatchFiles.Newest(folder, Listed));
    }

    /// <summary>Fills the panel with the list.</summary>
    private void ShowList(Task<ImmutableArray<SavedMatchFile>> listed)
    {
        if (!listed.IsCompletedSuccessfully)
        {
            GameLog.Info("The saved matches could not be listed ({0})", listed.Exception?.GetBaseException().GetType().Name ?? "unknown");
            _panel.ShowProblem(SaveLoadMessages.ListFailed);
            return;
        }

        _listed = listed.Result;
        ImmutableArray<MapSummary> maps = _maps();
        DateTimeOffset now = DateTimeOffset.Now;
        _panel.ShowRows(SavedMatchRows.Rows([.. _listed.Select(file => InputOf(file, maps))], now));
    }

    /// <summary>Makes the row input of a file.</summary>
    private static SavedMatchFileInput InputOf(SavedMatchFile file, ImmutableArray<MapSummary> maps)
    {
        MatchFileHeader header = file.Header;
        string name = maps.FirstOrDefault(map => string.Equals(map.Id, header.MapId, StringComparison.Ordinal))?.DisplayName ?? header.MapId;
        int humans = header.Seats.Count(seat => seat.IsActive && seat.Kind == SeatKind.Human);
        int ai = header.Seats.Count(seat => seat.IsActive && seat.Kind != SeatKind.Human);
        return new SavedMatchFileInput(name, header.TurnNumber, header.IsFinished, humans, ai, file.SavedAt);
    }

    /// <summary>Opens the system's Open dialog at the last folder.</summary>
    private void Browse()
    {
        string folder = _settings.Current.SaveFolder;
        _browse.CurrentDir = Directory.Exists(folder) ? folder : Directory.Exists(_matches()) ? _matches() : OS.GetSystemDir(OS.SystemDir.Documents);
        _browse.PopupCenteredRatio(0.6f);
    }

    /// <summary>Starts reading a file's header on a worker.</summary>
    private void Inspect(string path, bool viaPanel)
    {
        if (_inspecting is not null)
        {
            return;
        }

        _file = path;
        _viaPanel = viaPanel;
        _header = null;
        _inspecting = Task.Run(() => MatchFileInspector.Inspect(path));
    }

    /// <summary>Handles a read header: a problem, a seat choice, or the load.</summary>
    private void Inspected(Task<MatchFileHeader> done)
    {
        if (!done.IsCompletedSuccessfully)
        {
            Exception problem = done.Exception?.GetBaseException() ?? new InvalidOperationException();
            GameLog.Info("A saved match could not be read ({0})", problem.GetType().Name);
            Problem(MatchFileMessages.For(problem is MatchStorageException { Problem: { } known } ? known : MatchFileProblem.Damaged));
            return;
        }

        MatchFileHeader header = done.Result;
        if (!_maps().Any(map => string.Equals(map.Id, header.MapId, StringComparison.Ordinal)))
        {
            Problem(MatchFileMessages.For(MatchFileProblem.UnknownMap));
            return;
        }

        if (_facts().Hosted && header.IsFinished)
        {
            Problem(AgentWars.Host.Lobby.LobbyRefusedException.FinishedMatch);
            return;
        }

        RememberFolder();
        _panel.Close();
        _header = header;
        _hosted = _facts().Hosted;
        if (_hosted)
        {
            ImmutableArray<LoadDialogRow> hostedRows = LoadHandoverModel.Rows(header);
            ImmutableArray<bool> was = [.. hostedRows.Select(row => header.Seats.First(seat => seat.Id.Number == row.Seat).Kind == SeatKind.Human)];
            _seats.ShowRows(LoadHandoverModel.Subtitle(header, _maps().First(map => string.Equals(map.Id, header.MapId, StringComparison.Ordinal)).DisplayName), hostedRows, was);
            return;
        }

        if (!LoadHandoverModel.NeedsSoloChoice(header))
        {
            LoadChosen?.Invoke(_file, new LoadHandover([], [], null));
            return;
        }

        string name = _maps().First(map => string.Equals(map.Id, header.MapId, StringComparison.Ordinal)).DisplayName;
        ImmutableArray<LoadDialogRow> rows = LoadHandoverModel.SoloRows(header);
        ImmutableArray<bool> wasHuman = [.. rows.Select(row => header.Seats.First(seat => seat.Id.Number == row.Seat).Kind == SeatKind.Human)];
        _seats.ShowSolo(LoadHandoverModel.Subtitle(header, name), rows, wasHuman);
    }

    /// <summary>Takes the seat dialog's answer: a solo load goes on, and a host's load is asked about first while its match runs.</summary>
    private void SeatsConfirmed(ImmutableArray<LoadSeatChoice> choices)
    {
        if (_header is not { } header)
        {
            return;
        }

        if (!_hosted)
        {
            LoadChosen?.Invoke(_file, LoadHandoverModel.SoloResolve(header, choices));
            return;
        }

        LoadHandover handover = LoadHandoverModel.Resolve(header, choices);
        if (!SaveLoadAvailability.AsksHostedQuestion(_facts()))
        {
            LoadChosen?.Invoke(_file, handover);
            return;
        }

        _hostedHandover = handover;
        _hostedQuestion.Ask(SaveLoadMessages.HostedLoadHeading, SaveLoadMessages.HostedLoadBody, SaveLoadMessages.HostedLoadConfirm);
    }

    /// <summary>Shows a problem in the panel, or raises it when there is no panel.</summary>
    private void Problem(string sentence)
    {
        if (_viaPanel)
        {
            _panel.ShowProblem(sentence);
            return;
        }

        Refused?.Invoke(sentence);
    }

    /// <summary>Remembers the folder of a file that was chosen by hand outside the automatic saves.</summary>
    private void RememberFolder()
    {
        string folder = Path.GetDirectoryName(_file) ?? string.Empty;
        if (_viaPanel && folder.Length > 0 && !string.Equals(Path.GetFileName(folder), AutosaveFolder.FolderName, StringComparison.Ordinal) && !string.Equals(folder, _matches(), StringComparison.Ordinal))
        {
            _settings.SaveFolder(folder);
        }
    }
}
