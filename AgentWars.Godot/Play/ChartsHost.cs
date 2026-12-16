using AgentWars.Godot.Charts;
using AgentWars.Presentation.Charts;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Opens, refreshes and closes the charts dialog of a match.</summary>
/// <remarks>
/// <para>Purpose: Owns the dialog and answers the C key and the Charts entry of the game menu. While the dialog is open it stays in front, so it takes Escape, C and every other key before anything else, and it closes when a dialog that needs a choice appears. It redraws at most once a frame, and only after the statistics or the view changed.</para>
/// <para>When to use: One for each match, added to the match's chrome. The dialog sits in the interface root, above the new-game screen, so C also works over a running or finished match.</para>
/// <para>Expected outcome: The dialog shows the snapshot from <c>snapshot</c> and follows later changes. It is freed with the host.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChartsHost : Node
{
    /// <summary>The dialog that this host opens.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog itself lives in the interface root, above the new-game screen.</para>
    /// <para>When to use: Opened, refreshed and closed only through this host.</para>
    /// <para>Expected outcome: One dialog for the life of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ChartsDialog _dialog = new();

    /// <summary>Builds the snapshot the dialog shows.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the match's records when the dialog opens or redraws.</para>
    /// <para>When to use: Called on open and on a redraw.</para>
    /// <para>Expected outcome: A snapshot, or null when it cannot be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Func<ChartsSnapshot?> _snapshot;

    /// <summary>Tells whether a dialog that needs a choice is open.</summary>
    /// <remarks>
    /// <para>Purpose: The charts do not open over such a dialog, and close when one appears.</para>
    /// <para>When to use: Read on open and each frame while open.</para>
    /// <para>Expected outcome: True while such a dialog shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Func<bool> _blocked;

    /// <summary>Gives the seat that looks at the charts.</summary>
    /// <remarks>
    /// <para>Purpose: Headings name the viewer's own side.</para>
    /// <para>When to use: Read on open and on a redraw.</para>
    /// <para>Expected outcome: The seat, or null for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Func<AgentWars.Core.Seats.SeatId?> _viewer;

    /// <summary>Whether the records changed since the last redraw.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the redraws to one a frame.</para>
    /// <para>When to use: Set by <see cref="MarkChanged"/>, cleared by the next frame.</para>
    /// <para>Expected outcome: True until the next frame redraws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _dirty;

    /// <summary>Tells whether the game menu is open.</summary>
    /// <remarks>
    /// <para>Purpose: The C key does nothing while the menu is open, as in the reference. The menu's own Charts entry still works.</para>
    /// <para>When to use: Set once by the game menu host.</para>
    /// <para>Expected outcome: Null counts as closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? MenuOpen { get; set; }

    /// <summary>Tells whether the game menu's confirm question is open.</summary>
    /// <remarks>
    /// <para>Purpose: A confirm question needs a choice, so the charts do not open over it.</para>
    /// <para>When to use: Set once by the game menu host.</para>
    /// <para>Expected outcome: Null counts as closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? ConfirmOpen { get; set; }

    /// <summary>Builds the host and adds the dialog to the interface root.</summary>
    /// <remarks>
    /// <para>Purpose: Wires the data and the blocking rule.</para>
    /// <para>When to use: When the match screen is built.</para>
    /// <para>Expected outcome: A closed dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="interfaceRoot">The root the dialog is added to.</param>
    /// <param name="snapshot">Builds the snapshot from the match's records, or gives null when it cannot be read.</param>
    /// <param name="blocked">Tells whether a dialog that needs a choice is open.</param>
    /// <param name="viewer">The seat that looks, or null for an observer.</param>
    public ChartsHost(Control interfaceRoot, Func<ChartsSnapshot?> snapshot, Func<bool> blocked, Func<AgentWars.Core.Seats.SeatId?> viewer)
    {
        _viewer = viewer;
        Name = "ChartsHost";
        _snapshot = snapshot;
        _blocked = blocked;
        interfaceRoot.AddChild(_dialog);
    }

    /// <summary>Whether the dialog is open.</summary>
    /// <remarks>
    /// <para>Purpose: The game menu checks its entry, and the camera stops acting on keys.</para>
    /// <para>When to use: When the menu opens and each frame.</para>
    /// <para>Expected outcome: True while the dialog shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => _dialog.IsOpen;

    /// <summary>Whether the charts may open now.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the menu entry and the C key with the shared rule.</para>
    /// <para>When to use: When the menu opens and when C is pressed.</para>
    /// <para>Expected outcome: True with no dialog that needs a choice open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool MayOpen => ChartsOpening.MayOpen(true, _blocked() || ConfirmOpen?.Invoke() == true);

    /// <summary>Opens the dialog, or closes it when it is open.</summary>
    /// <remarks>
    /// <para>Purpose: The C key and the menu entry both toggle.</para>
    /// <para>When to use: When either asks.</para>
    /// <para>Expected outcome: Opens only when <see cref="MayOpen"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Toggle()
    {
        if (_dialog.IsOpen)
        {
            _dialog.Close();
        }
        else if (MayOpen)
        {
            _dialog.Viewer = _viewer();
            _dialog.Open(_snapshot());
        }
    }

    /// <summary>Marks the data as changed.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog redraws on the next frame, once, however many updates came.</para>
    /// <para>When to use: When statistics or relations arrive, or a view shows.</para>
    /// <para>Expected outcome: A refresh on the next frame while the dialog is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void MarkChanged() => _dirty = true;

    /// <summary>Refreshes the open dialog once.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the pending change.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Nothing happens with the dialog closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_dialog.IsOpen && _blocked())
        {
            _dialog.Close();
        }

        if (_dialog.IsOpen && _dialog.GetIndex() < _dialog.GetParent().GetChildCount() - 1)
        {
            _dialog.MoveToFront();
        }

        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        if (_dialog.IsOpen)
        {
            _dialog.Viewer = _viewer();
            _dialog.Refresh(_snapshot());
        }
    }

    /// <summary>Opens the dialog on the C key.</summary>
    /// <remarks>
    /// <para>Purpose: C opens the charts unless text is being typed, the game menu is open or a dialog that needs a choice shows. A held key's repeats are ignored, and so is C with any modifier, Shift included. While the dialog is open, the dialog takes the keys itself and closes on C with Shift too, as the reference's key handler does.</para>
    /// <para>When to use: Called by the engine for each input event.</para>
    /// <para>Expected outcome: A handled C does not reach the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (_dialog.IsOpen || @event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.C, ShiftPressed: false, CtrlPressed: false, AltPressed: false, MetaPressed: false })
        {
            return;
        }

        if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit || MenuOpen?.Invoke() == true)
        {
            return;
        }

        Toggle();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Frees the dialog with the host.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog lives in the interface root, which outlives the match.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The dialog is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        if (IsInstanceValid(_dialog))
        {
            _dialog.QueueFree();
        }
    }
}
