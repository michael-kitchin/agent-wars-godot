using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Chrome.Progress;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Splash;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What the curtain changes on the screen while it works.</summary>
/// <remarks>
/// <para>Purpose: Names the two things that the curtain hides and must put back.</para>
/// <para>When to use: Passed to <see cref="StartCurtain.Arm"/>.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="InterfaceRoot">The root of the interface, hidden while the picture is taken.</param>
/// <param name="Tips">The tips' layer, hidden until the curtain is gone, or null.</param>
internal sealed record CurtainTargets(Control InterfaceRoot, CanvasLayer? Tips);

/// <summary>Keeps the drawn map on screen as a still picture while a match starts without the loading screen.</summary>
/// <remarks>
/// <para>Purpose: The preview's scene is freed before the match's scene is built, as its camera and memory require, so the player sees a picture of the preview's last frame, taken without the interface, until the match has drawn.</para>
/// <para>When to use: Added to the client and armed for a start on the preloaded global map.</para>
/// <para>Expected outcome: The picture, a spinner when the start takes long, then a fade to the match. It takes keys, pads and the mouse. It lifts itself when a match that is on screen does not draw or leaves before it draws, and it reports a start that ends with no match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class StartCurtain : CanvasLayer
{
    /// <summary>The frames that must be drawn without the interface before the screen is read.</summary>
    private const int DrawnFrames = 2;

    /// <summary>The frames after which a window that draws nothing gets the plain ground.</summary>
    private const ulong ProcessFrameLimit = 10;

    /// <summary>The calls between the match's first picture and the fade, so the first render does not use up the fade.</summary>
    private const int CallsBeforeFade = 2;

    /// <summary>The longest a match that is on screen may stay undrawn behind the curtain, in milliseconds.</summary>
    private const ulong GiveUpMilliseconds = 30_000;

    /// <summary>The seconds of the fade to the match.</summary>
    private const double FadeSeconds = 0.3;

    /// <summary>The full-window control that stops the mouse and holds the picture and the spinner.</summary>
    private readonly Control _cover = Full(new Control());

    /// <summary>Shows that the start is at work.</summary>
    private readonly WorkSpinner _work = new();

    /// <summary>What the curtain hides, or null before it is armed.</summary>
    private CurtainTargets? _targets;

    /// <summary>The rest of the start, or null once it has run.</summary>
    private Action? _proceed;

    /// <summary>The frames drawn when the curtain was armed.</summary>
    private int _armedDrawn;

    /// <summary>The process frames when the curtain was armed.</summary>
    private ulong _armedProcess;

    /// <summary>The time the start went on, in milliseconds.</summary>
    private ulong _startedAt;

    /// <summary>The time the match was first seen on screen, or null.</summary>
    private ulong? _matchSince;

    /// <summary>The calls since the match drew, or null before that.</summary>
    private int? _callsSinceDrawn;

    /// <summary>Whether the fade runs or the curtain was lifted.</summary>
    private bool _leaving;

    /// <summary>Makes the layer above the interface.</summary>
    /// <remarks>
    /// <para>Purpose: Below the Problems notice, the tips and the exit layer.</para>
    /// <para>When to use: By <see cref="SoloStart"/>.</para>
    /// <para>Expected outcome: A node ready to add and arm.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StartCurtain()
    {
        Layer = 80;
    }

    /// <summary>Gets whether the match's first picture is drawn.</summary>
    public required Func<bool> IsDrawn { get; init; }

    /// <summary>Gets whether a match is on screen.</summary>
    public required Func<bool> HasMatch { get; init; }

    /// <summary>Gets whether the start's work still runs or its result waits to be taken.</summary>
    public required Func<bool> IsStarting { get; init; }

    /// <summary>Gets what to do when the start has ended with no match and the curtain was not lifted.</summary>
    public required Action Stranded { get; init; }

    /// <summary>Gets whether the rest of the start has yet to run.</summary>
    public bool IsArmed => _proceed is not null;

    /// <summary>Hides the interface, and takes its picture before the start goes on.</summary>
    /// <remarks>
    /// <para>Purpose: The interface is made transparent and not hidden, because hiding it would free the preview whose frame is wanted.</para>
    /// <para>When to use: Once, after the curtain was added to the tree.</para>
    /// <para>Expected outcome: <paramref name="proceed"/> runs once, a few frames later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="targets">What to hide.</param>
    /// <param name="proceed">The rest of the start.</param>
    public void Arm(CurtainTargets targets, Action proceed)
    {
        _targets = targets;
        _proceed = proceed;
        _armedDrawn = Engine.GetFramesDrawn();
        _armedProcess = Engine.GetProcessFrames();
        AddChild(_cover);
        _work.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _work.OffsetLeft = 96f;
        _work.OffsetRight = 96f + WorkSpinner.SmallSize;
        _work.OffsetTop = -44f;
        _work.OffsetBottom = -44f + WorkSpinner.SmallSize;
        _cover.AddChild(_work);
        targets.InterfaceRoot.Modulate = Colors.Transparent;
        if (targets.Tips is { } tips)
        {
            tips.Visible = false;
        }
    }

    /// <summary>Removes the curtain at once.</summary>
    /// <remarks>
    /// <para>Purpose: A failed start, or a match that never draws, must not leave the player behind a still picture.</para>
    /// <para>When to use: On a failure of the start, and by the curtain's own guard.</para>
    /// <para>Expected outcome: The curtain is hidden and freed, and what it hid is back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Lift()
    {
        _proceed = null;
        _leaving = true;
        Visible = false;
        QueueFree();
    }

    /// <summary>Takes the picture, then waits for the match to draw.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the curtain.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The start goes on, and the curtain fades once the match has drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_leaving || _targets is null)
        {
            return;
        }

        if (_proceed is not null)
        {
            Capture();
            return;
        }

        if (_callsSinceDrawn is { } calls)
        {
            _callsSinceDrawn = calls + 1;
            if (calls + 1 == CallsBeforeFade)
            {
                Fade();
            }

            return;
        }

        if (IsDrawn())
        {
            _callsSinceDrawn = 0;
            return;
        }

        if (!HasMatch())
        {
            // A match that was on screen and went showed its own screen when it left, so the curtain only goes.
            if (_matchSince is not null)
            {
                GameLog.Info("The start curtain was lifted because the match left before it drew");
                Lift();
                return;
            }

            // A start that ends shows its match or lifts the curtain at once, so this one stopped on an error.
            if (!IsStarting())
            {
                GameLog.Info("The start curtain was lifted because the start ended with no match");
                Stranded();
            }

            return;
        }

        ulong now = Time.GetTicksMsec();
        _matchSince ??= now;
        if (now - _matchSince >= GiveUpMilliseconds)
        {
            GameLog.Info("The start curtain was lifted because the match had not drawn after 30 s");
            Lift();
        }
    }

    /// <summary>Takes every key and pad event, as the splash does.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing under the picture may be pressed.</para>
    /// <para>When to use: Called by the engine before the interface sees an event.</para>
    /// <para>Expected outcome: The event is marked handled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The event.</param>
    public override void _Input(InputEvent @event) => StartupSplash.SwallowKeysAndPads(GetViewport(), @event);

    /// <summary>Puts back what the curtain hid.</summary>
    /// <remarks>
    /// <para>Purpose: Every way the curtain leaves restores the interface and the tips.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The interface is opaque and the tips show again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        if (_targets is not { } targets)
        {
            return;
        }

        if (IsInstanceValid(targets.InterfaceRoot))
        {
            targets.InterfaceRoot.Modulate = Colors.White;
        }

        if (targets.Tips is { } tips && IsInstanceValid(tips))
        {
            tips.Visible = true;
        }
    }

    /// <summary>Makes a control fill the window and stop the mouse, wheel included.</summary>
    /// <remarks>
    /// <para>Purpose: By default Godot lets the wheel pass a control that stops the mouse, and it would zoom the camera behind.</para>
    /// <para>When to use: For each full-window control of the curtain.</para>
    /// <para>Expected outcome: The same control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <typeparam name="T">The control's type.</typeparam>
    /// <returns>The control.</returns>
    private static T Full<T>(T control)
        where T : Control
    {
        control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        control.MouseFilter = Control.MouseFilterEnum.Stop;
        control.MouseForcePassScrollEvents = false;
        return control;
    }

    /// <summary>Reads the screen once it shows no interface, then lets the start go on.</summary>
    /// <remarks>
    /// <para>Purpose: Under <c>--headless</c>, and in a minimized window, no frame is drawn, so after a few frames the plain ground is shown without reading the screen.</para>
    /// <para>When to use: Each frame until the start goes on.</para>
    /// <para>Expected outcome: The picture or the ground, then one call of the rest of the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Capture()
    {
        if (Engine.GetFramesDrawn() >= _armedDrawn + DrawnFrames)
        {
            using Image? image = GetViewport().GetTexture().GetImage();
            PutBehind(image is null || image.IsEmpty() ? Ground() : Picture(image));
        }
        else if (Engine.GetProcessFrames() >= _armedProcess + ProcessFrameLimit)
        {
            PutBehind(Ground());
        }
        else
        {
            return;
        }

        Action proceed = _proceed!;
        _proceed = null;
        _targets!.InterfaceRoot.Modulate = Colors.White;
        _startedAt = Time.GetTicksMsec();
        _work.Track(true);
        proceed();
    }

    /// <summary>Puts the picture or the ground behind the spinner.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the screen before the preview's scene goes.</para>
    /// <para>When to use: By <see cref="Capture"/>.</para>
    /// <para>Expected outcome: The control is the cover's first child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The control to show.</param>
    private void PutBehind(Control shown)
    {
        _cover.AddChild(Full(shown));
        _cover.MoveChild(shown, 0);
    }

    /// <summary>Makes the plain ground of the splash.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in when the screen cannot be read.</para>
    /// <para>When to use: By <see cref="Capture"/>.</para>
    /// <para>Expected outcome: A solid control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The control.</returns>
    private static ColorRect Ground() => new() { Color = ChromeTheme.ToColor(RgbColor.FromHex(SplashModel.BackgroundHex)) };

    /// <summary>Makes the still picture.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the window also after a resize.</para>
    /// <para>When to use: By <see cref="Capture"/>.</para>
    /// <para>Expected outcome: A texture control that covers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="image">The screen's picture.</param>
    /// <returns>The control.</returns>
    private static TextureRect Picture(Image image)
    {
        ImageTexture texture = HeldCalls.TextureOf(image);
        var picture = new TextureRect { Texture = texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
        GC.KeepAlive(texture);
        return picture;
    }

    /// <summary>Fades the picture out and frees the curtain.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the match on view. Under reduced motion it goes at once.</para>
    /// <para>When to use: A few calls after the match drew.</para>
    /// <para>Expected outcome: One log line, and the node is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Fade()
    {
        _leaving = true;
        GameLog.Info("Started on the preloaded map without the loading screen after {0} ms", Time.GetTicksMsec() - _startedAt);
        if (MotionSetting.Reduced)
        {
            QueueFree();
            return;
        }

        Tween fade = CreateTween();
        fade.TweenProperty(_cover, "modulate:a", 0f, FadeSeconds);
        fade.TweenCallback(Callable.From(QueueFree));
    }
}
