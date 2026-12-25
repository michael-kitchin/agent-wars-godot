using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Splash;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The splash that shows over the title screen while the client gets ready.</summary>
/// <remarks>
/// <para>Purpose: Covers the interface with the logo, the subtitle and a bar, and takes keys and pads so the title screen's focused button cannot be pressed under it.</para>
/// <para>When to use: One added by the client, last, on a start that shows the splash. The layer is above the interface and below the Problems notice, the tips and the exit layer.</para>
/// <para>Expected outcome: The bar follows the maps' read and the backdrop's load, then the splash fades and frees itself. With <see cref="Held"/> it stays at a fixed step for a picture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class StartupSplash : CanvasLayer
{
    /// <summary>The stage that a held splash shows.</summary>
    private const double HeldFraction = 0.6;

    /// <summary>The seconds of the fade to the title screen.</summary>
    private const double FadeSeconds = 0.4;

    /// <summary>The frames between the end of the work and the fade, so the first render of the map does not use up the fade.</summary>
    private const int FramesBeforeFade = 2;

    /// <summary>The screen.</summary>
    private readonly SplashScreen _screen = new(SplashModel.Subtitle(ClientVersion.Informational));

    /// <summary>The frames drawn when the splash entered the tree.</summary>
    private int _drawnAtReady;

    /// <summary>The time the splash entered the tree, in milliseconds.</summary>
    private ulong _startedAt;

    /// <summary>The stage that the bar is in.</summary>
    private SplashStage _stage = SplashStage.ReadingMaps;

    /// <summary>The time the stage began, in milliseconds.</summary>
    private ulong _stageStartedAt;

    /// <summary>The largest fraction shown, so the bar never moves back.</summary>
    private double _shown;

    /// <summary>The frames since the work was done, or null while it runs.</summary>
    private int? _framesSinceDone;

    /// <summary>Makes the layer.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the node its name, which the picture tool looks for, and its layer.</para>
    /// <para>When to use: By the client.</para>
    /// <para>Expected outcome: A node ready to add.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StartupSplash()
    {
        Name = "StartupSplash";
        Layer = 80;
    }

    /// <summary>Gets whether the installed maps have been read.</summary>
    public required Func<bool> MapsRead { get; init; }

    /// <summary>Gets whether the title backdrop is drawn, has failed or has no map.</summary>
    public required Func<bool> BackdropSettled { get; init; }

    /// <summary>Gets the step of the backdrop's load, or null.</summary>
    public required Func<string?> MapStep { get; init; }

    /// <summary>Gets whether the splash stays at a fixed step for a picture and never ends.</summary>
    public bool Held { get; init; }

    /// <summary>Gets whether the logo has had time to draw.</summary>
    /// <remarks>
    /// <para>Purpose: The picture tool waits for the 3D logo.</para>
    /// <para>When to use: Read by the picture's ready check.</para>
    /// <para>Expected outcome: True after two drawn frames.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool LogoDrawn => IsInsideTree() && Engine.GetFramesDrawn() >= _drawnAtReady + 2;

    /// <summary>Adds the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the splash.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The screen shows, at the held step when held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        _drawnAtReady = Engine.GetFramesDrawn();
        _startedAt = Time.GetTicksMsec();
        _stageStartedAt = _startedAt;
        AddChild(_screen);
        _screen.SetFraction(Held ? HeldFraction : 0.0);
    }

    /// <summary>Moves the bar, and fades the splash when the work is done.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the maps' read and the backdrop's load.</para>
    /// <para>When to use: Called by the engine each frame, after the client has polled its workers.</para>
    /// <para>Expected outcome: A rising bar, then one log line and a fade. A held splash does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (Held)
        {
            return;
        }

        if (_framesSinceDone is { } frames)
        {
            _framesSinceDone = frames + 1;
            if (frames + 1 == FramesBeforeFade)
            {
                Fade();
            }

            return;
        }

        ulong now = Time.GetTicksMsec();
        SplashStage stage = SplashProgress.StageOf(MapsRead(), BackdropSettled(), MapStep());
        if (stage != _stage)
        {
            _stage = stage;
            _stageStartedAt = now;
        }

        _shown = Math.Max(_shown, SplashProgress.Fraction(stage, (long)(now - _stageStartedAt)));
        _screen.SetFraction(_shown);
        if (stage == SplashStage.Done)
        {
            _framesSinceDone = 0;
            GameLog.Info("Startup splash ended after {0} ms", now - _startedAt);
        }
    }

    /// <summary>Fades the splash out and frees it.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the title screen on view. Under reduced motion it goes at once.</para>
    /// <para>When to use: A few frames after the work is done.</para>
    /// <para>Expected outcome: The node is freed, and until then it still takes input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Fade()
    {
        if (MotionSetting.Reduced)
        {
            QueueFree();
            return;
        }

        Tween fade = CreateTween();
        fade.TweenProperty(_screen, "modulate:a", 0f, FadeSeconds);
        fade.TweenCallback(Callable.From(QueueFree));
    }

    /// <summary>Takes every key and pad event.</summary>
    /// <remarks>
    /// <para>Purpose: Enter, the arrows and a pad must not reach the focused button under the splash. The mouse is stopped by the screen instead, so the layers above still get it.</para>
    /// <para>When to use: Called by the engine before the interface sees an event.</para>
    /// <para>Expected outcome: The event is marked handled. Closing the window is a notification and still works.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The event.</param>
    public override void _Input(InputEvent @event) => SwallowKeysAndPads(GetViewport(), @event);

    /// <summary>Marks a key or pad event as handled.</summary>
    /// <remarks>
    /// <para>Purpose: The splash and the start curtain take the same input.</para>
    /// <para>When to use: From a covering layer's <c>_Input</c>.</para>
    /// <para>Expected outcome: The interface does not see a key or pad event. Other events pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The viewport of the layer.</param>
    /// <param name="event">The event.</param>
    public static void SwallowKeysAndPads(Viewport viewport, InputEvent @event)
    {
        if (@event is InputEventKey or InputEventJoypadButton or InputEventJoypadMotion)
        {
            viewport.SetInputAsHandled();
        }
    }
}
