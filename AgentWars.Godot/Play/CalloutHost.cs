using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Opens, refreshes and closes the stack callout over the map.</summary>
/// <remarks>
/// <para>Purpose: Builds the callout's model from the view and the selection, shows it in the popup layer, applies the presses in it to the selection, and builds it again when the selection or the board changes.</para>
/// <para>When to use: The match chrome adds one with its popup layer and tells it each view through <see cref="Use"/>.</para>
/// <para>Expected outcome: At most one callout is open, near the click that asked for it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CalloutHost
{
    /// <summary>The layer that popups open in.</summary>
    private readonly PopupLayer _popups;

    /// <summary>The pile that the open callout lists, or null.</summary>
    private UnitPile? _pile;

    /// <summary>Where the click that opened the callout was, and whether Shift opened it.</summary>
    private (Vector2 At, bool Shift) _opening;

    /// <summary>The map input that holds the selection.</summary>
    private PlayTheater? _input;

    /// <summary>The map of the match.</summary>
    private GameMap? _map;

    /// <summary>The view on screen.</summary>
    private MatchView? _view;

    /// <summary>The board on screen.</summary>
    private MapBoard? _board;

    /// <summary>The index of the flag picture.</summary>
    private UnitFlags? _atlas;

    /// <summary>The viewer, or null when every side is watched.</summary>
    private SeatId? _viewer;

    /// <summary>The tab that each hex's callout was last left on.</summary>
    private readonly StackCalloutTabMemory _tabs = new();

    /// <summary>The seat's planning state for the view on screen, built when the Transport tab first needs it.</summary>
    private MatchState? _planned;

    /// <summary>Raised when a cargo slot is changed in the Transport tab.</summary>
    /// <remarks>
    /// <para>Purpose: The host applies the edit at once, outside the drafts, and answers with a new view.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the edit and the turn it was made on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatEdit, int>? EditChosen;

    /// <summary>Builds the host for a popup layer.</summary>
    /// <remarks>
    /// <para>Purpose: Forgets the pile when the popup closes, whatever closed it.</para>
    /// <para>When to use: Once, with the match chrome.</para>
    /// <para>Expected outcome: A host with nothing open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popups">The popup layer.</param>
    public CalloutHost(PopupLayer popups)
    {
        _popups = popups;
        _popups.Closed += () => _pile = null;
    }

    /// <summary>Connects the host to the map's input.</summary>
    /// <remarks>
    /// <para>Purpose: The callout opens when a click asks for it, closes when one is cancelled, and follows every change of the selection.</para>
    /// <para>When to use: Once, after the map is built.</para>
    /// <para>Expected outcome: The host follows the input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The map input.</param>
    public void Attach(PlayTheater input)
    {
        _input = input;
        input.CalloutRequested += Open;
        input.CalloutCancelled += () => _popups.Close();
        input.Changed += Refresh;
        _popups.CancelScheduled = input.CancelScheduledCallout;
    }

    /// <summary>Takes the view that callouts are built from.</summary>
    /// <remarks>
    /// <para>Purpose: A callout lists the units that the view shows.</para>
    /// <para>When to use: With each view.</para>
    /// <para>Expected outcome: The next callout, and the next refresh, use these.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="board">The board.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="viewer">The viewer, or null.</param>
    public void Use(GameMap map, MatchView view, MapBoard board, UnitFlags atlas, SeatId? viewer)
    {
        _map = map;
        _view = view;
        _board = board;
        _atlas = atlas;
        _viewer = viewer;
        _planned = null;
        Refresh();
    }

    /// <summary>Opens the stack callout for a pile.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the model from the view and the selection, and shows the callout in the popup layer.</para>
    /// <para>When to use: When the map input asks for it after a single click.</para>
    /// <para>Expected outcome: The callout is open near the click.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pile">The pile that was clicked.</param>
    /// <param name="at">The window position of the click.</param>
    /// <param name="shift">Whether Shift was held.</param>
    private void Open(UnitPile pile, Vector2 at, bool shift)
    {
        _opening = (at, shift);
        Show(pile);
    }

    /// <summary>Builds the callout of a pile and opens it where the click was.</summary>
    /// <remarks>
    /// <para>Purpose: A press on a toggle that keeps the callout open builds it again with the new selection, in the same place.</para>
    /// <para>When to use: When the callout opens or its selection changed.</para>
    /// <para>Expected outcome: The callout shows the pile with the current selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pile">The pile.</param>
    private void Show(UnitPile pile)
    {
        if (_map is null || _view is null || _atlas is null || _input is null)
        {
            return;
        }

        BattleFace? face = _input.PopupBattle;
        StackCalloutModel model = face is null ? StackCalloutModel.Create(_map, _view, pile, _input.Selection, _viewer) : StackCalloutModel.Create(owner => SideNames.Of(_map, _view, owner), _view.Seats.Length >= 3, pile, _input.Selection, _viewer, _view.Settings);
        _planned ??= PlanningState.From(_map, _view);
        TransportTabModel? transport = face is null ? TransportTabModel.Create(_map, _planned, _viewer, pile.Cell) : TransportTabModel.ForBattle(face.Planning, pile.Cell);
        var callout = new StackCallout(model, face is null ? _atlas : _atlas.ForBattle(face.Planning), transport, _tabs.For(pile.Cell));
        callout.TabChosen += tab =>
        {
            _tabs.Remember(pile.Cell, tab);
            Show(pile);
        };
        callout.SlotChosen += (row, slot, unit) =>
        {
            if (_input.InBattle)
            {
                _input.ChooseSlot(row, slot, unit);
            }
            else if (face is null)
            {
                EditChosen?.Invoke(TransportTabModel.EditFor(row, slot, unit), _view.TurnNumber);
            }
        };
        callout.RowPressed += (row, shift) => Apply(model.PressToggle(row, shift));
        callout.AllPressed += shift => Apply(model.PressAll(shift));
        callout.RemoveAllPressed += () => Apply(model.PressRemoveAll());
        callout.CloseRequested += () => _popups.Close();
        _popups.Open(callout, _opening.At, _opening.Shift);
        _pile = pile;
    }

    /// <summary>Applies the result of a press in the callout.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the selection, and closes the callout when the model says so.</para>
    /// <para>When to use: On a press of a toggle or of the all control.</para>
    /// <para>Expected outcome: The selection is the model's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The new selection and whether the callout closes.</param>
    private void Apply((UnitSelection Selection, bool Closes) result)
    {
        _input?.Select(result.Selection);
        if (result.Closes)
        {
            _popups.Close();
        }
    }

    /// <summary>Rebuilds an open callout after the selection or the board changed.</summary>
    /// <remarks>
    /// <para>Purpose: The toggles must show the current selection.</para>
    /// <para>When to use: When the map input reports a change.</para>
    /// <para>Expected outcome: An open callout is built again, and one whose pile is gone closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Refresh()
    {
        if (_pile is not { } pile)
        {
            return;
        }

        if ((_input?.PopupBattle?.Board ?? _board)?.PileAt(pile.Cell) is not { } current)
        {
            _popups.Close();
            return;
        }

        Show(current);
    }
}
