using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>How the clearance lights of a city look, pulse and fade.</summary>
/// <remarks>
/// <para>Purpose: The one place for the numbers and rules of the lights. The client's shader, <c>AgentWars.Godot/Terrain/city_light.gdshaderinc</c>, copies <see cref="Brightness"/> and <see cref="HaloSize"/>, and takes its constants from here.</para>
/// <para>When to use: When lights are chosen and drawn.</para>
/// <para>Expected outcome: Values from the constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CityLightLook
{
    /// <summary>The most lights in one strategic hex, and on one battle map.</summary>
    public const int MostPerHex = 6;

    /// <summary>The standing high blocks of a battle map for each of its lights, rounded up, so that a small city shows few lights.</summary>
    public const int BlocksPerBattleLight = 3;

    /// <summary>The width of a light's bead, in world units.</summary>
    public const double BeadSize = 0.08;

    /// <summary>How far above the roof a light stands, in world units.</summary>
    public const double BeadLift = 0.045;

    /// <summary>The width of the halo at its dimmest.</summary>
    public const double HaloDim = 0.20;

    /// <summary>The width of the halo at its brightest.</summary>
    public const double HaloBright = 0.46;

    /// <summary>The shortest pulse, in seconds.</summary>
    public const double PeriodMin = 4.0;

    /// <summary>The longest pulse, in seconds.</summary>
    public const double PeriodMax = 6.0;

    /// <summary>The least brightness of a pulse, so that a light never goes dark.</summary>
    public const double Floor = 0.12;

    /// <summary>The brightness of a light held steady under Reduce motion.</summary>
    public const double SteadyBrightness = 0.70;

    /// <summary>The hexes across the view up to which lights show in full.</summary>
    public const double FullHexes = 7.0;

    /// <summary>The hexes across the view from which no light is drawn.</summary>
    public const double GoneHexes = 8.0;

    /// <summary>Gives a light's brightness at a time.</summary>
    /// <remarks>
    /// <para>Purpose: A slow pulse on each light's own clock.</para>
    /// <para>When to use: By tests, and copied by the shader.</para>
    /// <para>Expected outcome: A value from <see cref="Floor"/> to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The time.</param>
    /// <param name="period">The light's period.</param>
    /// <param name="phase">The light's phase.</param>
    public static double Brightness(double seconds, double period, double phase)
    {
        double w = 0.5 - (0.5 * Math.Cos(2.0 * Math.PI * ((seconds / period) + phase)));
        return Floor + ((1.0 - Floor) * w * w);
    }

    /// <summary>Gives a light's height above the ground.</summary>
    /// <param name="light">The light, whose <see cref="CityLight.Top"/> is the roof as drawn.</param>
    /// <param name="scale">The scene's block scale, which lifts the bead off the roof.</param>
    /// <returns>The roof's height and the bead's lift.</returns>
    public static double HeightAboveGround(CityLight light, double scale)
    {
        ArgumentNullException.ThrowIfNull(light);
        return light.Top + (BeadLift * scale);
    }

    /// <summary>Gives the width of the halo at a brightness.</summary>
    /// <param name="brightness">The brightness, from <see cref="Floor"/> to 1.</param>
    /// <returns>A width from <see cref="HaloDim"/> to <see cref="HaloBright"/>.</returns>
    public static double HaloSize(double brightness) => HaloDim + ((HaloBright - HaloDim) * Math.Clamp((brightness - Floor) / (1.0 - Floor), 0.0, 1.0));

    /// <summary>Gives the strength of the lights by how much map lies across the view.</summary>
    /// <param name="hexesAcross">The hexes across the view (<see cref="WeatherZoom.HexesAcross"/>).</param>
    /// <returns>1 up to <see cref="FullHexes"/>, 0 from <see cref="GoneHexes"/>, and a straight line between.</returns>
    public static double Strength(double hexesAcross) => Math.Clamp((GoneHexes - hexesAcross) / (GoneHexes - FullHexes), 0.0, 1.0);

    /// <summary>Gives a light's color from a side's map color.</summary>
    /// <remarks>
    /// <para>Purpose: The side's hue, brightened so that it glows against the roof.</para>
    /// <para>When to use: By <see cref="ColorFor"/>.</para>
    /// <para>Expected outcome: The same hue and saturation at half lightness. A gray stays gray.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="side">The side's map color.</param>
    public static RgbColor ColorOf(RgbColor side)
    {
        double high = Math.Max(side.R, Math.Max(side.G, side.B)) / 255.0;
        double low = Math.Min(side.R, Math.Min(side.G, side.B)) / 255.0;
        double lightness = (high + low) / 2.0;
        double saturation = high > low ? (high - low) / (1.0 - Math.Abs((2.0 * lightness) - 1.0)) : 0.0;

        // At half lightness the channels span saturation around one half, in the same order and proportions.
        double newHigh = 0.5 + (saturation / 2.0);
        double newLow = 0.5 - (saturation / 2.0);
        byte Channel(byte value) => (byte)Math.Round(255.0 * (high > low ? newLow + (((value / 255.0) - low) / (high - low) * (newHigh - newLow)) : 0.5), MidpointRounding.AwayFromZero);
        return new RgbColor(Channel(side.R), Channel(side.G), Channel(side.B));
    }

    /// <summary>Gives the color of the lights of a hex by its controller.</summary>
    /// <remarks>
    /// <para>Purpose: A captured city's lights take the new side's color.</para>
    /// <para>When to use: For each explored hex with lights.</para>
    /// <para>Expected outcome: The controller's color. A hex that no side controls takes Neutral's gray.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="controller">The hex's controller, or null.</param>
    public static RgbColor ColorFor(Owner? controller) => ColorOf(controller is { } owner ? SeatPalettes.Of(owner).Map : SeatPalettes.Neutral.Map);

    /// <summary>Picks a block's light, with its pulse from a hash of its text.</summary>
    /// <param name="cell">The block's cell.</param>
    /// <param name="text">The block's own hash text.</param>
    /// <param name="spot">The block's spot.</param>
    internal static CityLight On(HexCell cell, string text, HintSpot spot) => new(
        cell,
        spot.Point.X,
        spot.Scale * spot.Height,
        spot.Point.Z,
        PeriodMin + ((PeriodMax - PeriodMin) * HintPlacement.Unit(text, 0, 1)),
        HintPlacement.Unit(text, 0, 2));
}
