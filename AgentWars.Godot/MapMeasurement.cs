using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Logging;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot;

/// <summary>Measures the frame times of four views of the loaded map.</summary>
/// <remarks>
/// <para>Purpose: Sets the window to borderless at exactly 1,920 by 1,080 with V-Sync and the frame cap off, and refuses to measure when the viewport has another size. Then, for each of four views (wide, middle, close and closest at the steep hex), it waits 60 frames and until no map detail is loading, then and records the time of every frame for 5 seconds from the engine clock while the camera pans and turns slowly. It writes the settings, the graphics card, the viewport and the <see cref="FrameTimeSummary"/> of each view as JSON and quits. On the global map, wide is the widest zoom that the camera allows. On a region or a battle it is the whole map.</para>
/// <para>When to use: Started by <see cref="MapLaunchActions"/> for the <c>measure=</c> option.</para>
/// <para>Expected outcome: A JSON file, and the exit code 0 even when a view misses the target, because the numbers are the result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class MapMeasurement : Node
{
    /// <summary>The viewport width that a measurement needs.</summary>
    /// <remarks>
    /// <para>Purpose: Frame times only compare at one size.</para>
    /// <para>When to use: By <see cref="_Ready"/> and <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 1920.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Width = 1920;

    /// <summary>The viewport height that a measurement needs.</summary>
    /// <remarks>
    /// <para>Purpose: Frame times only compare at one size.</para>
    /// <para>When to use: By <see cref="_Ready"/> and <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 1080.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Height = 1080;

    /// <summary>The frames to wait before a view is recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Lets shaders, shadows and the first draws settle.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int WarmupFrames = 60;

    /// <summary>The name of the node group that holds every node that is still loading map details.</summary>
    /// <remarks>
    /// <para>Purpose: A picture or a recording must not start while lines or names are still being read, because they would pop in halfway. A layer joins the group when it starts a load and leaves it when the load is drawn.</para>
    /// <para>When to use: By the measurement and the screenshot, which wait while the group has a node.</para>
    /// <para>Expected outcome: <c>map-details-loading</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LoadingGroup = "map-details-loading";

    /// <summary>The seconds that a view is recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Five seconds are about 300 frames at 60 per second, or many more when faster.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double RecordSeconds = 5.0;

    /// <summary>The views, each with the name that goes in the result and the command that moves the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Wide, middle, close and closest at the steep hex, as the map view defines them. Closest is where the detail view shows.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Four entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Name, string Command)[] Views = [("wide", "widest"), ("middle", "middle"), ("close", "steep"), ("closest", "steep-closest")];

    /// <summary>The options of the JSON writer.</summary>
    /// <remarks>
    /// <para>Purpose: Indented output that a person can read, made once.</para>
    /// <para>When to use: By <see cref="Finish"/>.</para>
    /// <para>Expected outcome: Indentation on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>The summaries of the views measured so far.</summary>
    /// <remarks>
    /// <para>Purpose: Written to the result.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: One entry per finished view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, object> _results = [];

    /// <summary>The frame times of the view being recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Input of <see cref="FrameTimeSummary.Of"/>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Empty between views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<double> _times = [];

    /// <summary>The index of the view being measured.</summary>
    /// <remarks>
    /// <para>Purpose: Walks through <see cref="Views"/>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Starts at -1, before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _index = -1;

    /// <summary>The frames waited in the current warm-up.</summary>
    /// <remarks>
    /// <para>Purpose: Counts to <see cref="WarmupFrames"/>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Reset for each view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _warmed;

    /// <summary>The engine time when recording began, in microseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the recording after <see cref="RecordSeconds"/>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Zero while warming up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ulong _started;

    /// <summary>The engine time of the last frame in microseconds.</summary>
    /// <remarks>
    /// <para>Purpose: A frame's time is the difference.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Zero before the first frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ulong _last;

    /// <summary>The milliseconds from the engine start to the first drawn map.</summary>
    /// <remarks>
    /// <para>Purpose: The start-up time, which has no target and is only reported.</para>
    /// <para>When to use: Written to the result.</para>
    /// <para>Expected outcome: Set when the map is loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ulong _startupMilliseconds;

    /// <summary>The milliseconds that the busy load may take to stop.</summary>
    /// <remarks>
    /// <para>Purpose: A load that does not stop must not hang the program.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 5,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const ulong StopWaitMilliseconds = 5000;

    /// <summary>The counters of the busy load when the recording began.</summary>
    /// <remarks>
    /// <para>Purpose: The view's counts are the difference to the counters at its end.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Set when a recording begins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (long Calls, long Saves, long Failures) _countsAtStart;

    /// <summary>Whether the result is waiting for the busy load to stop.</summary>
    /// <remarks>
    /// <para>Purpose: The load is asked to stop first, and the result is written once it has stopped or the wait is over.</para>
    /// <para>When to use: By <see cref="Finish"/> and <see cref="_Process"/>.</para>
    /// <para>Expected outcome: False until the measurement ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _stopping;

    /// <summary>The reason that nothing was measured, kept while the load stops.</summary>
    /// <remarks>
    /// <para>Purpose: Written to the result once the load has stopped.</para>
    /// <para>When to use: By <see cref="Finish"/> and <see cref="Write"/>.</para>
    /// <para>Expected outcome: Null when the measurement ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string? _refusal;

    /// <summary>The engine time when the load was asked to stop, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the wait after <see cref="StopWaitMilliseconds"/>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Zero until <see cref="Finish"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ulong _stopStarted;

    /// <summary>The map view that is measured.</summary>
    /// <remarks>
    /// <para>Purpose: Reports that it is loaded and takes the camera commands.</para>
    /// <para>When to use: Set by <see cref="MapLaunchActions"/>.</para>
    /// <para>Expected outcome: A map view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IMeasuredScreen View { get; init; } = null!;

    /// <summary>The launch options of this run.</summary>
    /// <remarks>
    /// <para>Purpose: Their settings go into the result.</para>
    /// <para>When to use: Set by <see cref="MapLaunchActions"/>.</para>
    /// <para>Expected outcome: The parsed options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapLaunchOptions Options { get; init; } = new();

    /// <summary>The file that receives the result.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement's output path.</para>
    /// <para>When to use: Set by <see cref="MapLaunchActions"/>.</para>
    /// <para>Expected outcome: A path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string File { get; init; } = string.Empty;

    /// <summary>The model calls and saves that run during the measurement, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the measurement show what a model call and a save cost a frame.</para>
    /// <para>When to use: Set by <see cref="MapLaunchActions"/> for the <c>busy=</c> option.</para>
    /// <para>Expected outcome: Null, or a load that has started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapBusyLoad? Load { get; init; }

    /// <summary>Sets the window up for a measurement.</summary>
    /// <remarks>
    /// <para>Purpose: Borderless at 1,920 by 1,080, with V-Sync and the frame cap off.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The window changes. The size is checked later, when the map is loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Engine.MaxFps = 0;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
        DisplayServer.WindowSetSize(new Vector2I(Width, Height));
        DisplayServer.WindowSetPosition(Vector2I.Zero);
    }

    /// <summary>Stops the busy load when the node leaves the tree.</summary>
    /// <remarks>
    /// <para>Purpose: A load must not outlive the program, because it holds a file and a folder.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A load that did not stop in time is cancelled, and everything is released on the thread pool. The main thread does not wait for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => _ = Load?.DisposeAsync().AsTask();

    /// <summary>Runs the measurement one frame at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for the map, then walks through the views: move the camera, warm up, record, summarize.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The result is written and the program quits after the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame, which Godot caps and this method ignores.</param>
    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        double milliseconds = _last == 0 ? 0.0 : (now - _last) / 1000.0;
        _last = now;
        if (_stopping)
        {
            if (Load is null || Load.IsFinished || Time.GetTicksMsec() - _stopStarted >= StopWaitMilliseconds)
            {
                Write();
            }

            return;
        }

        if (View.HasFailed)
        {
            Finish("The map or battle could not be loaded, so nothing was measured.");
            return;
        }

        if (!View.IsLoaded)
        {
            return;
        }

        if (Load is { IsReady: false })
        {
            if (Load.Problem is string problem)
            {
                Finish($"The busy load could not be set up: {problem}");
            }

            return;
        }

        if (_index < 0)
        {
            _startupMilliseconds = Time.GetTicksMsec();
            Vector2I size = (Vector2I)GetViewport().GetVisibleRect().Size;
            if (size != new Vector2I(Width, Height))
            {
                Finish($"The viewport is {size.X} by {size.Y}, not {Width} by {Height}, so nothing was measured.");
                return;
            }

            BeginView(0);
            return;
        }

        if (_warmed < WarmupFrames)
        {
            _warmed++;
            return;
        }

        if (_started == 0)
        {
            if (GetTree().GetFirstNodeInGroup(LoadingGroup) is not null)
            {
                return;
            }

            _started = now;
            _countsAtStart = Load?.Counts ?? default;
            Press(true);
            return;
        }

        _times.Add(milliseconds);
        View.Camera.Nudge(0.01, 0.005);
        if ((now - _started) / 1e6 >= RecordSeconds)
        {
            Press(false);
            FrameTimeSummary summary = FrameTimeSummary.Of(_times);
            _results[Views[_index].Name] = new { frames = summary.Count, average_ms = summary.AverageMilliseconds, p99_ms = summary.Percentile99Milliseconds, worst_ms = summary.WorstMilliseconds, rotation_degrees = View.Camera.Pose.RotationDegrees, busy = BusyCounts() };
            _times.Clear();
            if (_index + 1 < Views.Length)
            {
                BeginView(_index + 1);
            }
            else
            {
                Finish(null);
            }
        }
    }

    /// <summary>Starts a view.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the camera and starts the warm-up.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: The camera is at the view and the counters are reset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The view's index.</param>
    private void BeginView(int index)
    {
        _index = index;
        _warmed = 0;
        _started = 0;
        _times.Clear();
        View.OnCommand(Views[index].Command);
    }

    /// <summary>Holds or releases the E key for the camera's turn.</summary>
    /// <remarks>
    /// <para>Purpose: The camera turns while E is held, which is a slow turn and new ground in view.</para>
    /// <para>When to use: At the start and the end of a recording.</para>
    /// <para>Expected outcome: The engine's key state changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="down">Whether the key is held.</param>
    private static void Press(bool down)
    {
        var key = new InputEventKey { Keycode = Key.E, PhysicalKeycode = Key.E, Pressed = down };
        Input.ParseInputEvent(key);
        GC.KeepAlive(key);
    }

    /// <summary>Counts what the busy load did during the recording of the current view.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the load really ran while the frames were timed.</para>
    /// <para>When to use: When a view's summary is made.</para>
    /// <para>Expected outcome: The calls, saves and failures since the recording began, or null without a load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private object? BusyCounts()
    {
        if (Load is null)
        {
            return null;
        }

        (long calls, long saves, long failures) = Load.Counts;
        return new { calls = calls - _countsAtStart.Calls, saves = saves - _countsAtStart.Saves, failures = failures - _countsAtStart.Failures };
    }

    /// <summary>Ends the measurement.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the busy load, if any, to stop and lets <see cref="_Process"/> write the result once the load has stopped, or after 5 seconds.</para>
    /// <para>When to use: After the last view, or when nothing can be measured.</para>
    /// <para>Expected outcome: The load stops and the result is written soon after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refusal">The reason that nothing was measured, or null.</param>
    private void Finish(string? refusal)
    {
        _refusal = refusal;
        _stopping = true;
        _stopStarted = Time.GetTicksMsec();
        Load?.Stop();
    }

    /// <summary>Writes the result and quits.</summary>
    /// <remarks>
    /// <para>Purpose: The settings, the card, the viewport, the start-up time, the memory and each view's summary as JSON with invariant numbers.</para>
    /// <para>When to use: After <see cref="Finish"/>, once the busy load has stopped.</para>
    /// <para>Expected outcome: The file exists and the program quits, or an error is logged and it quits with code 1 when the file cannot be written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Write()
    {
        SetProcess(false);
        var result = new
        {
            refusal = _refusal,
            map = Options.MapId,
            match = Options.Match is not null,
            loaded = Options.Load is not null,
            recording = Options.Recording is not null,
            sides = Options.Match is not null ? Options.Sides : (int?)null,
            observe = Options.Match is not null ? Options.Observe : (bool?)null,
            projection = "miller",
            relief = Options.Relief,
            battle = Options.Battle,
            busy = Options.Busy is not null,
            viewport = new { width = (int)GetViewport().GetVisibleRect().Size.X, height = (int)GetViewport().GetVisibleRect().Size.Y },
            vsync = DisplayServer.WindowGetVsyncMode().ToString(),
            msaa = GetViewport().Msaa3D.ToString(),
            graphics_card = RenderingServer.GetVideoAdapterName(),
            startup_ms = _startupMilliseconds,
            static_memory_mb = OS.GetStaticMemoryUsage() / 1048576.0,
            working_set_mb = Process.GetCurrentProcess().WorkingSet64 / 1048576.0,
            views = _results,
        };
        string json = JsonSerializer.Serialize(result, JsonOptions).Replace("\r\n", "\n", StringComparison.Ordinal);
        try
        {
            System.IO.File.WriteAllText(File, json + "\n");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // Without this the program would stay open, and a script that waits for it would hang.
            GameLog.Error(problem, "The measurement could not be written to {0}", File);
            ProgramExit.Quit(this, 1);
            return;
        }

        GameLog.Info("Measurement written to {0}: {1}", File, string.Create(CultureInfo.InvariantCulture, $"{_results.Count} views"));
        ProgramExit.Quit(this);
    }
}
