using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using Godot;

namespace AgentWars.Godot;

/// <summary>Root node of the client's main scene.</summary>
/// <remarks>
/// <para>Purpose: Sets up logging, logs that the client is ready, which the load check reads, and adds the map proof or the game from the launch options. Naming a host type here makes the engine load the whole host assembly.</para>
/// <para>When to use: It is the script on <c>Main.tscn</c>; the engine creates it.</para>
/// <para>Expected outcome: One ready line naming the host assembly.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class Main : Node3D
{
    /// <summary>The log's setup, kept to stop it when the client closes.</summary>
    private ClientDiagnostics? _diagnostics;

    /// <summary>Sets up the log, logs the ready line and adds the screens and the notice.</summary>
    /// <remarks>
    /// <para>Purpose: When the window was resized, one frame is drawn at the new size before the screen is added. The screen's start keeps the main
    /// thread busy, and until then the grown part of the window would stay black.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The screens and, outside picture and measuring runs, the problem notice are under this node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override async void _Ready()
    {
        _diagnostics = ClientDiagnostics.Start();
        GameLog.Info("Agent Wars client ready with {0}", typeof(ConsoleLogSink).Assembly.GetName().Name);
        MapLaunchOptions options = MapLaunchOptions.Parse(OS.GetCmdlineUserArgs());
        ChoosePalette(options);
        bool resized = PlaceWindow(options);
        ButtonFloor.Install(GetTree());
        Node screen = options.OpensMapProof ? GD.Load<PackedScene>("res://MapView.tscn").Instantiate() : new GameClient { Name = "GameClient" };

        // The saved Borderless or Full screen choice must be in force before the frame, or the client would resize the window again after it.
        if (screen is GameClient && !HasFixedSize(options))
        {
            resized |= ApplySavedMode();
        }

        if (resized)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!IsInstanceValid(this))
            {
                return;
            }
        }

        AddChild(new ProgramExit(screen));
        AddChild(screen);

        if (options.Screenshot is null && options.Measure is null && options.BuildTime is null)
        {
            var problems = new CanvasLayer { Name = "Problems", Layer = 90 };
            problems.AddChild(new ProblemNotice { Name = "ProblemNotice", Errors = _diagnostics.Errors });
            AddChild(problems);
        }
    }

    /// <summary>Fixes the map palette for this run, before anything is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A palette that the launch named wins over the Map palette setting for this run, and it must be in force before the first screen draws. Without <c>palette=</c> the client follows the setting instead.</para>
    /// <para>When to use: Once, when the client starts, before the first screen is added.</para>
    /// <para>Expected outcome: The palette that <c>palette=</c> named is in force, with one Info line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    private static void ChoosePalette(MapLaunchOptions options)
    {
        if (!options.PaletteGiven)
        {
            return;
        }

        MapPaletteChoice.Process.Request(options.Palette);
        GameLog.Info("Map palette: {0}", options.Palette.Name);
    }

    /// <summary>Gives the window its frame, its opening size and its smallest size.</summary>
    /// <remarks>
    /// <para>Purpose: The project starts the window as a 1 by 1 borderless one, so it first shows at its real size. A size that the engine's own options gave is kept, and a picture or a measurement gets the project's viewport size, so those stay comparable between machines.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: A framed window, centered at three quarters of the work area unless its size was given. Without a display it only takes the viewport size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    /// <returns>Whether the window was given a new size.</returns>
    private bool PlaceWindow(MapLaunchOptions options)
    {
        Window window = GetWindow();
        var standard = new Vector2I(Setting("viewport_width"), Setting("viewport_height"));
        if (DisplayServer.GetName() == "headless")
        {
            // The scenes still lay out in the project's size, not in the hidden starting one.
            window.Size = standard;
            return false;
        }

        // The engine's own --maximized and --fullscreen options must keep a sized window to go back to.
        Window.ModeEnum mode = window.Mode;
        window.Mode = Window.ModeEnum.Windowed;
        Rect2I area = DisplayServer.ScreenGetUsableRect(DisplayServer.GetPrimaryScreen());

        // A borderless window as large as the screen, as --resolution can ask for, reads as exclusive full screen. It is only a size.
        if (mode == Window.ModeEnum.ExclusiveFullscreen)
        {
            mode = Window.ModeEnum.Windowed;
        }

        // A hidden window that --maximized has filled the work area with reports the windowed mode, a row or two short of the area.
        if (mode == Window.ModeEnum.Windowed && window.Size.X == area.Size.X && Math.Abs(window.Size.Y - area.Size.Y) <= 2)
        {
            mode = Window.ModeEnum.Maximized;
        }

        bool unsized = OpeningWindow.IsStartingSize(window.Size.X, window.Size.Y) || mode == Window.ModeEnum.Maximized;
        Vector2I size = window.Size;
        Vector2I position = window.Position;
        if (unsized)
        {
            OpeningWindow opening = HasFixedSize(options)
                ? OpeningWindow.Centered(area.Position.X, area.Position.Y, area.Size.X, area.Size.Y, standard.X, standard.Y)
                : OpeningWindow.For(area.Position.X, area.Position.Y, area.Size.X, area.Size.Y);
            size = new Vector2I(opening.Width, opening.Height);
            position = new Vector2I(opening.X, opening.Y);
        }

        // The frame goes on first, because the engine takes it out of whatever size the window already has.
        window.Borderless = false;
        window.Mode = Window.ModeEnum.Windowed;
        window.Size = size;
        window.Position = position;
        window.MinSize = new Vector2I(OpeningWindow.MinimumWidth, OpeningWindow.MinimumHeight);
        window.Mode = mode;
        return unsized;
    }

    /// <summary>Reads a whole-number window size setting of the project.</summary>
    /// <remarks>
    /// <para>Purpose: The viewport size that headless runs, pictures and measurements take.</para>
    /// <para>When to use: By <see cref="PlaceWindow"/>, with a name under <c>display/window/size/</c>.</para>
    /// <para>Expected outcome: The setting's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The setting's name under <c>display/window/size/</c>.</param>
    /// <returns>The value.</returns>
    private static int Setting(string name) => ProjectSettings.GetSetting("display/window/size/" + name).AsInt32();

    /// <summary>Tells whether the run keeps the window's own size, as pictures and measurements do.</summary>
    private static bool HasFixedSize(MapLaunchOptions options) => options.Screenshot is not null || options.Measure is not null || options.BuildTime is not null;

    /// <summary>Puts the window in the saved Window mode.</summary>
    /// <remarks>
    /// <para>Purpose: The client applies the same choice when it starts, and finds the window already right.</para>
    /// <para>When to use: Before the first frame that the client waits for.</para>
    /// <para>Expected outcome: The window has the saved mode. Nothing happens without a display.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>Whether the mode changed.</returns>
    private bool ApplySavedMode()
    {
        Window window = GetWindow();
        Window.ModeEnum before = window.Mode;
        WindowModes.Apply(window, ClientSettings.Load().Current.Window);
        return window.Mode != before;
    }

    /// <summary>Silences the log when the client closes.</summary>
    /// <remarks>
    /// <para>Purpose: A match that closes on the thread pool must not write to the engine's log after the engine has gone.</para>
    /// <para>When to use: Called by the engine when the root leaves the tree, after its children.</para>
    /// <para>Expected outcome: Later log lines go nowhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => _diagnostics?.Dispose();
}
