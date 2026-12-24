using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome.Progress;

/// <summary>A bar and a spinner that show over the map area.</summary>
/// <remarks>
/// <para>Purpose: Machine work that belongs to the map, such as loading its lines and names or opening a battle, has no panel of its own, so its feedback goes over the map: a bar or a spinner in the middle of the visible map, between the window's left edge and the console and under the top bar. It sits under the interface layer, so panels and dialogs draw over it, and it takes no mouse.</para>
/// <para>When to use: A map or a battle loader adds one, and reports when its work starts and ends.</para>
/// <para>Expected outcome: Nothing shows until the work has run for more than 2 seconds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapAreaWork : CanvasLayer
{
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
        root.AddChild(_bar);
        root.AddChild(_spinner);
        AddChild(root);
    }

    /// <summary>Gives how far the map's picture is moved left by the console, in pixels, or null for none.</summary>
    /// <remarks>
    /// <para>Purpose: The visible map ends at the console, which is the window's width less twice this shift, as the map's camera works it out.</para>
    /// <para>When to use: Set once by the owner. Without it the whole window under the top bar is the area.</para>
    /// <para>Expected outcome: Read each frame that the work shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<float>? ViewShift { get; set; }

    /// <summary>Puts the bar and the spinner in the middle of the visible map.</summary>
    /// <remarks>
    /// <para>Purpose: The map can change its width while the work runs, when the console opens or folds or the window is resized.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Each part that shows is centered across and up and down in the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!_bar.Visible && !_spinner.Visible)
        {
            return;
        }

        Vector2 window = GetViewport().GetVisibleRect().Size;
        VisibleMapArea area = VisibleMapArea.Of(window.X, window.Y, window.X - (2f * (ViewShift?.Invoke() ?? 0f)), TopBar.BarHeight);
        Center(_bar, area, BarWidth, BarHeight);
        Center(_spinner, area, WorkSpinner.PanelSize, WorkSpinner.PanelSize);
    }

    /// <summary>Puts one part in the middle of the area.</summary>
    /// <param name="part">The bar or the spinner.</param>
    /// <param name="area">The visible map.</param>
    /// <param name="width">The part's width.</param>
    /// <param name="height">The part's height.</param>
    private static void Center(Control part, VisibleMapArea area, float width, float height)
    {
        (double left, double top) = WorkPlacement.Center(area, width, height);
        part.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        part.Position = new Vector2((float)left, (float)top);
        part.Size = new Vector2(width, height);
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
