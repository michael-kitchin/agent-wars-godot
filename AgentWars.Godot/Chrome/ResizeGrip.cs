using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The grip at the top right of a panel that resizes it.</summary>
/// <remarks>
/// <para>Purpose: Reports a drag with the pointer's window position, so the panel can work out its new size.</para>
/// <para>When to use: Add it to a strip at the panel's top edge and listen to <see cref="Dragged"/>.</para>
/// <para>Expected outcome: A small diagonal mark at the right that follows the pointer from a left press until the button is released.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ResizeGrip : Control
{
    /// <summary>Whether the grip sits at the top left of its panel and is drawn mirrored.</summary>
    private readonly bool _atLeft;

    /// <summary>Whether the left button is held on the grip.</summary>
    private bool _held;

    /// <summary>Raised when a drag starts and each time the pointer moves.</summary>
    /// <remarks>
    /// <para>Purpose: The panel resizes as the pointer moves.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with true and the press position at the start, then with false and each position.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool, Vector2>? Dragged;

    /// <summary>Makes the grip a small target with a resize cursor.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the grip its size, cursor and a tip.</para>
    /// <para>When to use: When the grip is built.</para>
    /// <para>Expected outcome: A target of 40 by 14 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ResizeGrip()
        : this(false)
    {
    }

    /// <summary>Makes the grip for either corner.</summary>
    /// <remarks>
    /// <para>Purpose: The chat panel's grip sits at its top left and is drawn mirrored, with its own tip and cursor.</para>
    /// <para>When to use: When the grip is built.</para>
    /// <para>Expected outcome: A target of 40 by 14 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="atLeft">Whether the grip sits at the top left of its panel.</param>
    public ResizeGrip(bool atLeft)
    {
        _atLeft = atLeft;
        CustomMinimumSize = new Vector2(40f, 14f);
        MouseDefaultCursorShape = atLeft ? CursorShape.Fdiagsize : CursorShape.Bdiagsize;
        this.SetTip(atLeft ? AgentWars.Presentation.Tooltips.ControlTipKind.ChatGrip : AgentWars.Presentation.Tooltips.ControlTipKind.SelectionGrip);
    }

    /// <summary>Draws the diagonal mark.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the corner can be dragged.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Three short diagonal lines at the right end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        var color = new Color(0.72f, 0.77f, 0.83f);
        for (int index = 0; index < 3; index++)
        {
            float offset = index * 4f;
            if (_atLeft)
            {
                DrawLine(new Vector2(3f + offset, 3f), new Vector2(3f, 3f + offset), color, 1.5f);
            }
            else
            {
                DrawLine(new Vector2(Size.X - 3f - offset, 3f), new Vector2(Size.X - 3f, 3f + offset), color, 1.5f);
            }
        }
    }

    /// <summary>Follows the drag.</summary>
    /// <remarks>
    /// <para>Purpose: A press on the grip starts it, motion continues it, and the release ends it.</para>
    /// <para>When to use: Called by the engine for events over the grip.</para>
    /// <para>Expected outcome: <see cref="Dragged"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _held = button.Pressed;
            if (_held)
            {
                Dragged?.Invoke(true, GetGlobalMousePosition());
            }

            AcceptEvent();
        }
        else if (@event is InputEventMouseMotion && _held)
        {
            Dragged?.Invoke(false, GetGlobalMousePosition());
            AcceptEvent();
        }
    }
}
