using AgentWars.Godot.Charts;
using AgentWars.Presentation.Charts;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Opens, refreshes and closes the charts dialog of a match.</summary>
/// <remarks>
/// <para>Purpose: Owns the dialog, answers the C key and the Charts entry of the game menu, and keeps the dialog's Escape order: while it is open it takes Escape and C, and no other key reaches the map. It redraws at most once a frame, and only after the statistics or the view changed.</para>
/// <para>When to use: One for each match, added to the match's chrome. The dialog sits in the interface root, above the new-game screen, so C also works over a running or finished match.</para>
/// <para>Expected outcome: The dialog shows the snapshot from <c>snapshot</c> and follows later changes. It is freed with the host.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChartsHost : Node
{
    private readonly ChartsDialog _dialog = new();

    private readonly Func<ChartsSnapshot?> _snapshot;

    private readonly Func<bool> _blocked;

    private readonly Func<AgentWars.Core.Seats.SeatId?> _viewer;

    private bool _dirty;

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
    public bool MayOpen => ChartsOpening.MayOpen(true, _blocked());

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

    /// <summary>Takes the C key and, while open, every key.</summary>
    /// <remarks>
    /// <para>Purpose: C toggles unless text is being typed, Escape closes, and no other key acts on the map while the dialog is open.</para>
    /// <para>When to use: Called by the engine for each input event.</para>
    /// <para>Expected outcome: Handled events do not reach the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        Control? focus = GetViewport().GuiGetFocusOwner();
        bool typing = focus is LineEdit or TextEdit;
        bool plainC = key is { Keycode: Key.C, CtrlPressed: false, AltPressed: false, MetaPressed: false };
        if (_dialog.IsOpen)
        {
            if (key.Keycode == Key.Escape || (plainC && !typing))
            {
                _dialog.Close();
            }

            if (key.Keycode != Key.Tab)
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (plainC && !typing && !key.ShiftPressed)
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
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
