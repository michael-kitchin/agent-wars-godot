using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot;

/// <summary>A temporary panel for trying the map's settings.</summary>
/// <remarks>
/// <para>Purpose: Lets the user switch the map and projection, change the relief, open and close a battle, jump to test places and read the frame time. It is temporary: the real screens replace it, and nothing it does is saved. It raises C# events and holds no rules, and <see cref="MapView"/> acts on them.</para>
/// <para>When to use: <see cref="MapView"/> adds it to its canvas layer. Call <see cref="Update"/> after a change of state.</para>
/// <para>Expected outcome: A panel in the top left corner under the loading message. A click on the panel does not reach the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class MapTestPanel : PanelContainer
{
    /// <summary>The longest relief factor that the slider offers.</summary>
    /// <remarks>
    /// <para>Purpose: The user can look for a better Default value from 1 to 60.</para>
    /// <para>When to use: By <see cref="MapTestPanel"/>.</para>
    /// <para>Expected outcome: 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MaxFactor = 60.0;

    /// <summary>The seconds of frame times that the panel summarizes.</summary>
    /// <remarks>
    /// <para>Purpose: The average and worst frame time of the last second.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double WindowSeconds = 1.0;

    /// <summary>The frame times of the last second with the engine clock time of each frame.</summary>
    /// <remarks>
    /// <para>Purpose: Godot caps <c>delta</c>, so the panel takes the time between frames from <c>Time.GetTicksUsec</c>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: At most a second of frames.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Queue<(ulong Tick, double Milliseconds)> _frames = new();

    /// <summary>The time of the last frame in microseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The next frame's time is the difference.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Zero before the first frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ulong _lastTick;

    /// <summary>The controls that a map load or a battle turns off.</summary>
    /// <remarks>
    /// <para>Purpose: Disabled while a map loads, and the map controls while a battle is open.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Filled in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<BaseButton> _all = [];

    /// <summary>The map picker.</summary>
    /// <remarks>
    /// <para>Purpose: Global or Western Europe.</para>
    /// <para>When to use: By <see cref="_Ready"/> and <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OptionButton _map = null!;

    /// <summary>The projection picker.</summary>
    /// <remarks>
    /// <para>Purpose: Miller or Web Mercator.</para>
    /// <para>When to use: By <see cref="_Ready"/> and <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OptionButton _projection = null!;

    /// <summary>The relief picker.</summary>
    /// <remarks>
    /// <para>Purpose: Off, Default or High.</para>
    /// <para>When to use: By <see cref="_Ready"/> and <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private OptionButton _relief = null!;

    /// <summary>The slider for the Default relief value.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the user look for a better number. It changes the ground now and saves nothing.</para>
    /// <para>When to use: By <see cref="_Ready"/> and <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HSlider _slider = null!;

    /// <summary>The label of the relief number in use.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the factor of the ground now.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _reliefText = null!;

    /// <summary>The label of the frame time.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the average, the worst time and the rate of the last second.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: Set in <see cref="_Ready"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Label _frameText = null!;

    /// <summary>Whether a change comes from the panel itself.</summary>
    /// <remarks>
    /// <para>Purpose: Setting a picker or the slider in <see cref="Update"/> must not raise its event again.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: False except inside <see cref="Update"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _updating;

    /// <summary>Raised when the user picks another map or projection.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MapView"/> loads the map again.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The map ID and the projection name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string, string>? MapChanged;

    /// <summary>Raised when the user picks a relief setting.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MapView"/> applies it at once.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReliefExaggeration>? ReliefChanged;

    /// <summary>Raised when the user moves the slider.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MapView"/> applies the number to the ground now.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: A factor from 1 to 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<double>? FactorChanged;

    /// <summary>Raised for Open battle, Back to map and the Go to buttons.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MapView"/> acts on the named command: battle, back, steep, flat, meridian or widest.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The command name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? Commanded;

    /// <summary>Builds the controls.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the panel in code, so that no scene must be kept in step.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A panel with every control from the plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Position = new Vector2(16f, 72f);
        var box = new VBoxContainer();
        AddChild(box);
        _map = Picker(box, "Map", ["Global", "Western Europe"], () => MapChanged?.Invoke(MapId, ProjectionName));
        _projection = Picker(box, "Projection", ["Miller", "Web Mercator"], () => MapChanged?.Invoke(MapId, ProjectionName));
        _relief = Picker(box, "Relief", ["Off", "Default", "High"], () => ReliefChanged?.Invoke(Setting));
        _relief.Select(1);
        _reliefText = new Label();
        box.AddChild(_reliefText);
        _slider = new HSlider { MinValue = 1, MaxValue = MaxFactor, Step = 0.5, Value = 10, CustomMinimumSize = new Vector2(220f, 0f) };
        _slider.ValueChanged += value =>
        {
            if (!_updating)
            {
                FactorChanged?.Invoke(value);
            }
        };
        box.AddChild(_slider);
        _all.Add(Command(box, "Open battle on the selected hex", "battle"));
        _all.Add(Command(box, "Back to map", "back"));
        foreach ((string text, string name) in new[] { ("Go to steep hex", "steep"), ("Go to flat hex", "flat"), ("Go to 180 degree meridian", "meridian"), ("Go to widest view", "widest") })
        {
            _all.Add(Command(box, text, name));
        }

        _frameText = new Label();
        box.AddChild(_frameText);
        box.AddChild(new Label { Text = "Drag, wheel, Q and E, Home, click" });
    }

    /// <summary>Records the time of each frame and shows the summary.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one second of times from the engine clock and shows their average, worst time and rate.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The frame label shows the last second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame, which Godot caps and this method ignores.</param>
    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        if (_lastTick != 0)
        {
            _frames.Enqueue((now, (now - _lastTick) / 1000.0));
        }

        _lastTick = now;
        while (_frames.Count > 0 && (now - _frames.Peek().Tick) / 1e6 > WindowSeconds)
        {
            _ = _frames.Dequeue();
        }

        FrameTimeSummary summary = FrameTimeSummary.Of([.. _frames.Select(frame => frame.Milliseconds)]);
        _frameText.Text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Frame: average {summary.AverageMilliseconds:F1} ms, worst {summary.WorstMilliseconds:F1} ms, {summary.FramesPerSecond:F0} per second");
    }

    /// <summary>Shows the options that the map started with.</summary>
    /// <remarks>
    /// <para>Purpose: The pickers match a start with <c>map=</c>, <c>projection=</c> or <c>relief=</c> without raising their events.</para>
    /// <para>When to use: Once, after <see cref="MapView"/> reads its options.</para>
    /// <para>Expected outcome: The pickers show the options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    public void ShowOptions(MapLaunchOptions options)
    {
        _map.Select(options.MapId == "western_europe" ? 1 : 0);
        _projection.Select(options.Projection == "mercator" ? 1 : 0);
        _relief.Select(options.Relief switch { "off" => 0, "high" => 2, _ => 1 });
    }

    /// <summary>Shows the state of the map and turns controls on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Disables everything while a map loads, the map and projection pickers while a battle is open, Open battle outside a battle, and Back to map in one.</para>
    /// <para>When to use: Each frame, or after a change.</para>
    /// <para>Expected outcome: The controls match the state, and the relief label names the number in use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loading">Whether a map or battle is loading.</param>
    /// <param name="inBattle">Whether a battle is open.</param>
    /// <param name="hasSelection">Whether a hex is selected.</param>
    /// <param name="factor">The relief factor in use.</param>
    /// <param name="wraps">Whether the map wraps, so that a meridian exists.</param>
    public void Update(bool loading, bool inBattle, bool hasSelection, double factor, bool wraps)
    {
        _updating = true;
        _slider.Value = factor;
        _updating = false;
        _reliefText.Text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Relief factor in use: {factor:F1}");
        _map.Disabled = loading || inBattle;
        _projection.Disabled = loading || inBattle;
        _relief.Disabled = loading;
        _slider.Editable = !loading;
        foreach (BaseButton button in _all)
        {
            bool enabled = button.Name.ToString() switch
            {
                "battle" => !loading && !inBattle && hasSelection,
                "back" => !loading && inBattle,
                "meridian" => !loading && !inBattle && wraps,
                "steep" or "flat" => !loading && !inBattle,
                _ => !loading,
            };
            button.Disabled = !enabled;
        }
    }

    /// <summary>The map ID that the picker shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the map for <see cref="MapChanged"/>.</para>
    /// <para>When to use: By the events.</para>
    /// <para>Expected outcome: global or western_europe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string MapId => _map.Selected == 1 ? "western_europe" : "global";

    /// <summary>The projection name that the picker shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the projection for <see cref="MapChanged"/>.</para>
    /// <para>When to use: By the events.</para>
    /// <para>Expected outcome: miller or mercator.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string ProjectionName => _projection.Selected == 1 ? "mercator" : "miller";

    /// <summary>The relief setting that the picker shows.</summary>
    /// <remarks>
    /// <para>Purpose: Names the setting for <see cref="ReliefChanged"/>.</para>
    /// <para>When to use: By the events.</para>
    /// <para>Expected outcome: The setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ReliefExaggeration Setting => _relief.Selected switch { 0 => ReliefExaggeration.Off, 2 => ReliefExaggeration.High, _ => ReliefExaggeration.Default };

    /// <summary>Adds a labelled picker.</summary>
    /// <remarks>
    /// <para>Purpose: A row of a label and an option button that calls a handler on a change.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: The picker, added under the box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The container.</param>
    /// <param name="title">The label.</param>
    /// <param name="items">The choices.</param>
    /// <param name="changed">The handler for a change by the user.</param>
    private OptionButton Picker(VBoxContainer box, string title, string[] items, Action changed)
    {
        var row = new HBoxContainer();
        row.AddChild(new Label { Text = title, CustomMinimumSize = new Vector2(90f, 0f) });
        var picker = new OptionButton { Name = title };
        foreach (string item in items)
        {
            picker.AddItem(item);
        }

        picker.ItemSelected += _ =>
        {
            if (!_updating)
            {
                changed();
            }
        };
        row.AddChild(picker);
        box.AddChild(row);
        return picker;
    }

    /// <summary>Adds a button that raises <see cref="Commanded"/>.</summary>
    /// <remarks>
    /// <para>Purpose: One button for one command name.</para>
    /// <para>When to use: By <see cref="_Ready"/>.</para>
    /// <para>Expected outcome: The button, named by the command, added under the box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The container.</param>
    /// <param name="text">The button text.</param>
    /// <param name="name">The command name.</param>
    private Button Command(VBoxContainer box, string text, string name)
    {
        var button = new Button { Text = text, Name = name };
        button.Pressed += () => Commanded?.Invoke(name);
        box.AddChild(button);
        return button;
    }
}
