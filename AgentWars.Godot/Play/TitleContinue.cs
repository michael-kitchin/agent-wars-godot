using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Storage;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Finds the saved match that Continue opens and opens it, and opens the Load panel from the title screen.</summary>
/// <remarks>
/// <para>Purpose: The title screen offers Continue when an unfinished saved match exists. The folder is read on a worker each time the screen shows, and the screen never waits for it.</para>
/// <para>When to use: One for the client, added to its tree after the title screen and the Load game flow exist.</para>
/// <para>Expected outcome: Continue appears as the first button when a file is found. Choosing it opens the file through the Load game flow without the panel, and a problem shows on the loading screen with Back, which leads to the title.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class TitleContinue : Node
{
    /// <summary>How many of the newest files Continue looks at.</summary>
    private const int ScanLimit = 40;

    /// <summary>The title screen.</summary>
    private readonly TitleScreen _title;

    /// <summary>The loading screen, which shows a problem.</summary>
    private readonly LoadingScreen _loading;

    /// <summary>The Load game flow.</summary>
    private readonly LoadGameFlow _flow;

    /// <summary>Gives the matches folder.</summary>
    private readonly Func<string> _matches;

    /// <summary>Gives the installed maps.</summary>
    private readonly Func<ImmutableArray<MapSummary>> _maps;

    /// <summary>The read that is running, or null.</summary>
    private Task<SavedMatchFile?>? _reading;

    /// <summary>The file that Continue opens, or null.</summary>
    private string? _file;

    /// <summary>The file and turn that the buttons show, so that nothing is rebuilt when they have not changed.</summary>
    private string? _shown;

    /// <summary>Whether a read waits for its turn: for the matches that are still closing, or for the read that runs.</summary>
    private bool _afterClosings;

    /// <summary>Sets Continue up.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the screens and what the read needs.</para>
    /// <para>When to use: When the client's screens exist.</para>
    /// <para>Expected outcome: A node to add to the tree. It reads when the title shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title screen.</param>
    /// <param name="loading">The loading screen.</param>
    /// <param name="flow">The Load game flow.</param>
    /// <param name="folders">Gives the matches folder and the installed maps.</param>
    public TitleContinue(TitleScreen title, LoadingScreen loading, LoadGameFlow flow, (Func<string> Matches, Func<ImmutableArray<MapSummary>> Maps) folders)
    {
        _title = title;
        _loading = loading;
        _flow = flow;
        _matches = folders.Matches;
        _maps = folders.Maps;
        Name = "TitleContinue";
        _title.VisibilityChanged += () =>
        {
            if (_title.IsVisibleInTree())
            {
                Refresh();
            }
        };
        _flow.LoadChosen += (_, _) =>
        {
            FromTitle = _title.Visible;
            _title.Visible = false;
        };
        _flow.Refused += sentence =>
        {
            FromTitle = true;
            _title.Visible = false;
            _loading.Visible = true;
            _loading.Begin("the saved game", AgentWars.Presentation.Progress.LoadKind.SavedGame);
            _loading.Fail(sentence);
        };
    }

    /// <summary>Gets whether the load in progress began on the title screen, so that Back returns there.</summary>
    public bool FromTitle { get; private set; }

    /// <summary>Reads the folder when the node enters the tree, if the title is showing.</summary>
    /// <remarks>
    /// <para>Purpose: The title shows at launch before this node exists.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A read starts when the title is visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        if (_title.IsVisibleInTree())
        {
            Refresh();
        }
    }

    /// <summary>Reads the folder again once the installed maps are known.</summary>
    /// <remarks>
    /// <para>Purpose: The title shows before the maps have been read, and a match on a map that is not known to be installed is passed over, so
    /// the first read finds nothing.</para>
    /// <para>When to use: When the read of the installed maps has ended.</para>
    /// <para>Expected outcome: Another read on the next frame at which no read runs and no match is closing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void MapsChanged() => _afterClosings = true;

    /// <summary>Gives the button that was pressed its meaning.</summary>
    /// <remarks>
    /// <para>Purpose: Continue opens the found file, and Load game opens the panel.</para>
    /// <para>When to use: When the title screen raises one of the two actions.</para>
    /// <para>Expected outcome: The title hides and the flow starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The action.</param>
    public void Choose(TitleAction action)
    {
        if (action == TitleAction.Continue && _file is { } file)
        {
            _flow.OpenFile(file);
        }
        else if (action == TitleAction.LoadGame)
        {
            _flow.Open();
        }
    }

    /// <summary>Says whether Back should return to the title, and forgets it.</summary>
    /// <remarks>
    /// <para>Purpose: A load that began on the title leads back to it when it is refused.</para>
    /// <para>When to use: When the loading screen's Back is pressed.</para>
    /// <para>Expected outcome: True once for each load that began on the title screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TakeOrigin()
    {
        bool from = FromTitle;
        FromTitle = false;
        return from;
    }

    /// <summary>Reads the folder on a worker.</summary>
    private void Refresh()
    {
        if (_reading is not null)
        {
            return;
        }

        if (MatchSession.Closings.Count > 0)
        {
            // A match that was just left still holds its file, which would read as in use and be passed over.
            _afterClosings = true;
            return;
        }

        string folder = _matches();
        HashSet<string> installed = [.. _maps().Select(map => map.Id)];
        _reading = Task.Run(() => SavedMatchFiles.NewestUnfinished(folder, ScanLimit, file => installed.Contains(file.Header.MapId)));
    }

    /// <summary>Shows Continue when the read has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the title's buttons with Continue first, or without it.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The buttons follow the newest unfinished file. A read that waited for the matches that were closing starts once they have closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_afterClosings && _reading is null && MatchSession.Closings.Count == 0)
        {
            _afterClosings = false;
            if (_title.IsVisibleInTree())
            {
                Refresh();
            }
        }

        if (_reading is not { IsCompleted: true } done)
        {
            return;
        }

        _reading = null;
        SavedMatchFile? found = done.IsCompletedSuccessfully ? done.Result : null;
        if (!done.IsCompletedSuccessfully)
        {
            GameLog.Info("The saved matches could not be read for Continue ({0})", TaskFaults.NameOf(done, "unknown"));
        }

        _file = found?.Path;
        string? key = found is null ? null : $"{found.Path}|{found.Header.TurnNumber}";
        if (string.Equals(_shown, key, StringComparison.Ordinal))
        {
            return;
        }

        _shown = key;

        ContinueEntry? entry = null;
        if (found is not null)
        {
            string name = _maps().FirstOrDefault(map => string.Equals(map.Id, found.Header.MapId, StringComparison.Ordinal))?.DisplayName ?? found.Header.MapId;
            entry = SavedMatchRows.ContinueOf(new SavedMatchFileInput(name, found.Header.TurnNumber, false, 0, 0, found.SavedAt));
        }

        _title.SetEntries(TitleModel.EntriesFor(entry, true, true, DateTimeOffset.Now));
    }
}
