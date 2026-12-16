using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Forces;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Runs the console's Forces tab and the N key.</summary>
/// <remarks>
/// <para>Purpose: Makes the tab's model from each view and the turn's drafts, keeps its filter, search, sort and folded groups, and carries out what a press decides: a row selects its unit like an Orders row and glides the camera to it, and Next idle unit, on the button and on the N key, selects the next idle unit.</para>
/// <para>When to use: The match screen adds one to its chrome and tells it of each view.</para>
/// <para>Expected outcome: The tab follows the view, the drafts and the selection. An observer gets no model, because the tab is off then. N works whichever tab is open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ForcesTabHost : Node
{
    /// <summary>The match screen.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the console with the tab and the turn's drafts.</para>
    /// <para>When to use: Read on every draw and each frame.</para>
    /// <para>Expected outcome: The match's one chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchChrome _chrome;

    /// <summary>The map.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the selection that rows change and the camera that glides to a unit.</para>
    /// <para>When to use: On every press and draw.</para>
    /// <para>Expected outcome: The match's one map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchMap _map;

    /// <summary>Whether a dialog, menu or window that takes the keys is open.</summary>
    /// <remarks>
    /// <para>Purpose: The N key must not act while the end dialogs, Settings, the charts or the game menu are open.</para>
    /// <para>When to use: Asked on each N press.</para>
    /// <para>Expected outcome: True while any of them is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Func<bool> _blocked;

    /// <summary>The tab's choices.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the filter, search, sort and folded groups for as long as the client runs.</para>
    /// <para>When to use: Replaced by each choice in the tab.</para>
    /// <para>Expected outcome: The state the tab is drawn with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ForcesTabState _state = ForcesTabState.Start;

    /// <summary>The model on show, or null before the first view and while observing.</summary>
    /// <remarks>
    /// <para>Purpose: What the tab draws and what Next idle unit walks.</para>
    /// <para>When to use: Made on each view and each change of the drafts.</para>
    /// <para>Expected outcome: The current model, or null when the tab is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ForcesTabModel? _model;

    /// <summary>The map and view of the last update, or null while observing.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the model be made again when the drafts change between views, and finds a unit's hex.</para>
    /// <para>When to use: Set on each view.</para>
    /// <para>Expected outcome: The pair, or null for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View)? _last;

    /// <summary>The drafts that the model was made from.</summary>
    /// <remarks>
    /// <para>Purpose: Tells when the drafts have changed, so the model is made again only then.</para>
    /// <para>When to use: Compared with the chrome's drafts each frame.</para>
    /// <para>Expected outcome: The drafts of the last rebuild.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OrderDrafts? _drafts;

    /// <summary>The flags of the map, loaded once.</summary>
    /// <remarks>
    /// <para>Purpose: Draws each row's origin flag.</para>
    /// <para>When to use: Loaded on the first view.</para>
    /// <para>Expected outcome: The map's flag index, or null before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private FlagAtlas? _atlas;

    /// <summary>Makes the host and listens to the tab and the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Connects the tab's events and the map's selection change.</para>
    /// <para>When to use: Once, when the match screen is built.</para>
    /// <para>Expected outcome: Presses reach this host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match screen.</param>
    /// <param name="map">The map.</param>
    /// <param name="blocked">Whether a dialog, menu or window that takes the keys is open.</param>
    public ForcesTabHost(MatchChrome chrome, MatchMap map, Func<bool> blocked)
    {
        _chrome = chrome;
        _map = map;
        _blocked = blocked;
        Name = "ForcesTabHost";
        Chrome.ForcesTab tab = chrome.Console.Forces;
        tab.RowPressed += OnRowPressed;
        tab.GroupToggled += type => Change(_state.Toggle(type));
        tab.FilterChosen += filter => Change(_state.Choose(filter));
        tab.SearchChanged += text => Change(_state.Searching(text));
        tab.SortChosen += sort => Change(_state.Sorting(sort));
        tab.NextIdlePressed += PickNextIdle;
        map.Input.Changed += Redraw;
    }

    /// <summary>Takes a new view.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the model from the view and the drafts.</para>
    /// <para>When to use: After the chrome has taken the view.</para>
    /// <para>Expected outcome: The tab shows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="player">The viewing seat, or null for an observer.</param>
    public void OnView(GameMap map, MatchView view, SeatId? player)
    {
        _last = player is null ? null : (map, view);
        _atlas ??= FlagAtlas.Load(map);
        Rebuild();
    }

    /// <summary>Follows the drafts.</summary>
    /// <remarks>
    /// <para>Purpose: A draft makes a unit not idle, so the model is made again when the drafts change.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The tab is current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_last is not null && !ReferenceEquals(_chrome.Drafts, _drafts))
        {
            Rebuild();
        }
    }

    /// <summary>Takes the N key.</summary>
    /// <remarks>
    /// <para>Purpose: N picks the next idle unit when the Forces tab is enabled, map input is on, no text is being typed, there are no modifiers, the key is not a repeat, and no dialog, menu or window is open.</para>
    /// <para>When to use: Called by the engine for an input event the interface did not use.</para>
    /// <para>Expected outcome: A handled N does not reach the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.N, ShiftPressed: false, CtrlPressed: false, AltPressed: false, MetaPressed: false })
        {
            return;
        }

        if (_model is null || !_map.Input.Enabled || _blocked() || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)
        {
            return;
        }

        PickNextIdle();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Frees the subscription with the host.</summary>
    /// <remarks>
    /// <para>Purpose: The event must not keep this host alive.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The host no longer hears the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => _map.Input.Changed -= Redraw;

    /// <summary>Makes the model again and draws it.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the last view and the present drafts.</para>
    /// <para>When to use: When a view arrives or the drafts change.</para>
    /// <para>Expected outcome: The model is current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Rebuild()
    {
        _drafts = _chrome.Drafts;
        _model = _last is { } last ? ForcesTabModel.Create(last.Map, last.View, _drafts) : null;
        Redraw();
    }

    /// <summary>Draws the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tab its model, choices and the map's selection.</para>
    /// <para>When to use: After any change.</para>
    /// <para>Expected outcome: The tab matches the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Redraw()
    {
        if (_model is not null && _atlas is not null)
        {
            _chrome.Console.ShowForces(_model, _state, _atlas, _map.Input.Selection);
        }
    }

    /// <summary>Takes a new choice and draws.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the state when a filter, search, sort or fold changes.</para>
    /// <para>When to use: By the tab's events.</para>
    /// <para>Expected outcome: The tab shows the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new state.</param>
    private void Change(ForcesTabState state)
    {
        _state = state;
        Redraw();
    }

    /// <summary>Carries out a press on a unit's row.</summary>
    /// <remarks>
    /// <para>Purpose: Selects the unit as an Orders row does, unless it is embarked, and glides the camera to its hex either way.</para>
    /// <para>When to use: When the tab raises a press.</para>
    /// <para>Expected outcome: The selection and the camera follow the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="shift">Whether Shift was held.</param>
    private void OnRowPressed(ForcesTabRow row, bool shift)
    {
        if (row.IsSelectable)
        {
            _map.Input.Select(_map.Input.Selection.PressRow(row.Unit, shift));
        }

        _map.FocusOn(row.Cell);
    }

    /// <summary>Selects the next idle unit and glides to it.</summary>
    /// <remarks>
    /// <para>Purpose: The button and the N key do the same.</para>
    /// <para>When to use: When either is used.</para>
    /// <para>Expected outcome: The unit becomes the whole selection. Nothing happens when no unit is idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void PickNextIdle()
    {
        if (_model is null || NextIdleUnit.After(_model.Idle, _map.Input.Selection) is not { } unit)
        {
            return;
        }

        _map.Input.Select(UnitSelection.Of([unit]));
        if (_last is { } last && last.View.Own.Units.FirstOrDefault(own => own.Id == unit) is { } found)
        {
            _map.FocusOn(found.Cell);
        }
    }
}
