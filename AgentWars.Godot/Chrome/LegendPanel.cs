using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The terrain legend that the Legend tab opens.</summary>
/// <remarks>
/// <para>Purpose: Names the terrain kinds and the three overlays with their chips, as the reference's legend does, in 11 px text on the console's panel color. It has no list of map themes, because the Map palette setting picks the palette, and the chips follow it at once.</para>
/// <para>When to use: The minimap panel adds one and shows it while its tab is pressed.</para>
/// <para>Expected outcome: A panel as wide as its widest row, drawn above the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LegendPanel : PanelContainer
{
    /// <summary>Builds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each entry of <see cref="TerrainLegend"/>.</para>
    /// <para>When to use: Once, by the minimap panel.</para>
    /// <para>Expected outcome: A hidden panel with eleven rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LegendPanel()
    {
        Name = "Legend";
        Visible = false;
        TopLevel = true;
        MouseFilter = MouseFilterEnum.Stop;
        var box = new StyleBoxFlat
        {
            BgColor = ChromeTheme.ToColor(ChromeColors.Panel),
            BorderColor = ChromeTheme.ToColor(ChromeColors.Border),
            ContentMarginLeft = 8f,
            ContentMarginRight = 8f,
            ContentMarginTop = 6f,
            ContentMarginBottom = 4f,
        };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(2);
        AddThemeStyleboxOverride("panel", box);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        RgbColor tick = SeatPalettes.Of(new SeatId(1)).Map;
        foreach (LegendRow row in TerrainLegend.Rows)
        {
            var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 6);
            var chip = new LegendChip(row, tick) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            _chips.Add(chip);
            line.AddChild(chip);
            var label = new Label { Text = row.Label, MouseFilter = MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", 11);
            label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Text));
            line.AddChild(label);
            column.AddChild(line);
        }

        AddChild(column);
    }

    /// <summary>The chips, which are drawn again when the map palette changes.</summary>
    private readonly List<LegendChip> _chips = [];

    /// <summary>Listens for the palette while the panel is in the tree.</summary>
    private Terrain.PaletteWatch? _paletteWatch;

    /// <summary>Starts following the map palette.</summary>
    /// <remarks>
    /// <para>Purpose: The chips read the palette when they draw, so a new palette needs a new drawing.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Every chip redraws once for each palette change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _EnterTree()
    {
        _paletteWatch?.Dispose();
        _paletteWatch = new Terrain.PaletteWatch("Legend", () => _chips.ForEach(static chip => chip.QueueRedraw()));
    }

    /// <summary>Stops following the map palette.</summary>
    /// <remarks>
    /// <para>Purpose: A freed panel must not be redrawn.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: No redraw after this call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree()
    {
        _paletteWatch?.Dispose();
        _paletteWatch = null;
    }
}
