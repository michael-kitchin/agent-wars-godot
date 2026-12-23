using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome.Progress;

/// <summary>The client's bar for machine work.</summary>
/// <remarks>
/// <para>Purpose: Shows how far a long piece of machine work has come, and a flowing stripe when that cannot be measured or has stalled. Under reduced motion the stripe does not flow: the whole bar pulses slowly in place.</para>
/// <para>When to use: Put it where the work happens and hand it each frame's <see cref="ProgressLook"/> through <see cref="Show"/>.</para>
/// <para>Expected outcome: Nothing is drawn while the look is hidden or a spinner, and the bar does not redraw each frame then.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class WorkBar : Control
{
    /// <summary>The time that the stripe takes to cross the bar, in milliseconds.</summary>
    private const double FlowMilliseconds = 1400.0;

    /// <summary>The time of one slow pulse under reduced motion, in milliseconds.</summary>
    private const double PulseMilliseconds = 2400.0;

    private ProgressLook _look = new(ProgressKind.Hidden, 0.0);

    /// <summary>When tracked work started, or null when none runs.</summary>
    private DateTimeOffset? _since;

    /// <summary>Says whether work that cannot be measured is running.</summary>
    /// <remarks>
    /// <para>Purpose: For lengthy work with no amounts to report. The bar keeps its own clock and, by the shared rule in <see cref="ProgressLook.Of"/>, shows a flowing stripe only after the work has run for more than 2 seconds.</para>
    /// <para>When to use: When the work starts or ends. Calling it again with the same value changes nothing.</para>
    /// <para>Expected outcome: Hidden when the work is not running or is quick, and a flowing stripe otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="running">True while the work runs.</param>
    public void Track(bool running)
    {
        if (running)
        {
            _since ??= DateTimeOffset.UtcNow;
            return;
        }

        _since = null;
        Show(new ProgressLook(ProgressKind.Hidden, 0.0));
    }

    /// <summary>Makes a bar of the given minimum size.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the size.</para>
    /// <para>When to use: When the bar is built.</para>
    /// <para>Expected outcome: A hidden bar of at least the size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The least width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    public WorkBar(float width = 420f, float height = 12f)
    {
        CustomMinimumSize = new Vector2(width, height);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    /// <summary>Takes the look to draw.</summary>
    /// <remarks>
    /// <para>Purpose: The owner of the work decides, with <see cref="ProgressLook.Of"/>, what the bar shows.</para>
    /// <para>When to use: Each frame while the work runs.</para>
    /// <para>Expected outcome: The bar is visible unless the look is hidden or a spinner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="look">The look.</param>
    public void Show(ProgressLook look)
    {
        _look = look;
        Visible = look.Kind is ProgressKind.Bar or ProgressKind.Indeterminate;
        QueueRedraw();
    }

    /// <summary>Draws the track and the fill or the stripe.</summary>
    /// <remarks>
    /// <para>Purpose: The picture of the bar, in the colors of the interface.</para>
    /// <para>When to use: By Godot.</para>
    /// <para>Expected outcome: A dark track with an accent fill, a flowing stripe, or a pulsing fill under reduced motion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        var track = new Rect2(Vector2.Zero, Size);
        DrawRect(track, ChromeTheme.ToColor(ChromeColors.Divider));
        DrawRect(track, ChromeTheme.ToColor(ChromeColors.Border), false);
        Color accent = ChromeTheme.ToColor(ChromeColors.Accent);
        double now = Time.GetTicksMsec();
        switch (_look.Kind)
        {
            case ProgressKind.Bar:
                DrawRect(new Rect2(0f, 0f, (float)(Size.X * _look.Fraction), Size.Y), accent);
                break;
            case ProgressKind.Indeterminate when MotionSetting.Reduced:
                DrawRect(track, new Color(accent, (float)(0.35 + (0.4 * (0.5 + (0.5 * Math.Sin(now / PulseMilliseconds * Math.Tau)))))));
                break;
            case ProgressKind.Indeterminate:
                float stripe = Size.X * 0.3f;
                float at = (float)((now % FlowMilliseconds) / FlowMilliseconds) * (Size.X + stripe) - stripe;
                float left = Math.Max(0f, at);
                float right = Math.Min(Size.X, at + stripe);
                if (right > left)
                {
                    DrawRect(new Rect2(left, 0f, right - left, Size.Y), accent);
                }

                break;
        }
    }

    /// <summary>Redraws each frame while a moving look shows.</summary>
    /// <remarks>
    /// <para>Purpose: The stripe and the pulse move with the clock.</para>
    /// <para>When to use: By Godot.</para>
    /// <para>Expected outcome: A redraw only while the bar is visible and indeterminate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_since is { } since)
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            ProgressLook look = ProgressLook.Of(new WorkProgress(WorkLength.Lengthy, null, string.Empty, since), now, now - since, ProgressLook.DefaultShowAfter);
            if (look != _look)
            {
                Show(look);
            }
        }

        if (Visible && _look.Kind == ProgressKind.Indeterminate)
        {
            QueueRedraw();
        }
    }
}
