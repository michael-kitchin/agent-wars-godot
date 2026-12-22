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
    public override void _Ready()
    {
        _diagnostics = ClientDiagnostics.Start();
        GameLog.Info("Agent Wars client ready with {0}", typeof(ConsoleLogSink).Assembly.GetName().Name);
        MapLaunchOptions options = MapLaunchOptions.Parse(OS.GetCmdlineUserArgs());
        ChoosePalette(options);
        PlaceWindow(options);
        Node screen = options.OpensMapProof ? GD.Load<PackedScene>("res://MapView.tscn").Instantiate() : new GameClient { Name = "GameClient" };
        AddChild(new ProgramExit(screen));
        AddChild(screen);

        if (options.Screenshot is null && options.Measure is null)
        {
            var problems = new CanvasLayer { Name = "Problems", Layer = 90 };
            problems.AddChild(new ProblemNotice { Name = "ProblemNotice", Errors = _diagnostics.Errors });
            AddChild(problems);
        }
    }

    /// <summary>Fixes the map palette for this run, before anything is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The map's colors are read by shaders, caches and the minimap as they are made, so the one palette must be chosen first. The default is the current palette and needs no choice.</para>
    /// <para>When to use: Once, when the client starts, before the first screen is added.</para>
    /// <para>Expected outcome: The palette that <c>palette=</c> named is in force, with one Info line when it is not the current one.</para>
    /// <para>Exceptions: None. A palette that is refused because something was drawn first is logged as an error and the run goes on with the one in force.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    private static void ChoosePalette(MapLaunchOptions options)
    {
        if (ReferenceEquals(options.Palette, MapPalettes.Current))
        {
            return;
        }

        try
        {
            MapPaletteChoice.Process.Choose(options.Palette);
            GameLog.Info("Map palette: {0}", options.Palette.Name);
        }
        catch (InvalidOperationException exception)
        {
            GameLog.Error(exception, "The map palette {0} could not be chosen", options.Palette.Name);
        }
    }

    /// <summary>Gives the window its opening size and its smallest size.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the window like the reference's. A size that the engine's own options gave is kept, and so is the fixed size of a picture or a measurement, so those stay comparable between machines.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: A centered window at three quarters of the work area. Nothing happens without a display.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    private void PlaceWindow(MapLaunchOptions options)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        Window window = GetWindow();
        window.MinSize = new Vector2I(OpeningWindow.MinimumWidth, OpeningWindow.MinimumHeight);
        var standard = new Vector2I(ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32(), ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32());
        if (options.Screenshot is not null || options.Measure is not null || window.Mode != Window.ModeEnum.Windowed || window.Size != standard)
        {
            return;
        }

        Rect2I area = DisplayServer.ScreenGetUsableRect(DisplayServer.GetPrimaryScreen());
        var opening = OpeningWindow.For(area.Position.X, area.Position.Y, area.Size.X, area.Size.Y);
        window.Size = new Vector2I(opening.Width, opening.Height);
        window.Position = new Vector2I(opening.X, opening.Y);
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
