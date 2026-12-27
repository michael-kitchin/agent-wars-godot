using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The floating panel of the new-game screen: its frame, its clipping, its slide and its grip.</summary>
/// <remarks>
/// <para>Purpose: Draws the panel as the reference does: 432 px wide, as tall as its content, a 14 px grip on the top right corner that moves it, and a 150 ms slide of its height when it folds or unfolds.</para>
/// <para>When to use: By the new-game screen, which gives it the content.</para>
/// <para>Expected outcome: The frame follows its content's height, slides when <see cref="StartSlide"/> is called, and stays inside the area below <see cref="AreaTop"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LobbyFrame : Control
{
    /// <summary>The box that clips the content to the frame's height during a slide.</summary>
    private readonly Panel _clip = new() { ClipContents = true, ClipChildren = CanvasItem.ClipChildrenMode.Only, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The corner grip that moves the panel.</summary>
    private readonly Control _grip = new() { Name = "LobbyGrip", MouseDefaultCursorShape = CursorShape.Move };

    /// <summary>The content, whose minimum height decides the frame's height.</summary>
    private readonly Control _content;

    /// <summary>Whether a slide of the height is running.</summary>
    private bool _sliding;

    /// <summary>The height the running slide started from.</summary>
    private float _from;

    /// <summary>Milliseconds since the running slide started.</summary>
    private float _elapsed;

    /// <summary>Whether the grip is held with the left button.</summary>
    private bool _dragging;

    /// <summary>Where the pointer was when the drag started.</summary>
    private Vector2 _dragPointer;

    /// <summary>Where the panel was when the drag started.</summary>
    private Vector2 _dragStart;

    /// <summary>Builds the frame around some content.</summary>
    /// <remarks>
    /// <para>Purpose: The content is laid out at its own height inside the clipped box.</para>
    /// <para>When to use: Once, by the new-game screen.</para>
    /// <para>Expected outcome: A frame with the content, the grip and the panel's look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The content, whose own minimum height decides the panel's height.</param>
    public LobbyFrame(Control content)
    {
        _content = content;
        Name = "LobbyFrame";
        var box = ChromeTheme.PanelBox();
        var back = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        back.AddThemeStyleboxOverride("panel", box);
        back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(back);
        // The content's own backgrounds are square, so they are cut to the inside of the rounded border.
        var mask = new StyleBoxFlat { BgColor = Colors.White };
        mask.SetCornerRadiusAll(ChromeMetrics.PanelRadius - 1);
        _clip.AddThemeStyleboxOverride("panel", mask);
        _clip.Position = new Vector2(1f, 1f);
        AddChild(_clip);
        _content.Position = Vector2.Zero;
        _clip.AddChild(_content);
        _grip.CustomMinimumSize = new Vector2(LobbyPanelPlace.GripSize, LobbyPanelPlace.GripSize);
        _grip.Size = _grip.CustomMinimumSize;
        _grip.Draw += DrawGrip;
        _grip.GuiInput += MoveByGrip;
        AddChild(_grip);
    }

    /// <summary>The top of the area that the panel floats in, in the parent's coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: The area is the map below the bar.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: The panel never goes above this line plus the inset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float AreaTop { get; set; }

    /// <summary>Puts the panel back at the corner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference clears the moved place each time the screen opens.</para>
    /// <para>When to use: When the screen opens.</para>
    /// <para>Expected outcome: The panel sits one inset from the area's top left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void PlaceAtCorner() => Position = new Vector2(LobbyPanelPlace.Inset, AreaTop + LobbyPanelPlace.Inset);

    /// <summary>Starts a slide from the current height to the content's height.</summary>
    /// <remarks>
    /// <para>Purpose: Folding and unfolding move the bottom edge, not the top, over 150 ms.</para>
    /// <para>When to use: Just before the content is changed.</para>
    /// <para>Expected outcome: The height eases from where it is now to the new content height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void StartSlide()
    {
        _from = Size.Y;
        _elapsed = 0f;
        _sliding = true;
    }

    /// <summary>Follows the content's height, the slide and the area.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the frame and keeps it inside the area.</para>
    /// <para>When to use: Each frame, by the engine.</para>
    /// <para>Expected outcome: The frame is as tall as the content plus its border, or part of the way during a slide.</para>
    /// <para>Exceptions: None. A frame that is hidden does nothing and catches up when it shows.</para>
    /// </remarks>
    /// <param name="delta">Seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            // Nothing is drawn, so the sizes wait for the frame to show again.
            return;
        }

        float natural = _content.GetCombinedMinimumSize().Y + 2f;
        float height = natural;
        if (_sliding)
        {
            _elapsed += (float)delta * 1000f;
            height = LobbyPanelPlace.SlideHeight(_from, natural, _elapsed);
            _sliding = !LobbyPanelPlace.SlideIsOver(_from, natural, _elapsed);
        }

        Size = new Vector2(LobbyPanelPlace.Width, height);
        _clip.Size = new Vector2(LobbyPanelPlace.Width - 2f, height - 2f);
        _content.Size = new Vector2(LobbyPanelPlace.Width - 2f, natural - 2f);
        _grip.Position = new Vector2(LobbyPanelPlace.Width - LobbyPanelPlace.GripSize, 0f);
        if (GetParent() is Control parent)
        {
            Keep(parent.Size, natural);
        }
    }

    /// <summary>Holds the panel inside the area.</summary>
    /// <remarks>
    /// <para>Purpose: A change of window or of height places the panel by the same rule as a drag, using the height it is about to have.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The position is inside the area with the inset to spare.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The parent's size.</param>
    /// <param name="height">The height the panel is heading for.</param>
    private void Keep(Vector2 parent, float height)
    {
        PanelOffset place = LobbyPanelPlace.Clamp(new PanelOffset(Position.X, Position.Y - AreaTop), height, parent.X, parent.Y - AreaTop);
        Position = new Vector2(place.Left, place.Top + AreaTop);
    }

    /// <summary>Draws the grip's two diagonal lines.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws two short diagonals in the border color on the top right corner.</para>
    /// <para>When to use: When the grip is drawn.</para>
    /// <para>Expected outcome: Two lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void DrawGrip()
    {
        Color color = ChromeTheme.ToColor(ChromeColors.Border);
        _grip.DrawLine(new Vector2(3f, 1f), new Vector2(13f, 11f), color, 1f);
        _grip.DrawLine(new Vector2(7f, 1f), new Vector2(13f, 7f), color, 1f);
    }

    /// <summary>Moves the panel while the grip is held.</summary>
    /// <remarks>
    /// <para>Purpose: Each move places the panel by the pointer's distance from where the drag started.</para>
    /// <para>When to use: On each event of the grip.</para>
    /// <para>Expected outcome: The panel follows the pointer, held inside the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The event.</param>
    private void MoveByGrip(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _dragging = button.Pressed;
            _dragPointer = _grip.GetGlobalMousePosition();
            _dragStart = Position;
            return;
        }

        if (_dragging && @event is InputEventMouseMotion)
        {
            Vector2 wanted = _dragStart + (_grip.GetGlobalMousePosition() - _dragPointer);
            if (GetParent() is Control parent)
            {
                PanelOffset place = LobbyPanelPlace.Clamp(new PanelOffset(wanted.X, wanted.Y - AreaTop), Size.Y, parent.Size.X, parent.Size.Y - AreaTop);
                Position = new Vector2(place.Left, place.Top + AreaTop);
            }
        }
    }
}
