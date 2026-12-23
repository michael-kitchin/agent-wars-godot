using Godot;

namespace AgentWars.Godot.Chrome.Progress;

/// <summary>A bar and a spinner that show over the map area.</summary>
/// <remarks>
/// <para>Purpose: Machine work that belongs to the map, such as loading its lines and names or opening a battle, has no panel of its own, so its feedback goes over the map: a bar at the top center, below the top bar, and a spinner in the middle. It sits under the interface layer, so panels and dialogs draw over it, and it takes no mouse.</para>
/// <para>When to use: A map or a battle loader adds one, and reports when its work starts and ends.</para>
/// <para>Expected outcome: Nothing shows until the work has run for more than 2 seconds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapAreaWork : CanvasLayer
{
    /// <summary>How far below the top of the window the bar sits, below the top bar.</summary>
    private const float BarTop = 72f;

    /// <summary>The bar's width.</summary>
    private const float BarWidth = 240f;

    /// <summary>The bar's height.</summary>
    private const float BarHeight = 10f;

    /// <summary>The bar for work that cannot be measured.</summary>
    private readonly WorkBar _bar = new(BarWidth, BarHeight) { Name = "MapAreaBar" };

    /// <summary>The spinner for short work.</summary>
    private readonly WorkSpinner _spinner = new(WorkSpinner.PanelSize) { Name = "MapAreaSpinner" };

    /// <summary>Makes the layer under the interface.</summary>
    /// <remarks>
    /// <para>Purpose: Lays the bar and the spinner out.</para>
    /// <para>When to use: Once, by the owner.</para>
    /// <para>Expected outcome: A layer with two hidden parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapAreaWork()
    {
        Name = "MapAreaWork";
        Layer = 0;
        var root = new Control { Name = "MapAreaWorkRoot", MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _bar.OffsetLeft = -BarWidth / 2f;
        _bar.OffsetRight = BarWidth / 2f;
        _bar.OffsetTop = BarTop;
        _bar.OffsetBottom = BarTop + BarHeight;
        _spinner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _spinner.OffsetLeft = -WorkSpinner.PanelSize / 2f;
        _spinner.OffsetRight = WorkSpinner.PanelSize / 2f;
        _spinner.OffsetTop = -WorkSpinner.PanelSize / 2f;
        _spinner.OffsetBottom = WorkSpinner.PanelSize / 2f;
        root.AddChild(_bar);
        root.AddChild(_spinner);
        AddChild(root);
    }

    /// <summary>Says whether work that cannot be measured is running.</summary>
    /// <remarks>
    /// <para>Purpose: Lengthy work, such as the map's lines and names, gets the bar.</para>
    /// <para>When to use: When the work starts or ends.</para>
    /// <para>Expected outcome: The bar flows after 2 seconds of work, and is hidden otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="running">True while the work runs.</param>
    public void TrackBar(bool running) => _bar.Track(running);

    /// <summary>Says whether short work is running.</summary>
    /// <remarks>
    /// <para>Purpose: Work that passes 2 seconds but not 10, such as opening a battle, gets the spinner.</para>
    /// <para>When to use: When the work starts or ends.</para>
    /// <para>Expected outcome: The spinner turns after 2 seconds of work, and is hidden otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="running">True while the work runs.</param>
    public void TrackSpinner(bool running) => _spinner.Track(running);
}
