using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Splash;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The splash that shows over the title screen while the client gets ready.</summary>
/// <remarks>
/// <para>Purpose: Covers the interface with the logo, the subtitle and a bar, and takes keys and pads so the title screen's focused button cannot be pressed under it.</para>
/// <para>When to use: One added by the client, last, on a start that shows the splash. The layer is above the interface and below the Problems notice, the tips and the exit layer.</para>
/// <para>Expected outcome: The splash shows. With <see cref="Held"/> it stays at a fixed step for a picture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class StartupSplash : CanvasLayer
{
    /// <summary>The stage that a held splash shows.</summary>
    private const double HeldFraction = 0.6;

    /// <summary>The screen.</summary>
    private readonly SplashScreen _screen = new(SplashModel.Subtitle(ClientVersion.Informational));

    /// <summary>The frames drawn when the splash entered the tree.</summary>
    private int _drawnAtReady;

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
        AddChild(_screen);
        if (Held)
        {
            _screen.SetFraction(HeldFraction);
        }
    }

    /// <summary>Takes every key and pad event.</summary>
    /// <remarks>
    /// <para>Purpose: Enter, the arrows and a pad must not reach the focused button under the splash. The mouse is stopped by the screen instead, so the layers above still get it.</para>
    /// <para>When to use: Called by the engine before the interface sees an event.</para>
    /// <para>Expected outcome: The event is marked handled. Closing the window is a notification and still works.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The event.</param>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey or InputEventJoypadButton or InputEventJoypadMotion)
        {
            GetViewport().SetInputAsHandled();
        }
    }
}
