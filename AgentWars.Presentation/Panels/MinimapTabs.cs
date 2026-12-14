using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>What the minimap's tabs have chosen.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>mapModeTabs.ts</c>: four layer tabs that each turn one layer on or off, a Legend tab that opens the legend, and a toggle that shows or hides the whole row. The row starts hidden, Control starts on and the others start off. Hiding the row closes the legend, because the legend's tab goes with it.</para>
/// <para>When to use: The client keeps one for its whole life, so the choices last from one match to the next and are never saved.</para>
/// <para>Expected outcome: The state of the row, the legend and the layers, with <see cref="Changed"/> raised after each change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MinimapTabs
{
    /// <summary>Raised after any change.</summary>
    public event Action? Changed;

    /// <summary>The layers that the four layer tabs chose.</summary>
    /// <remarks>
    /// <para>Purpose: The map draws from them.</para>
    /// <para>When to use: Each frame, by the map.</para>
    /// <para>Expected outcome: Control on and the rest off at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public InspectionLayers Layers { get; private set; } = InspectionLayers.Default;

    /// <summary>Whether the row of tabs shows.</summary>
    /// <remarks>
    /// <para>Purpose: The toggle on the overview's lower-left corner flips it.</para>
    /// <para>When to use: When the panel is laid out.</para>
    /// <para>Expected outcome: False at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RowShown { get; private set; }

    /// <summary>Whether the legend is open.</summary>
    /// <remarks>
    /// <para>Purpose: The Legend tab flips it, and hiding the row closes it.</para>
    /// <para>When to use: When the legend is shown.</para>
    /// <para>Expected outcome: False at the start, and never true while the row is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool LegendOpen { get; private set; }

    /// <summary>Tells whether a tab reads as pressed.</summary>
    /// <remarks>
    /// <para>Purpose: A tab is pressed exactly while its layer is on, or the legend is open.</para>
    /// <para>When to use: When the row is drawn.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a tab.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public bool IsPressed(MinimapTab tab) => tab switch
    {
        MinimapTab.Weather => Layers.Weather,
        MinimapTab.Tech => Layers.Tech,
        MinimapTab.Control => Layers.Control,
        MinimapTab.Production => Layers.Production,
        MinimapTab.Legend => LegendOpen,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, "Not a tab."),
    };

    /// <summary>Presses a tab.</summary>
    /// <remarks>
    /// <para>Purpose: A layer tab flips its layer and no other. Legend opens or closes the legend.</para>
    /// <para>When to use: When a tab is clicked.</para>
    /// <para>Expected outcome: The tab reads the other way, and <see cref="Changed"/> is raised.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a tab.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public void Toggle(MinimapTab tab)
    {
        switch (tab)
        {
            case MinimapTab.Weather:
                Layers = Layers with { Weather = !Layers.Weather };
                break;
            case MinimapTab.Tech:
                Layers = Layers with { Tech = !Layers.Tech };
                break;
            case MinimapTab.Control:
                Layers = Layers with { Control = !Layers.Control };
                break;
            case MinimapTab.Production:
                Layers = Layers with { Production = !Layers.Production };
                break;
            case MinimapTab.Legend:
                LegendOpen = !LegendOpen;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(tab), tab, "Not a tab.");
        }

        Changed?.Invoke();
    }

    /// <summary>Shows or hides the row of tabs.</summary>
    /// <remarks>
    /// <para>Purpose: Hiding the row also closes the legend, which would otherwise have no control on the screen to close it. The layers stay as they were.</para>
    /// <para>When to use: When the toggle on the overview's lower-left corner is clicked.</para>
    /// <para>Expected outcome: The row shows or hides, and <see cref="Changed"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">Whether the row shows.</param>
    public void SetRowShown(bool shown)
    {
        RowShown = shown;
        if (!shown)
        {
            LegendOpen = false;
        }

        Changed?.Invoke();
    }

    /// <summary>Gives the label of a tab.</summary>
    /// <remarks>
    /// <para>Purpose: The word under the tab's icon.</para>
    /// <para>When to use: When the row is built.</para>
    /// <para>Expected outcome: Weather, Tech, Control, Production or Legend.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public static string LabelOf(MinimapTab tab) => tab.ToString();

    /// <summary>Gives the control tip of a tab.</summary>
    /// <remarks>
    /// <para>Purpose: Each tab has its own sentence.</para>
    /// <para>When to use: When the row is built.</para>
    /// <para>Expected outcome: The tip kind.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a tab.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public static ControlTipKind TipOf(MinimapTab tab) => tab switch
    {
        MinimapTab.Weather => ControlTipKind.MapModeWeather,
        MinimapTab.Tech => ControlTipKind.MapModeTech,
        MinimapTab.Control => ControlTipKind.MapModeControl,
        MinimapTab.Production => ControlTipKind.MapModeProduction,
        MinimapTab.Legend => ControlTipKind.MapLegend,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, "Not a tab."),
    };
}
