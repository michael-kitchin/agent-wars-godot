using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The one layer that popups open in.</summary>
/// <remarks>
/// <para>Purpose: Holds the popup that is open, closes it when a press lands outside it or Escape is pressed, and closes one that Shift opened when Shift is released. A press on the spot of the click that opened it is left for the double-click. The press that closes a popup still goes on to whatever it hit.</para>
/// <para>When to use: The match chrome adds one above the panels and opens the stack callout in it.</para>
/// <para>Expected outcome: At most one popup is open. The layer takes no mouse input of its own.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class PopupLayer : Control
{
    /// <summary>How far a press may be from the opening click and still count as that spot, in pixels.</summary>
    private const float SpotPixels = 6f;

    /// <summary>The open popup, or null.</summary>
    private Control? _popup;

    /// <summary>Where the click that opened the popup was.</summary>
    private Vector2 _openedAt;

    /// <summary>Whether Shift was held when the popup opened.</summary>
    private bool _openedByShift;

    /// <summary>Raised when the open popup is closed by any means.</summary>
    /// <remarks>
    /// <para>Purpose: The owner forgets what it showed.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each popup that closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Closed;

    /// <summary>Asked on Escape for things that are scheduled but not open yet.</summary>
    /// <remarks>
    /// <para>Purpose: Escape also closes a stack callout that a click has scheduled.</para>
    /// <para>When to use: Set once by the owner.</para>
    /// <para>Expected outcome: Returns true when it cancelled something.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? CancelScheduled { get; set; }

    /// <summary>Tells whether a popup is open.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the owner know whether Escape would close something.</para>
    /// <para>When to use: Read at any time.</para>
    /// <para>Expected outcome: True while a popup is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => _popup is not null;

    /// <summary>Says whether a press at a point belongs to the popup's own opener, so it does not close the popup.</summary>
    /// <remarks>
    /// <para>Purpose: A press on a build marker must not close the build popup that it toggles, as the reference allows.</para>
    /// <para>When to use: Set it once when the popups are wired.</para>
    /// <para>Expected outcome: A press for which it answers true leaves the popup open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<Vector2, bool>? KeepsOpenAt { get; set; }

    /// <summary>Makes the layer ignore the mouse.</summary>
    /// <remarks>
    /// <para>Purpose: Only the popup itself takes clicks.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The layer fills its parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Opens a popup, closing the one that is open.</summary>
    /// <remarks>
    /// <para>Purpose: Places the popup as <see cref="AgentWars.Presentation.Panels.PopupPlacement"/> says and remembers where the click was.</para>
    /// <para>When to use: When a click asks for a popup.</para>
    /// <para>Expected outcome: The popup is a child of the layer, inside the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popup">The popup.</param>
    /// <param name="at">The window position of the click.</param>
    /// <param name="byShift">Whether Shift opened it.</param>
    public void Open(Control popup, Vector2 at, bool byShift)
    {
        Close();
        _popup = popup;
        _openedAt = at;
        _openedByShift = byShift;
        AddChild(popup);
        Place(popup);

        // Wrapped text measures taller before its first layout, and a control never shrinks by itself, so the popup
        // takes its fitted size again when its least size changes, with its border below as wide as at its sides,
        // and is placed again, so a popup that grew stays inside the window.
        popup.MinimumSizeChanged += () =>
        {
            if (GodotObject.IsInstanceValid(popup) && _popup == popup)
            {
                popup.ResetSize();
                Place(popup);
            }
        };
    }

    /// <summary>Places the open popup beside the spot where it was opened.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="AgentWars.Presentation.Panels.PopupPlacement"/> keeps it inside the window at its present size.</para>
    /// <para>When to use: When the popup opens and when its size changes.</para>
    /// <para>Expected outcome: The popup's position is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popup">The popup.</param>
    private void Place(Control popup)
    {
        Vector2 size = popup.GetCombinedMinimumSize();
        Vector2 window = GetViewportRect().Size;
        var place = AgentWars.Presentation.Panels.PopupPlacement.Place(new AgentWars.Presentation.Panels.PopupRequest { AnchorX = _openedAt.X, AnchorY = _openedAt.Y, Width = size.X, Height = size.Y, ViewportWidth = window.X, ViewportHeight = window.Y, Offset = 12.0 });
        popup.Position = new Vector2((float)place.X, (float)place.Y);
    }

    /// <summary>Closes the open popup.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the popup and tells the owner.</para>
    /// <para>When to use: On Escape, on a press outside, and when the owner asks.</para>
    /// <para>Expected outcome: No popup is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>True when a popup was open.</returns>
    public bool Close()
    {
        if (_popup is not { } popup)
        {
            return false;
        }

        _popup = null;
        popup.QueueFree();
        Closed?.Invoke();
        return true;
    }

    /// <summary>Closes the popup on Escape, a press outside it, or Shift's release.</summary>
    /// <remarks>
    /// <para>Purpose: The shared rules for every popup. Escape is used up only when it closed something.</para>
    /// <para>When to use: Called by the engine before the controls see an event.</para>
    /// <para>Expected outcome: The popup closes as the input map says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true, Keycode: Key.Escape }:
                bool scheduled = CancelScheduled?.Invoke() ?? false;
                if (Close() || scheduled)
                {
                    GetViewport().SetInputAsHandled();
                }

                break;
            case InputEventKey { Pressed: false, Keycode: Key.Shift } when _openedByShift:
                Close();
                break;
            case InputEventMouseButton { Pressed: true } press when _popup is { } popup && !popup.GetGlobalRect().HasPoint(press.Position) && !IsOpeningSpot(press.Position) && KeepsOpenAt?.Invoke(press.Position) != true:
                Close();
                break;
            default:
                break;
        }
    }

    /// <summary>Tells whether a press is on the spot where the popup was opened.</summary>
    /// <remarks>
    /// <para>Purpose: A press there is the second press of a double-click and must not close the popup.</para>
    /// <para>When to use: By <see cref="_Input"/>.</para>
    /// <para>Expected outcome: True within six pixels of the opening click on both axes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="position">The position of the press.</param>
    private bool IsOpeningSpot(Vector2 position) =>
        Math.Abs(position.X - _openedAt.X) <= SpotPixels && Math.Abs(position.Y - _openedAt.Y) <= SpotPixels;
}
