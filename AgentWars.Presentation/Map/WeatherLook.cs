using AgentWars.Presentation.Build;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>The numbers of the weather effects.</summary>
/// <remarks>
/// <para>Purpose: Every value of the weather's look in one place, tuned in a study of the effects, with lengths in multiples of the piece radius.</para>
/// <para>When to use: By the client's weather materials and by the tests.</para>
/// <para>Expected outcome: Constants. Colors are sRGB words that the client turns into linear color.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WeatherLook
{
    /// <summary>A piece radius, the unit of the heights below.</summary>
    private const double R = PieceGeometry.Radius;

    /// <summary>The share of its brightness that rain leaves the terrain.</summary>
    public const double RainTerrainBrightness = 0.66;

    /// <summary>The share of its brightness that rain leaves a model.</summary>
    public const double RainModelBrightness = 0.80;

    /// <summary>The roughness of wet ground and wet models.</summary>
    public const double RainRoughness = 0.16;

    /// <summary>The sheen of a wet surface, a cool gray added as light.</summary>
    public static readonly RgbColor SheenColor = new(0xBC, 0xC8, 0xD7);

    /// <summary>The share of the sheen on a surface seen head on.</summary>
    public const double SheenBase = 0.035;

    /// <summary>The share of the sheen that a shallow angle of view adds.</summary>
    public const double SheenShallow = 0.55;

    /// <summary>The color of snow.</summary>
    public static readonly RgbColor SnowColor = new(0xF1, 0xF6, 0xFC);

    /// <summary>The up share of a normal within 20 degrees of level, from which ground is fully covered.</summary>
    public const double SnowFullUp = 0.9396926;

    /// <summary>The up share of a normal 37 degrees from level, below which ground stays bare.</summary>
    public const double SnowBareUp = 0.7986355;

    /// <summary>The greatest share of the color that snow hides.</summary>
    public const double SnowCover = 0.85;

    /// <summary>The greatest share of the color that snow hides on a battle's map.</summary>
    /// <remarks>A battle's map is mostly flat ground seen close, where full cover would turn every plain white, so it keeps more of the terrain's color.</remarks>
    public const double BattleSnowCover = 0.55;

    /// <summary>The share of a disc's radius at which rim snow begins on a face with a symbol or number.</summary>
    public const double SnowRimFrom = 0.77;

    /// <summary>The share of a disc's radius at which rim snow is full.</summary>
    public const double SnowRimTo = 0.91;

    /// <summary>What heat multiplies the red of the ground by.</summary>
    public const double HeatRed = 1.10;

    /// <summary>What heat multiplies the blue of the ground by.</summary>
    public const double HeatBlue = 0.80;

    /// <summary>The warm yellow that heat adds to red.</summary>
    public const double HeatAddRed = 0.07;

    /// <summary>The warm yellow that heat adds to green.</summary>
    public const double HeatAddGreen = 0.035;

    /// <summary>The height of the lower cloud sheet above the ground.</summary>
    public const double LowerCloudHeight = 1.15 * R;

    /// <summary>The height of the upper cloud sheet above the ground.</summary>
    public const double UpperCloudHeight = 1.45 * R;

    /// <summary>The greatest opacity of the lower cloud sheet.</summary>
    public const double LowerCloudOpacity = 0.50;

    /// <summary>The greatest opacity of the upper cloud sheet.</summary>
    public const double UpperCloudOpacity = 0.40;

    /// <summary>How much thinner snow clouds are than rain clouds.</summary>
    public const double SnowCloudThinning = 0.30;

    /// <summary>The color of rain cloud, darker than the wet ground so that its patches read as shade.</summary>
    public static readonly RgbColor RainCloudColor = new(0x4A, 0x50, 0x5D);

    /// <summary>The noise value at which a rain cloud starts and is full, a narrower band than a snow cloud's so that its patches have edges.</summary>
    public static readonly (double From, double To) RainCloudEdge = (0.40, 0.56);

    /// <summary>The brightness of a rain cloud from its rim to its core, so that each patch reads as a heaped shape.</summary>
    public static readonly (double Rim, double Core) RainCloudShade = (0.70, 1.55);

    /// <summary>The color of snow cloud.</summary>
    public static readonly RgbColor SnowCloudColor = new(0xF7, 0xF9, 0xFD);

    /// <summary>The noise cells to a world unit of the cloud pattern, so that patches are half a hex to a hex wide.</summary>
    public const double CloudPatchFrequency = 0.2;

    /// <summary>How fast the cloud pattern drifts, in world units a second.</summary>
    public const double CloudDrift = 0.1 * R;

    /// <summary>The distance over which cloud fades out before the border of its area, a fifth of a hex.</summary>
    public const double CloudFadeWidth = MapScale.CellSpanUnits / 5.0;

    /// <summary>The radius around a cloud vertex within which the ground lifts it, which smooths the sheet.</summary>
    public const double CloudSmoothing = 1.2;

    /// <summary>The height from which rain and snow fall.</summary>
    public const double ParticleColumn = 3.5 * R;

    /// <summary>The length of a rain streak.</summary>
    public const double RainLength = 0.5 * R;

    /// <summary>The slant of rain from the vertical, in degrees.</summary>
    public const double RainSlantDegrees = 9.0;

    /// <summary>How fast rain falls, in world units a second.</summary>
    public const double RainSpeed = 8.0 * R;

    /// <summary>The rain streaks in the air over one hex.</summary>
    public const int RainPerHex = 45;

    /// <summary>The color of a rain streak, a pale blue-white.</summary>
    public static readonly RgbColor RainStreakColor = new(0xE7, 0xF0, 0xFA);

    /// <summary>The opacity of the upper end of a streak.</summary>
    public const double RainTopOpacity = 0.60;

    /// <summary>The opacity of the lower end of a streak.</summary>
    public const double RainBottomOpacity = 0.20;

    /// <summary>The smallest width of a snowflake.</summary>
    public const double SnowflakeMin = 0.06 * R;

    /// <summary>The largest width of a snowflake.</summary>
    public const double SnowflakeMax = 0.10 * R;

    /// <summary>The smallest width of a snowflake on screen, in pixels.</summary>
    public const double SnowflakeMinPixels = 1.5;

    /// <summary>The opacity of the middle of a snowflake.</summary>
    public const double SnowflakeOpacity = 0.90;

    /// <summary>How fast snow falls, in world units a second.</summary>
    public const double SnowSpeed = 0.5 * R;

    /// <summary>How far a snowflake sways to each side.</summary>
    public const double SnowSway = 0.13 * R;

    /// <summary>The snowflakes in the air over one hex.</summary>
    public const int SnowPerHex = 70;

    /// <summary>The greatest sideways shift of the heat shimmer, as a share of the view's height.</summary>
    public const double ShimmerShift = 0.0025;

    /// <summary>The share of the sideways shift that the shimmer moves up and down.</summary>
    public const double ShimmerVerticalShare = 0.4;

    /// <summary>The distance between the shimmer's waves, as a share of the view's height.</summary>
    public const double ShimmerSpacing = 1.0 / 9.0;

    /// <summary>The shimmer waves that pass a point in a second.</summary>
    public const double ShimmerWavesPerSecond = 0.5;

    /// <summary>The area of a hex of the mean width, in square world units.</summary>
    public static readonly double HexArea = 3.0 * Math.Sqrt(3.0) / 8.0 * MapScale.CellSpanUnits * MapScale.CellSpanUnits;

    /// <summary>The up share of the face of a leaning build panel, which snow must leave bare.</summary>
    public static double PanelFaceUp => Math.Sin(PanelGeometry.LeanDegrees * Math.PI / 180.0);
}
