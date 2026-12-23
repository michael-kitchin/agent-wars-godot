using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome.Progress;

/// <summary>The client's spinner for machine work that has no bar.</summary>
/// <remarks>
/// <para>Purpose: Shows that work is going on where it happens. Under reduced motion the ring pulses slowly in place and does not turn.</para>
/// <para>When to use: Put it beside the control that started the work, or in the panel it fills, and tell it through <see cref="Track"/> when the work runs. It is 16 px for a button or a row and 32 px for a panel.</para>
/// <para>Expected outcome: Visible only while the look is a spinner, and it never takes the mouse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class WorkSpinner : Control
{
    /// <summary>The size of a spinner in a button or a row, in pixels.</summary>
    public const float SmallSize = 16f;

    /// <summary>The size of a spinner in a panel, in pixels.</summary>
    public const float PanelSize = 32f;

    private const double TurnMilliseconds = 900.0;

    private const double PulseMilliseconds = 2400.0;

    private bool _running;

    private DateTimeOffset? _since;

    /// <summary>Makes a hidden spinner.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the size.</para>
    /// <para>When to use: When the spinner is built.</para>
    /// <para>Expected outcome: A hidden square of the size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="size">The side in pixels.</param>
    public WorkSpinner(float size = SmallSize)
    {
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    /// <summary>Says whether the work that this spinner stands for is running.</summary>
    /// <remarks>
    /// <para>Purpose: The owner reports only when the work starts and ends. The spinner keeps its own clock and, by the shared rule in <see cref="ProgressLook.Of"/>, shows only after the work has run for more than 2 seconds.</para>
    /// <para>When to use: When the work starts or ends. Calling it again with the same value changes nothing.</para>
    /// <para>Expected outcome: Hidden when the work is not running or is quick, and a spinner otherwise.</para>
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
        Apply();
    }

    private void Apply()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        ProgressLook look = _since is { } since
            ? ProgressLook.Of(new WorkProgress(WorkLength.Brief, null, string.Empty, since), now, now - since, ProgressLook.DefaultShowAfter)
            : new ProgressLook(ProgressKind.Hidden, 0.0);
        _running = look.Kind == ProgressKind.Spinner;
        Visible = _running;
        QueueRedraw();
    }

    /// <summary>Draws the ring and its turning arc.</summary>
    /// <remarks>
    /// <para>Purpose: The picture of the spinner.</para>
    /// <para>When to use: By Godot.</para>
    /// <para>Expected outcome: A dim ring with a bright quarter that turns, or a ring that pulses under reduced motion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        float side = Math.Min(Size.X, Size.Y);
        Vector2 center = Size / 2f;
        float radius = (side / 2f) - 2f;
        float width = Math.Max(2f, side / 8f);
        Color accent = ChromeTheme.ToColor(ChromeColors.Accent);
        double now = Time.GetTicksMsec();
        if (MotionSetting.Reduced)
        {
            float alpha = (float)(0.35 + (0.5 * (0.5 + (0.5 * Math.Sin(now / PulseMilliseconds * Math.Tau)))));
            DrawArc(center, radius, 0f, Mathf.Tau, 32, new Color(accent, alpha), width, true);
            return;
        }

        DrawArc(center, radius, 0f, Mathf.Tau, 32, ChromeTheme.ToColor(ChromeColors.Divider), width, true);
        float from = (float)((now % TurnMilliseconds) / TurnMilliseconds * Math.Tau);
        DrawArc(center, radius, from, from + (Mathf.Tau / 4f), 12, accent, width, true);
    }

    /// <summary>Redraws each frame while the spinner shows.</summary>
    /// <remarks>
    /// <para>Purpose: The ring turns with the clock.</para>
    /// <para>When to use: By Godot.</para>
    /// <para>Expected outcome: A redraw only while it runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_since is not null)
        {
            Apply();
        }
    }
}
