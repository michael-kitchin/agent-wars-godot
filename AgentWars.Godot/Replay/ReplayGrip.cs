using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>The grip at the replay panel's top right corner.</summary>
/// <remarks>
/// <para>Purpose: Six dots in a 14 px square with a move cursor. Dragging it moves the panel, and the Close recording button with it, as the reference's grip moves its panel.</para>
/// <para>When to use: The replay panel adds one over its content.</para>
/// <para>Expected outcome: <see cref="Dragged"/> reports the mouse's movement while a button is held on the grip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReplayGrip : Control
{
    /// <summary>The side of the grip in pixels.</summary>
    public const float Side = 14f;

    /// <summary>Whether the pointer is over the grip.</summary>
    private bool _hover;

    /// <summary>Whether the left button is held on the grip.</summary>
    private bool _held;

    /// <summary>Creates the grip.</summary>
    /// <remarks>
    /// <para>Purpose: Gives it its size, cursor and tip.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A 14 px square that takes the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplayGrip()
    {
        Name = "ReplayGrip";
        CustomMinimumSize = new Vector2(Side, Side);
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.Move;
        AgentWars.Godot.Chrome.ControlTip.SetTip(this, AgentWars.Presentation.Replay.ReplayPanelModel.GripTip);
        MouseEntered += () =>
        {
            _hover = true;
            QueueRedraw();
        };
        MouseExited += () =>
        {
            _hover = false;
            QueueRedraw();
        };
    }

    /// <summary>Raised with the pointer's movement in pixels while the grip is held.</summary>
    public event Action<Vector2>? Dragged;

    /// <summary>Draws the dots.</summary>
    /// <remarks>
    /// <para>Purpose: The dots are gray, and white while the pointer is over them.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Six dots.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        Color color = ChromeTheme.ToColor(_hover || _held ? ChromeColors.Text : ChromeColors.DisabledGray);
        DrawTextureRect(ChromeIcons.Grip, new Rect2(Vector2.Zero, new Vector2(Side, Side)), false, color);
    }

    /// <summary>Follows the pointer while the button is held.</summary>
    /// <remarks>
    /// <para>Purpose: The control keeps the motion events after the press until the button is released, also outside its square.</para>
    /// <para>When to use: Called by the engine for mouse input on the grip.</para>
    /// <para>Expected outcome: <see cref="Dragged"/> for each motion with the button held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } press:
                _held = press.Pressed;
                QueueRedraw();
                AcceptEvent();
                break;
            case InputEventMouseMotion motion when _held:
                Dragged?.Invoke(motion.Relative);
                AcceptEvent();
                break;
        }
    }
}
