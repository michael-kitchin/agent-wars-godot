using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Picks a saved match for the host's lobby and asks who sits where.</summary>
/// <remarks>
/// <para>Purpose: Load saved match in the host's lobby: the system's file dialog, a read of the file's header on a worker, and the dialog of board 07. Nothing here opens the match. That is the owner's job when <see cref="Opened"/> is raised.</para>
/// <para>When to use: One for the join flow. Call <see cref="Pick"/> when the lobby's Load saved match is pressed.</para>
/// <para>Expected outcome: <see cref="Opened"/> is raised once with the file and the handover when the host player confirms. A refused file shows its sentence and never its path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class HostLoadFlow : Node
{
    /// <summary>The system's file dialog.</summary>
    private readonly FileDialog _files = new()
    {
        Name = "SavedMatchFileDialog",
        Title = "Load saved match",
        FileMode = FileDialog.FileModeEnum.OpenFile,
        Access = FileDialog.AccessEnum.Filesystem,
        UseNativeDialog = true,
    };

    /// <summary>The dialog with the seat rows.</summary>
    private readonly LoadSavedDialog _dialog = new();

    /// <summary>Gives the maps that are installed.</summary>
    private readonly Func<ImmutableArray<MapSummary>> _maps;

    /// <summary>The read of the picked file's header, while it runs.</summary>
    private Task<MatchFileHeader>? _reading;

    /// <summary>The file that was picked.</summary>
    private string? _file;

    /// <summary>The header of the picked file.</summary>
    private MatchFileHeader? _header;

    /// <summary>Raised with the file and the handover when the host player opens the lobby.</summary>
    public event Action<string, LoadHandover>? Opened;

    /// <summary>Makes the flow.</summary>
    /// <remarks>
    /// <para>Purpose: Names the source of the map list.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A node whose children are the two dialogs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">Gives the installed maps.</param>
    public HostLoadFlow(Func<ImmutableArray<MapSummary>> maps)
    {
        Name = "HostLoadFlow";
        _maps = maps;
    }

    /// <summary>The dialog with the seat rows. The owner adds it to the lobby screen, which is where the other dialogs of the lobby are drawn.</summary>
    public LoadSavedDialog Dialog => _dialog;

    /// <summary>Hooks the dialogs up.</summary>
    /// <remarks>
    /// <para>Purpose: A picked file goes to the worker, and a confirmed dialog goes to the owner.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Both dialogs are children.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _files.AddFilter("*.db, *.sqlite, *.agentwars, *.agentwarsmatch", "Saved match");
        _files.AddFilter("*", "Any file");
        _files.FileSelected += Read;
        _dialog.Confirmed += choices =>
        {
            if (_file is { } file && _header is { } header)
            {
                Opened?.Invoke(file, LoadHandoverModel.Resolve(header, choices));
            }
        };
        AddChild(_files);
    }

    /// <summary>Opens the system's file dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the load.</para>
    /// <para>When to use: When Load saved match is pressed.</para>
    /// <para>Expected outcome: The dialog shows, unless a file is being read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Pick()
    {
        if (_reading is null)
        {
            _files.PopupCenteredRatio(0.6f);
        }
    }

    /// <summary>Starts reading the header of the picked file on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Reading a file can take a moment, and it is never done on the main thread.</para>
    /// <para>When to use: When the file dialog returns a file.</para>
    /// <para>Expected outcome: The result shows in the dialog when the read is done.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The file.</param>
    public void Read(string file)
    {
        _file = file;
        _header = null;
        _reading = Task.Run(() => MatchFileInspector.Inspect(file));
    }

    /// <summary>Shows the result of the read when it is done.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog is only touched on the main thread.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The rows, or the refusal's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_reading is not { IsCompleted: true } done)
        {
            return;
        }

        _reading = null;
        if (done.IsCompletedSuccessfully)
        {
            _header = done.Result;
            ShowHeader(done.Result);
            return;
        }

        Exception problem = done.Exception?.GetBaseException() ?? new InvalidOperationException();
        GameLog.Info("A saved match could not be read ({0})", problem.GetType().Name);
        _dialog.ShowProblem(MatchFileMessages.For(problem is MatchStorageException { Problem: { } known } ? known : MatchFileProblem.Damaged));
    }

    /// <summary>Shows the dialog for a header that was read.</summary>
    /// <remarks>
    /// <para>Purpose: A finished match or a map that is not installed is refused with a sentence.</para>
    /// <para>When to use: When the read succeeded, and by the launch option that skips the picker.</para>
    /// <para>Expected outcome: The rows, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="header">The header.</param>
    private void ShowHeader(MatchFileHeader header)
    {
        MapSummary? map = _maps().FirstOrDefault(candidate => string.Equals(candidate.Id, header.MapId, StringComparison.Ordinal));
        if (map is null)
        {
            _dialog.ShowProblem(MatchFileMessages.For(MatchFileProblem.UnknownMap));
            return;
        }

        if (header.IsFinished)
        {
            _dialog.ShowProblem(AgentWars.Host.Lobby.LobbyRefusedException.FinishedMatch);
            return;
        }

        ImmutableArray<LoadDialogRow> rows = LoadHandoverModel.Rows(header);
        ImmutableArray<bool> wasHuman = [.. rows.Select(row => header.Seats.First(seat => seat.Id.Number == row.Seat).Kind == SeatKind.Human)];
        _dialog.ShowRows(LoadHandoverModel.Subtitle(header, map.DisplayName), rows, wasHuman);
    }
}
