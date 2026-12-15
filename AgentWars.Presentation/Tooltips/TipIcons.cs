using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Says how each tip icon is drawn.</summary>
/// <remarks>
/// <para>Purpose: The client draws the pictures, but which picture a name means, and which colors a chip has, are decided here and tested.</para>
/// <para>When to use: By the client's tip layer.</para>
/// <para>Expected outcome: The same color for a terrain chip as the map's own ground, so a chip matches the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TipIcons
{
    /// <summary>The color of the urban and rubble swatches.</summary>
    private static readonly RgbColor UrbanChip = RgbColor.FromHex("827060");

    /// <summary>Tells whether an icon is a terrain chip.</summary>
    /// <remarks>
    /// <para>Purpose: Chips are drawn as small colored boxes and the others as pictures.</para>
    /// <para>When to use: Before drawing an icon.</para>
    /// <para>Expected outcome: True for the kind chips, urban and rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    public static bool IsSwatch(TipIcon icon) => icon is >= TipIcon.SwatchWater and <= TipIcon.SwatchRubble;

    /// <summary>Gives the fill of a terrain chip.</summary>
    /// <remarks>
    /// <para>Purpose: The chip of a kind has the map's color for it. Urban is a flat brown, and rubble is hatched over its own dark red.</para>
    /// <para>When to use: When drawing a chip.</para>
    /// <para>Expected outcome: A color.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an icon that is not a chip.</para>
    /// </remarks>
    /// <param name="icon">The chip.</param>
    public static RgbColor SwatchColor(TipIcon icon) => icon switch
    {
        TipIcon.SwatchWater => TerrainPalette.ColorOf(TerrainKind.Water),
        TipIcon.SwatchCoastal => TerrainPalette.ColorOf(TerrainKind.Coastal),
        TipIcon.SwatchWetlands => TerrainPalette.ColorOf(TerrainKind.Wetlands),
        TipIcon.SwatchPlains => TerrainPalette.ColorOf(TerrainKind.Plains),
        TipIcon.SwatchForest => TerrainPalette.ColorOf(TerrainKind.Forest),
        TipIcon.SwatchMountain => TerrainPalette.ColorOf(TerrainKind.Mountain),
        TipIcon.SwatchDesert => TerrainPalette.ColorOf(TerrainKind.Desert),
        TipIcon.SwatchArctic => TerrainPalette.ColorOf(TerrainKind.Arctic),
        TipIcon.SwatchUrban or TipIcon.SwatchRubble => UrbanChip,
        _ => throw new ArgumentOutOfRangeException(nameof(icon), icon, "Not a terrain chip."),
    };

    /// <summary>Gives the name of the picture file of an icon.</summary>
    /// <remarks>
    /// <para>Purpose: The arrows, weather, tech and transport icons are Electron's own shapes in the client's assets.</para>
    /// <para>When to use: When drawing an icon that is not a chip.</para>
    /// <para>Expected outcome: A file name without its folder, or null for a chip or for no icon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    public static string? AssetOf(TipIcon icon) => icon switch
    {
        TipIcon.Up => "arrow_up.svg",
        TipIcon.DoubleUp => "arrow_up_double.svg",
        TipIcon.Down => "arrow_down.svg",
        TipIcon.DoubleDown => "arrow_down_double.svg",
        TipIcon.Blocked => "x_mark.svg",
        TipIcon.Road => "road.svg",
        TipIcon.Rail => "rail.svg",
        TipIcon.TechBasic => "tech_basic.svg",
        TipIcon.TechAdvanced => "tech_advanced.svg",
        TipIcon.WeatherMild => "mild.svg",
        TipIcon.WeatherRain => "rain.svg",
        TipIcon.WeatherSnow => "snow.svg",
        TipIcon.WeatherHeat => "heat.svg",
        _ => null,
    };
}
