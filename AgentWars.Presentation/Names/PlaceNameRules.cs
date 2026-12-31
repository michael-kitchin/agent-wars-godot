using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Names;

/// <summary>Which names show at a zoom, and how each kind is written.</summary>
/// <remarks>
/// <para>Purpose: Port of the reference's <c>mapLabelRules.ts</c>. The zoom is <see cref="MapZoom"/>'s, so the choice does not depend on the window. The sizes, weights, halos and two opacities follow this client's name table, which differs from Electron's in the places the tests note.</para>
/// <para>When to use: By the placement, the colors and the layer that draws the names.</para>
/// <para>Expected outcome: Pure functions and constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlaceNameRules
{
    /// <summary>The zoom from which countries show on the main map.</summary>
    /// <remarks>
    /// <para>Purpose: <c>COUNTRY_LABEL_MIN_ZOOM</c>. It is also the zoom of the national borders.</para>
    /// <para>When to use: By the kind lists and the large continent size.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CountryMinZoom = MapZoom.CountryZoom;

    /// <summary>How far below its zoom a state or small water may start.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_MIN_ZOOM_SLACK</c>, so that a name appears a little before its own zoom.</para>
    /// <para>When to use: By <see cref="IsCandidate"/>.</para>
    /// <para>Expected outcome: 1.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MinZoomSlack = 1.5;

    /// <summary>How many zoom levels a country waits past its own minimum.</summary>
    /// <remarks>
    /// <para>Purpose: <c>COUNTRY_LABEL_ZOOM_DELAY</c>.</para>
    /// <para>When to use: By <see cref="IsCandidate"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CountryZoomDelay = 1.0;

    /// <summary>The smallest radius of a state on the screen, in reference pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>STATE_LABEL_MIN_RADIUS_PX</c>, measured at the map's zoom so that the window's size changes nothing.</para>
    /// <para>When to use: By <see cref="IsCandidate"/>.</para>
    /// <para>Expected outcome: 40.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double StateMinRadiusPx = 40.0;

    /// <summary>How many zoom levels a large sea waits past its own minimum.</summary>
    /// <remarks>
    /// <para>Purpose: <c>WATER_LABEL_ZOOM_DELAY</c>.</para>
    /// <para>When to use: By <see cref="IsCandidate"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WaterZoomDelay = 1.0;

    /// <summary>The smallest radius of a water on the screen, in reference pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>WATER_LABEL_MIN_RADIUS_PX</c>.</para>
    /// <para>When to use: By <see cref="IsCandidate"/>.</para>
    /// <para>Expected outcome: 40.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WaterMinRadiusPx = 40.0;

    /// <summary>How many zoom levels a narrow water waits past its own minimum.</summary>
    /// <remarks>
    /// <para>Purpose: <c>NARROW_WATER_ZOOM_DELAY</c>. A strait has no size test, so it waits instead.</para>
    /// <para>When to use: By <see cref="IsCandidate"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double NarrowWaterZoomDelay = 2.0;

    /// <summary>The most land names in one frame.</summary>
    /// <remarks>
    /// <para>Purpose: <c>MAX_LABELS_PER_FRAME</c>.</para>
    /// <para>When to use: By <see cref="PlaceNamePlacement.Place"/>.</para>
    /// <para>Expected outcome: 150.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxLandNames = 150;

    /// <summary>The space kept between two boxes, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_COLLISION_PADDING_PX</c>.</para>
    /// <para>When to use: By every overlap test of the placement.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CollisionPaddingPx = 4.0;

    /// <summary>The margin at the edge of the view where no name goes, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_VIEW_INSET_PX</c>.</para>
    /// <para>When to use: By <see cref="PlaceNameBox.IsInsideInset"/>.</para>
    /// <para>Expected outcome: 24.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double ViewInsetPx = 24.0;

    /// <summary>The opacity of a continent beside the country names, and of a country beside the states.</summary>
    /// <remarks>
    /// <para>Purpose: Electron lowers these to 0.8 and 0.6, which left them grey; this client keeps them at 0.95.</para>
    /// <para>When to use: By <see cref="KindOpacity"/>.</para>
    /// <para>Expected outcome: 0.95.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double BesideOpacity = 0.95;

    /// <summary>The map's meters in one pixel at zoom 0.</summary>
    /// <remarks>
    /// <para>Purpose: <c>METERS_PER_PIXEL_Z0</c>.</para>
    /// <para>When to use: By <see cref="MetersPerPixel"/>.</para>
    /// <para>Expected outcome: 156543.03392804097.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MetersPerPixelAtZoomZero = 156543.03392804097;

    /// <summary>The size of a continent beside the country names, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>CONTINENT_BESIDE_COUNTRY_SIZE_PX</c>.</para>
    /// <para>When to use: By <see cref="StyleForView"/>.</para>
    /// <para>Expected outcome: 27.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double ContinentBesideCountrySize = 27.0;

    /// <summary>The size of a country beside the state names, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>COUNTRY_BESIDE_STATE_SIZE_PX</c>.</para>
    /// <para>When to use: By <see cref="StyleForView"/>.</para>
    /// <para>Expected outcome: 19.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double CountryBesideStateSize = 19.5;

    /// <summary>The style of each kind in the plain view.</summary>
    /// <remarks>
    /// <para>Purpose: <c>MAP_LABEL_KIND_STYLES</c>. Changed from Electron: states are 12 px at weight 600, large seas 11 px and small waters 10 px, so that each reads on the lit 3D ground. At the owner's request every halo is thinner (1.5 px for continents and 1 px for the rest) and every face is drawn heavier, so the names read over relief.</para>
    /// <para>When to use: By <see cref="StyleForView"/>.</para>
    /// <para>Expected outcome: One style for each kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<PlaceNameKind, PlaceNameStyle> KindStyles = new()
    {
        [PlaceNameKind.Continent] = new(18, 600, false, 0.35, 1.5, true),
        [PlaceNameKind.Country] = new(13, 600, false, 0.12, 1, true),
        [PlaceNameKind.State] = new(12, 600, false, 0.04, 2, false, Heavy: true),
        [PlaceNameKind.Ocean] = new(12, 400, true, 0.3, 1, true),
        [PlaceNameKind.MajorWater] = new(11, 400, true, 0.06, 1, false),
        [PlaceNameKind.MinorWater] = new(10, 400, true, 0.04, 1, false),
    };

    /// <summary>Whether a kind is a water kind.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>isWaterLabelKind</c>. Water names are placed after the land names.</para>
    /// <para>When to use: To split a list of names into land and water.</para>
    /// <para>Expected outcome: True for oceans, large seas and small waters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static bool IsWater(PlaceNameKind kind) => kind >= PlaceNameKind.Ocean;

    /// <summary>Lists the land kinds that a view shows.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>visibleLabelKinds</c>.</para>
    /// <para>When to use: Each time the names are worked out.</para>
    /// <para>Expected outcome: Country and state in the detail view, otherwise a continent, and countries too from the country zoom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zoom">The map's zoom.</param>
    /// <param name="detail">True in the detail view.</param>
    public static ImmutableArray<PlaceNameKind> VisibleLandKinds(double zoom, bool detail) =>
        detail ? [PlaceNameKind.Country, PlaceNameKind.State]
        : zoom < CountryMinZoom ? [PlaceNameKind.Continent]
        : [PlaceNameKind.Continent, PlaceNameKind.Country];

    /// <summary>Lists the water kinds that a view shows.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>visibleWaterLabelKinds</c>.</para>
    /// <para>When to use: Each time the names are worked out.</para>
    /// <para>Expected outcome: Large and small water in the detail view, otherwise oceans, and large seas too from the country zoom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zoom">The map's zoom.</param>
    /// <param name="detail">True in the detail view.</param>
    public static ImmutableArray<PlaceNameKind> VisibleWaterKinds(double zoom, bool detail) =>
        detail ? [PlaceNameKind.MajorWater, PlaceNameKind.MinorWater]
        : zoom < CountryMinZoom ? [PlaceNameKind.Ocean]
        : [PlaceNameKind.Ocean, PlaceNameKind.MajorWater];

    /// <summary>Gives the opacity of a kind's ink.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>labelKindOpacity</c>. Water is full, and a continent beside countries or a country beside states is <see cref="BesideOpacity"/> (Electron's 0.8 and 0.6 left them grey).</para>
    /// <para>When to use: When a name is painted.</para>
    /// <para>Expected outcome: A number from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="zoom">The map's zoom.</param>
    /// <param name="detail">True in the detail view.</param>
    public static double KindOpacity(PlaceNameKind kind, double zoom, bool detail) => kind switch
    {
        PlaceNameKind.Country => detail ? BesideOpacity : 1.0,
        PlaceNameKind.Continent => !detail && zoom >= CountryMinZoom ? BesideOpacity : 1.0,
        _ => 1.0,
    };

    /// <summary>Gives the style of a kind in a view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>mapLabelStyleForView</c>. A continent beside countries is 27 px, and a country beside states 19.5 px. Everything else of the style stays.</para>
    /// <para>When to use: When a name is measured and painted.</para>
    /// <para>Expected outcome: The style.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="zoom">The map's zoom.</param>
    /// <param name="detail">True in the detail view.</param>
    public static PlaceNameStyle StyleForView(PlaceNameKind kind, double zoom, bool detail)
    {
        PlaceNameStyle plain = KindStyles[kind];
        if (kind == PlaceNameKind.Continent && !detail && zoom >= CountryMinZoom)
        {
            return plain with { SizePx = ContinentBesideCountrySize };
        }

        return kind == PlaceNameKind.Country && detail ? plain with { SizePx = CountryBesideStateSize } : plain;
    }

    /// <summary>Gives the text that is written for a feature.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>labelDisplayText</c>. Capitals use the invariant rules, which differ from JavaScript's only for letters such as the German sharp s, which no name of the pack holds in capitals.</para>
    /// <para>When to use: When a name is measured and written.</para>
    /// <para>Expected outcome: The name in capitals for kinds that use them, otherwise as stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feature">The feature.</param>
    public static string DisplayText(PlaceNameFeature feature) =>
        KindStyles[feature.Kind].Uppercase ? feature.Name.ToUpper(CultureInfo.InvariantCulture) : feature.Name;

    /// <summary>Gives the ground meters that one pixel covers at a zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>mercatorMetersPerPixel</c>. Anchor radii are compared with it.</para>
    /// <para>When to use: By <see cref="IsCandidate"/> and the fragment test.</para>
    /// <para>Expected outcome: Meters for a pixel of the reference map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zoom">The map's zoom.</param>
    public static double MetersPerPixel(double zoom) => MetersPerPixelAtZoomZero / Math.Pow(2.0, zoom);

    /// <summary>Tells whether a feature may show at a zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>labelFeatureIsCandidate</c>. A continent and an ocean always pass. A country waits one zoom past its minimum. A state needs its zoom less 1.5 and room. A large sea waits one zoom and needs room, and a small water needs its zoom less 1.5 and room, or for a narrow one waits two zooms.</para>
    /// <para>When to use: Before a feature gets an anchor.</para>
    /// <para>Expected outcome: True when the feature's kind is listed and the feature is wide enough.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feature">The feature.</param>
    /// <param name="kinds">The kinds that the view shows.</param>
    /// <param name="zoom">The map's zoom.</param>
    public static bool IsCandidate(PlaceNameFeature feature, IReadOnlyCollection<PlaceNameKind> kinds, double zoom)
    {
        if (!kinds.Contains(feature.Kind))
        {
            return false;
        }

        bool Covers(double minimumPx) => feature.LargestRadiusMeters / MetersPerPixel(zoom) >= minimumPx;
        return feature.Kind switch
        {
            PlaceNameKind.Continent or PlaceNameKind.Ocean => true,
            PlaceNameKind.Country => feature.MinZoom + CountryZoomDelay <= zoom,
            PlaceNameKind.State => feature.MinZoom <= zoom + MinZoomSlack && Covers(StateMinRadiusPx),
            PlaceNameKind.MajorWater => feature.Narrow
                ? feature.MinZoom + NarrowWaterZoomDelay <= zoom
                : feature.MinZoom + WaterZoomDelay <= zoom && Covers(WaterMinRadiusPx),
            _ => feature.Narrow
                ? feature.MinZoom + NarrowWaterZoomDelay <= zoom
                : feature.MinZoom <= zoom + MinZoomSlack && Covers(WaterMinRadiusPx),
        };
    }
}
