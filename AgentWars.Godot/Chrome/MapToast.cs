using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The message that appears over the map.</summary>
/// <remarks>
/// <para>Purpose: Shows an error, such as a refused request, for 24 seconds as the reference does, with the error color on its border. A newer message replaces the older one.</para>
/// <para>When to use: Add it to the interface, and call <see cref="Show"/>.</para>
/// <para>Expected outcome: A panel at the lower right of the map that hides itself or is dismissed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapToast : PanelContainer
{
    /// <summary>How long a toast stays, in seconds.</summary>
    private const double LifetimeSeconds = 24.0;

    /// <summary>The text.</summary>
    private readonly ReportBody _text = new() { CustomMinimumSize = new Vector2(220f, 0f) };

    /// <summary>The sections of a report, one body each.</summary>
    private readonly VBoxContainer _sections = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>What scrolls: the plain message or the sections.</summary>
    private readonly VBoxContainer _box = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The control that dismisses the toast.</summary>
    private readonly Button _close = PopupClose("ToastClose");

    /// <summary>Scrolls the text when it is taller than the toast may be.</summary>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = "ToastScroll" };

    /// <summary>The text beside the dismiss control.</summary>
    private readonly HBoxContainer _row = new();

    /// <summary>Seconds left.</summary>
    private double _left;

    /// <summary>The map's right edge and the window's size of the last placing, or null before the first.</summary>
    private (float RightEdge, Vector2 Area)? _placed;

    /// <summary>Whether the content changed since the toast was last measured.</summary>
    private bool _changed;

    /// <summary>The width the toast was last measured at.</summary>
    private float _measured;

    /// <summary>The frame, whose border is the error color for an error and the panel border for information.</summary>
    private StyleBoxFlat _frame = new();

    /// <summary>Adds the label and hides the panel.</summary>
    /// <remarks>
    /// <para>Purpose: The toast is invisible until a message arrives.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        var box = ChromeTheme.PanelBox(margins: PanelMargins.All(ChromeMetrics.CompactInset), border: ChromeColors.ErrorText);
        _frame = box;
        this.OverrideStylebox("panel", box);
        CustomMinimumSize = new Vector2(0f, 62f);
        _sections.AddThemeConstantOverride("separation", MessageTypeLook.SectionGap);
        _box.AddChild(_text);
        _box.AddChild(_sections);
        _scroll.AddChild(_box);
        _row.AddChild(_scroll);
        _row.AddChild(_close);
        _close.Pressed += () => Visible = false;
        AddChild(_row);
        Visible = false;
    }

    /// <summary>Shows a message.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces any message and restarts the timer.</para>
    /// <para>When to use: When a request is refused or an action is not allowed.</para>
    /// <para>Expected outcome: The panel shows the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    /// <param name="error">True for an error, with the error color on the border, and false for information, with the panel border.</param>
    public void Show(string message, bool error = true)
    {
        _frame.BorderColor = ChromeTheme.ToColor(error ? ChromeColors.ErrorText : ChromeColors.Border);
        _sections.FreeChildren();
        _sections.Visible = false;
        _text.Visible = true;
        _text.ShowPlain(message);
        Open();
    }

    /// <summary>Shows a report with the steel border of an informational toast.</summary>
    /// <remarks>
    /// <para>Purpose: A turn summary or a knockout notice replaces the toast on the screen and starts its 24 seconds again.</para>
    /// <para>When to use: When a turn's playback has ended, or a side goes out.</para>
    /// <para>Expected outcome: The toast shows the report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <param name="atlas">The flag atlas.</param>
    public void ShowReport(ReportText report, FlagAtlas atlas)
    {
        _frame.BorderColor = ChromeTheme.ToColor(ChromeColors.Border);
        _sections.FreeChildren();
        foreach (ReportSection section in report.Sections)
        {
            var body = new ReportBody { CustomMinimumSize = new Vector2(220f, 0f) };
            _sections.AddChild(body);
            body.ShowToastSection(section, atlas);
        }

        _text.Visible = false;
        _sections.Visible = true;
        Open();
    }

    /// <summary>Makes the small, filled close button of the unit and build pop-ups, for a toast or the message window.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asked for every pop-up's close to look alike: the 20 px square, outlined and filled.</para>
    /// <para>When to use: For the close control of a toast or the message window.</para>
    /// <para>Expected outcome: A button at the top of its row, with the pop-ups' 20 px floor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The node's name.</param>
    public static Button PopupClose(string name)
    {
        Button close = StackCallout.SquareButton("\u00d7", name);
        close.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        close.AddToGroup(ButtonFloor.PopupGroup);
        return close;
    }

    /// <summary>Hides the toast at once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference hides its toasts when the player starts planning, as selecting a unit, aiming, opening the build popup or entering a battle.</para>
    /// <para>When to use: By the closer of the message window.</para>
    /// <para>Expected outcome: The panel is hidden. Does nothing when it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dismiss() => Visible = false;

    /// <summary>Shows the new content at its final size and starts its time again.</summary>
    /// <remarks>
    /// <para>Purpose: A toast can be shown after the screen placed it for the frame, so it arranges itself with the last place and is never drawn at its old size.</para>
    /// <para>When to use: By <see cref="Show"/> and <see cref="ShowReport"/>.</para>
    /// <para>Expected outcome: A visible toast, already measured once it has been placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Open()
    {
        _left = LifetimeSeconds;
        _changed = true;
        Visible = true;
        Arrange();
    }

    /// <summary>Puts the toast at the lower right of the map.</summary>
    /// <remarks>
    /// <para>Purpose: 12 px from the right and bottom of the map, at most a third of its width and 40 percent of the window's height.</para>
    /// <para>When to use: Each frame, with the map's right edge and the area's size.</para>
    /// <para>Expected outcome: The toast keeps its corner as the console moves. A hidden toast only remembers where it goes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rightEdge">The map's right edge, where the console starts.</param>
    /// <param name="area">The size of the window.</param>
    public void Place(float rightEdge, Vector2 area)
    {
        _placed = (rightEdge, area);
        if (Visible)
        {
            Arrange();
        }
    }

    /// <summary>Sizes and places the toast at the last place given.</summary>
    /// <remarks>
    /// <para>Purpose: The content is laid out at its final width before the height is read, so the toast opens at the size of its text.</para>
    /// <para>When to use: By <see cref="Place"/> and <see cref="Open"/>. It measures only when the content or the width changed.</para>
    /// <para>Expected outcome: The toast at its size in its corner. Does nothing before the first placing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Arrange()
    {
        if (_placed is not var (rightEdge, area))
        {
            return;
        }

        float width = Math.Max(240f, rightEdge / 3f);
        // The text is wrapped in what the margins, the dismiss control and the scroll bar leave, so a long text does not widen the toast.
        float beside = _frame.GetMinimumSize().X + _row.GetThemeConstant("separation") + _close.GetCombinedMinimumSize().X + _scroll.GetVScrollBar().GetCombinedMinimumSize().X;
        foreach (ReportBody body in _sections.GetChildren().OfType<ReportBody>().Append(_text))
        {
            body.CustomMinimumSize = new Vector2(width - beside, 0f);
        }

        if (_changed || width != _measured)
        {
            PanelMeasure.Settle(this, width);
            _changed = false;
            _measured = width;
        }

        // The toast is at most 40% of the window high. A longer text scrolls inside it, and the 16 px of margins stay outside the scroll.
        float room = (area.Y * 0.4f) - 16f;
        _scroll.CustomMinimumSize = new Vector2(0f, Math.Min(Math.Max(_box.GetCombinedMinimumSize().Y, 46f), Math.Max(room, 46f)));
        Size = new Vector2(width, 0f);
        Position = new Vector2(rightEdge - 12f - Size.X, area.Y - 12f - Size.Y);
    }

    /// <summary>Hides the toast when its time is up.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the lifetime down.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The panel hides after 24 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (Visible && (_left -= delta) <= 0.0)
        {
            Visible = false;
        }
    }
}
