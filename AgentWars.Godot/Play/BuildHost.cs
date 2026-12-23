using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Runs the build markers and the build popup.</summary>
/// <remarks>
/// <para>Purpose: Keeps the markers current for the view, the selection and the zoom, applies the click rules of <see cref="BuildSelection"/>, opens a <see cref="BuildPopup"/> in the popup layer, and sends each change to the host at once. A new view redraws an open popup in place, and closes it when the seat no longer has the hex or can no longer play.</para>
/// <para>When to use: The chrome builds one beside its callout host and tells it of each view.</para>
/// <para>Expected outcome: A click on a marker opens the hex's queue. While playback runs, clicks and edits are ignored, and an open popup stays as it is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BuildHost
{
    /// <summary>The layer that holds the open popup.</summary>
    private readonly PopupLayer _popups;

    /// <summary>The marker buttons.</summary>
    private readonly BuildMarkerLayer _markers;

    /// <summary>The click rules.</summary>
    private readonly BuildSelection _selection = new();

    /// <summary>What hiring adds: the hire hexes, the perspective and the tab.</summary>
    private readonly HirePopups _hires = new();

    /// <summary>Whether the playback of a turn is running.</summary>
    private readonly Func<bool> _playing;

    /// <summary>Whether dice chips are on show.</summary>
    private readonly Func<bool> _chipsShowing;

    /// <summary>The view of the seat's map, with its planned state.</summary>
    private HexTooltipContext? _context;

    /// <summary>The map.</summary>
    private GameMap? _map;

    /// <summary>The view.</summary>
    private MatchView? _view;

    /// <summary>The board.</summary>
    private MapBoard? _board;

    /// <summary>Where the camera is, as a distance and the distance of the opening view.</summary>
    private Func<(double Distance, double Opening)>? _camera;

    /// <summary>The hex that the open popup shows.</summary>
    private HexCell? _shown;

    /// <summary>Where the popup was opened on the screen.</summary>
    private Vector2 _at;

    /// <summary>The template queue of the multi-hex popup.</summary>
    private ImmutableArray<QueueEntry> _template = [];

    /// <summary>Whether the open popup is the multi-hex popup.</summary>
    private bool _many;

    /// <summary>Whether this host is replacing its own popup, so a close it causes is not a close by the player.</summary>
    private bool _replacing;

    /// <summary>Holds the step whose popup opens once the camera glide ends.</summary>
    /// <remarks>
    /// <para>Purpose: A popup opened from the Build tab must open where its hex ends, after the camera glide.</para>
    /// <para>When to use: Begun by a listed open, followed on each view, polled each frame and dropped by any other press or close.</para>
    /// <para>Expected outcome: A wait whose least time is the glide's length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ListedPopupWait _wait = new(CameraGlide.FitSeconds);

    /// <summary>The last state of the markers' visibility.</summary>
    private bool _hidden = true;

    /// <summary>Makes the host.</summary>
    /// <remarks>
    /// <para>Purpose: Connects the marker layer, the popup layer and the playback state.</para>
    /// <para>When to use: Once, when the chrome is built.</para>
    /// <para>Expected outcome: Presses on markers reach <see cref="Press"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popups">The popup layer.</param>
    /// <param name="markers">The marker layer.</param>
    /// <param name="playing">Whether playback runs.</param>
    /// <param name="chipsShowing">Whether dice chips show.</param>
    public BuildHost(PopupLayer popups, BuildMarkerLayer markers, Func<bool> playing, Func<bool> chipsShowing)
    {
        _popups = popups;
        _markers = markers;
        _playing = playing;
        _chipsShowing = chipsShowing;
        _markers.Pressed += Press;
        _popups.KeepsOpenAt = _markers.HoldsPoint;
        _popups.Closed += OnClosed;
    }

    /// <summary>Raised when a change is made in the popup.</summary>
    /// <remarks>
    /// <para>Purpose: The host applies the edit at once.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the edit and the turn it was made on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatEdit, int>? EditChosen;

    /// <summary>Tells the host where the camera is and where hexes are on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Markers show from a zoom, and follow their hexes.</para>
    /// <para>When to use: Once, after the map is built.</para>
    /// <para>Expected outcome: The markers can be placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screenOf">Where a hex is on the screen.</param>
    /// <param name="camera">The camera's distance and the opening distance.</param>
    /// <param name="reserve">Takes the markers' screen boxes, which place names keep clear of, or null.</param>
    public void Attach(Func<HexCell, Vector2?> screenOf, Func<(double Distance, double Opening)> camera, Action<IReadOnlyList<AgentWars.Presentation.Names.PlaceNameBox>>? reserve = null)
    {
        _markers.ScreenOf = screenOf;
        _markers.BoxesChanged += reserve;
        _camera = camera;
    }

    /// <summary>Takes a new view.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the seat's context, drops hexes the seat lost, keeps a listed popup waiting for the hexes left, and draws an open popup again.</para>
    /// <para>When to use: Each time a view is shown.</para>
    /// <para>Expected outcome: The markers and the popup match the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="board">The board read from the view.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    public void Use(GameMap map, MatchView view, MapBoard board, SeatId? viewer)
    {
        _map = map;
        _view = view;
        _board = board;
        _context = new HexTooltipContext(map, PlanningState.From(map, view), viewer, HexCodes.For(map));
        _hires.Use(map, _context.State, viewer);
        BuildStep? pruned = _selection.Prune(cell => BuildMarkers.IsBuildHex(_context, cell) || _hires.Hexes.Contains(cell));
        if (pruned is { Kind: BuildStepKind.OneHex or BuildStepKind.Close })
        {
            _template = [];
        }

        if (_wait.Follow(pruned, view.Phase == MatchPhase.Planning, _selection.Choose))
        {
            pruned = null;
        }

        if (pruned is { Kind: BuildStepKind.Close } || (view.Phase != MatchPhase.Planning && _shown is not null && !_playing()))
        {
            CloseOwn();
        }
        else if (pruned?.Anchor is { } anchor)
        {
            Show(pruned, _at);
        }
        else if (_shown is { } shown)
        {
            if (_many)
            {
                ShowMany(shown, _at);
            }
            else
            {
                ShowOne(shown, _at);
            }
        }

        Refresh(true);
    }

    /// <summary>Follows the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Shows or hides the markers as the zoom changes and as dice chips come and go, and opens a listed popup once the camera has glided to its hex.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The markers are current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The frame's time in seconds.</param>
    public void Tick(double delta)
    {
        OpenWhenSettled(delta);
        Refresh(false);
    }

    /// <summary>The hexes where the seat can hire.</summary>
    /// <remarks>
    /// <para>Purpose: The Build tab lists them under its Hire filter.</para>
    /// <para>When to use: When the tab's model is made.</para>
    /// <para>Expected outcome: The set that the Hire markers use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> HireHexes => _hires.Hexes;

    /// <summary>Opens the popup of some hexes once the camera has glided there.</summary>
    /// <remarks>
    /// <para>Purpose: The Build tab sends the camera to a hex and wants its popup there. One hex opens the build popup or, for a hire-only hex, the hire popup, and several open the multi-hex popup seeded from the first.</para>
    /// <para>When to use: After the tab starts the camera glide.</para>
    /// <para>Expected outcome: The hexes are selected at once, and the popup opens when the hex's screen point is still. Nothing happens without a view or during playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes, in the order to keep.</param>
    public void OpenListed(ImmutableArray<HexCell> hexes)
    {
        if (_view is null || _playing())
        {
            return;
        }

        CloseOwn();
        BuildStep step = _selection.Choose(hexes);
        Refresh(true);
        if (step.Kind != BuildStepKind.Close)
        {
            _wait.Begin(step);
        }
    }

    /// <summary>Opens the waiting popup when the glide is over.</summary>
    /// <remarks>
    /// <para>Purpose: The popup layer places a popup at a fixed point, so the popup waits for the glide's length and for the hex to stand still.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The popup opens at the hex's point and the wait ends. Playback, no waiting step or a missing anchor drops the wait.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The frame's time in seconds.</param>
    private void OpenWhenSettled(double delta)
    {
        if (_wait.Waiting is not { Anchor: { } anchor } || _playing())
        {
            _wait.Drop();
            return;
        }

        Vector2? at = _markers.ScreenOf?.Invoke(anchor);
        if (_wait.Poll(at is { } point ? (point.X, point.Y) : null, delta) is not { } step || at is not { } where)
        {
            return;
        }

        _at = where;
        SeedTemplate(step);
        Show(step, _at);
        Refresh(true);
    }

    /// <summary>Closes the popup when it is the build popup.</summary>
    /// <remarks>
    /// <para>Purpose: Other popups and the end of planning close it.</para>
    /// <para>When to use: When something else takes the popup layer.</para>
    /// <para>Expected outcome: The popup is closed and nothing is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => _shown is not null;

    /// <summary>Handles a press on a marker.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the click rules of <see cref="BuildSelection"/>, including Shift for several hexes.</para>
    /// <para>When to use: When a marker is pressed.</para>
    /// <para>Expected outcome: The popup opens, moves or closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The marker's hex.</param>
    /// <param name="shift">Whether Shift was held.</param>
    private void Press(HexCell cell, bool shift)
    {
        if (_context is null || _playing())
        {
            return;
        }

        _wait.Drop();
        BuildStep step = _selection.Click(cell, shift, _shown is not null, hex => BuildMarkers.IsBuildHex(_context, hex));
        if (step.Kind == BuildStepKind.Close)
        {
            _template = [];
            CloseOwn();
            return;
        }

        _at = step.Anchor is { } anchor ? _markers.ScreenOf?.Invoke(anchor) ?? _at : _at;
        SeedTemplate(step);
        Show(step, _at);
        Refresh(true);
    }

    /// <summary>Sets the template for a step and writes it onto the hexes that need it.</summary>
    /// <remarks>
    /// <para>Purpose: A second hex seeds the template from the first hex's queue and writes it onto both. A later hex gets the template. A single hex has none.</para>
    /// <para>When to use: After a click on a marker.</para>
    /// <para>Expected outcome: The template is current and its edits are on their way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    private void SeedTemplate(BuildStep step)
    {
        if (step.Kind == BuildStepKind.OneHex)
        {
            _template = [];
            return;
        }

        if (_context is null || _map is null || _view is null)
        {
            return;
        }

        if (step.Seed is { } seed && BuildPopupModel.Create(_map, _context.State, _context.Viewer, seed, null, null) is { } seedModel)
        {
            _template = MultiBuildChange.Seed(seedModel);
            SendAll(MultiBuildChange.Apply(step.Hexes, _template));
        }
        else if (step.Joined is { } joined)
        {
            SendAll(MultiBuildChange.Apply([joined], _template));
        }
    }

    /// <summary>Shows the popup that a step names.</summary>
    /// <remarks>
    /// <para>Purpose: One hex uses the single popup and several use the multi-hex popup.</para>
    /// <para>When to use: After a click and after a hex is lost.</para>
    /// <para>Expected outcome: The popup is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="at">Where to open it.</param>
    private void Show(BuildStep step, Vector2 at)
    {
        if (step.Anchor is not { } anchor)
        {
            return;
        }

        if (step.Kind == BuildStepKind.ManyHexes)
        {
            ShowMany(anchor, at);
        }
        else
        {
            ShowOne(anchor, at);
        }
    }

    /// <summary>Opens or redraws the multi-hex popup.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the model of the template and the selected hexes.</para>
    /// <para>When to use: When a second hex joins, after a template change and when a view arrives.</para>
    /// <para>Expected outcome: The popup shows the template, or closes when the seat cannot build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The hex that the popup is anchored on.</param>
    /// <param name="at">Where to open it.</param>
    private void ShowMany(HexCell anchor, Vector2 at)
    {
        if (_map is null || _context is null || _view is null)
        {
            return;
        }

        MultiBuildModel? model = MultiBuildModel.Create(_map, _context.State, _context.Viewer, _selection.Hexes, _template, _context.Codes);
        if (model is null)
        {
            CloseOwn();
            return;
        }

        var popup = new MultiBuildPopup(model);
        int turn = _view.TurnNumber;
        popup.CloseRequested += CloseOwn;
        popup.AddPressed += () => Change(MultiBuildChange.Add(model), turn);
        popup.ItemChosen += (row, item) => Change(MultiBuildChange.SetItem(model, row, item), turn);
        popup.CountEntered += (row, text) => Change(MultiBuildChange.SetCount(model, row, text), turn);
        popup.RemovePressed += row => Change(MultiBuildChange.Remove(model, row), turn);
        popup.KeepChanged += on => SendAll(MultiBuildChange.Keep(model, on));
        _replacing = true;
        _popups.Open(popup, at, false);
        _replacing = false;
        _shown = anchor;
        _many = true;
    }

    /// <summary>Takes a new template and writes it onto every selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: The popup draws the template at once, and the host answers each hex's edit on its own.</para>
    /// <para>When to use: When a control of the multi-hex popup changes.</para>
    /// <para>Expected outcome: The template is replaced, and one edit for each hex is on its way. Playback ignores the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="template">The new template, or null for no change.</param>
    /// <param name="turn">The turn of the view.</param>
    private void Change(ImmutableArray<QueueEntry>? template, int turn)
    {
        if (template is not { } changed || _playing() || _shown is not { } anchor)
        {
            return;
        }

        _template = changed;
        ShowMany(anchor, _at);
        foreach (SeatEdit edit in MultiBuildChange.Apply(_selection.Hexes, changed))
        {
            EditChosen?.Invoke(edit, turn);
        }
    }

    /// <summary>Sends several edits.</summary>
    /// <remarks>
    /// <para>Purpose: A template or a Keep building change is one edit for each hex.</para>
    /// <para>When to use: After a step that seeds a template and for Keep building.</para>
    /// <para>Expected outcome: Each edit is raised with the turn of the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edits">The edits.</param>
    private void SendAll(ImmutableArray<SeatEdit> edits)
    {
        if (_view is null || _playing())
        {
            return;
        }

        foreach (SeatEdit edit in edits)
        {
            EditChosen?.Invoke(edit, _view.TurnNumber);
        }
    }

    /// <summary>Opens or redraws the single-hex popup.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the model of the hex and shows it in the popup layer.</para>
    /// <para>When to use: When a marker opens it and when a new view arrives.</para>
    /// <para>Expected outcome: The popup shows the hex, or closes when the seat cannot build there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="at">Where to open it.</param>
    private void ShowOne(HexCell cell, Vector2 at)
    {
        if (_map is null || _context is null || _view is null)
        {
            return;
        }

        string? naming = AgentWars.Presentation.Panels.SelectionPlace.Name(_context, cell);
        string? code = _context.Codes.GetValueOrDefault(cell);
        int turn = _view.TurnNumber;
        HirePanelModel? hire = _hires.Panel(cell, code, naming);
        if (!BuildMarkers.IsBuildHex(_context, cell))
        {
            _replacing = true;
            _popups.Open(HirePopups.Alone(hire, CloseOwn, edit => Send(edit, turn)), at, false);
            _replacing = false;
            _shown = cell;
            _many = false;
            return;
        }

        BuildPopupModel? model = BuildPopupModel.Create(_map, _context.State, _context.Viewer, cell, code, naming);
        if (model is null)
        {
            CloseOwn();
            return;
        }

        bool tabs = hire is { Available: true };
        var popup = new BuildPopup(model, tabs ? hire : null, tabs ? _hires.Tabs.For(cell) : BuildPopupTab.Build);
        popup.HireEdit += edit => Send(edit, turn);
        popup.TabChosen += tab =>
        {
            _hires.Tabs.Remember(cell, tab);
            ShowOne(cell, _at);
        };
        popup.CloseRequested += CloseOwn;
        popup.AddPressed += () => Send(BuildQueueChange.Add(model), turn);
        popup.ItemChosen += (row, item) => Send(BuildQueueChange.SetItem(model, row, item), turn);
        popup.CountEntered += (row, text) => Send(BuildQueueChange.SetCount(model, row, text), turn);
        popup.RemovePressed += row => Send(BuildQueueChange.Remove(model, row), turn);
        popup.KeepChanged += on => Send(BuildQueueChange.Keep(model, on), turn);
        _replacing = true;
        _popups.Open(popup, at, false);
        _replacing = false;
        _shown = cell;
        _many = false;
    }

    /// <summary>Sends an edit to the host.</summary>
    /// <remarks>
    /// <para>Purpose: A change applies at once, outside the drafts. Playback ignores it.</para>
    /// <para>When to use: By the popup's events.</para>
    /// <para>Expected outcome: The edit is raised, or nothing when there is no change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit, or null for no change.</param>
    /// <param name="turn">The turn of the view.</param>
    private void Send(SeatEdit? edit, int turn)
    {
        if (edit is null || _playing())
        {
            return;
        }

        EditChosen?.Invoke(edit, turn);
    }

    /// <summary>Closes the popup and clears the selection.</summary>
    /// <remarks>
    /// <para>Purpose: The one way that the host closes its own popup.</para>
    /// <para>When to use: On the close control, a second press on the marker, and a lost hex.</para>
    /// <para>Expected outcome: The popup layer is empty and the markers show no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void CloseOwn()
    {
        _wait.Drop();
        _selection.Clear();
        _template = [];
        _many = false;
        if (_shown is not null)
        {
            _shown = null;
            _popups.Close();
        }

        Refresh(true);
    }

    /// <summary>Notes that the popup layer closed.</summary>
    /// <remarks>
    /// <para>Purpose: Escape, a press outside and another popup all close the build popup, which clears the selection.</para>
    /// <para>When to use: When the popup layer raises its closed event.</para>
    /// <para>Expected outcome: Nothing is selected when the close was not this host's own replacement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnClosed()
    {
        if (_replacing || _shown is null)
        {
            return;
        }

        _shown = null;
        _many = false;
        _template = [];
        _wait.Drop();
        _selection.Clear();
        Refresh(true);
    }

    /// <summary>Sets the markers from the state.</summary>
    /// <remarks>
    /// <para>Purpose: Markers show from the zoom, never while chips show, and carry the selection.</para>
    /// <para>When to use: By every method that changes what shows.</para>
    /// <para>Expected outcome: The marker layer and the label cover are current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="force">Whether to set them even when the visibility did not change.</param>
    private void Refresh(bool force)
    {
        if (_context is null || _board is null || _camera is null)
        {
            return;
        }

        (double distance, double opening) = _camera();
        bool hidden = !BuildMarkers.ZoomShown(distance, opening) || _chipsShowing();
        if (!force && hidden == _hidden)
        {
            return;
        }

        _hidden = hidden;
        ImmutableArray<BuildMarker> markers = BuildMarkers.Of(_context, _board, _selection.Hexes.ToHashSet(), hidden, _hires.Hexes);
        _markers.SetMarkers(markers);
        Covered = new HashSet<HexCell>(markers.Select(marker => marker.Cell));
    }

    /// <summary>The hexes whose production text a marker replaces.</summary>
    /// <remarks>
    /// <para>Purpose: The map hides the text under a marker.</para>
    /// <para>When to use: By the chrome after each refresh.</para>
    /// <para>Expected outcome: The hexes of the shown markers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> Covered { get; private set; } = new HashSet<HexCell>();
}
