using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The numbers of the sea's shallow band and sun glint.</summary>
/// <remarks>
/// <para>Purpose: Sea within a quarter of a hex of land is lighter, and the sea at the nearer views has a faint glint. Both are drawn by the terrain shader from these numbers, so the colors can be tested without the engine.</para>
/// <para>When to use: When the terrain is built, and each frame for the glint's strength.</para>
/// <para>Expected outcome: The constants below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeaLook
{
    /// <summary>The width of the shallow band in world units, a quarter of a hex.</summary>
    public const double ShallowWidth = 2.5;

    /// <summary>The share of the shallow tint that shows right at the coast.</summary>
    public static double ShallowStrength => MapPaletteChoice.Process.Palette.ShallowStrength;

    /// <summary>The tint that the shallow band mixes toward.</summary>
    public static RgbColor ShallowTint => MapPaletteChoice.Process.Palette.ShallowTint;

    /// <summary>The share of the camera's largest distance up to which the glint is at full strength.</summary>
    public const double GlintFullUntil = 0.35;

    /// <summary>The share of the camera's largest distance at which the glint is gone.</summary>
    public const double GlintGoneAt = 0.5;

    /// <summary>Gives how much of the shallow tint a sea pixel takes.</summary>
    /// <remarks>
    /// <para>Purpose: The shader's rule, in one place: 0.45 times the square of how close the pixel is to land.</para>
    /// <para>When to use: By the tests and by the contrast set. The shader repeats the formula.</para>
    /// <para>Expected outcome: 0 at the band's width and beyond, 0.45 at the coast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distance from land in world units.</param>
    public static double ShallowMix(double distance)
    {
        double near = 1.0 - Math.Clamp(distance / ShallowWidth, 0.0, 1.0);
        return ShallowStrength * near * near;
    }

    /// <summary>Gives the sun glint's strength for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: The glint is full at the nearer views and fades out between 35 and 50 percent of the map's largest distance, in the style of <see cref="SeaRipples.Strength"/>.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A value from 0 to 1, 0 when the largest distance is not positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="maxDistance">The largest distance the camera can have.</param>
    public static double GlintStrength(double distance, double maxDistance)
    {
        if (!(maxDistance > 0.0))
        {
            return 0.0;
        }

        return Math.Clamp((GlintGoneAt - (distance / maxDistance)) / (GlintGoneAt - GlintFullUntil), 0.0, 1.0);
    }

    /// <summary>The camera distance up to which the waves are at full strength.</summary>
    public const double WaveFullUntil = 26.0;

    /// <summary>The camera distance at which the waves are gone.</summary>
    public const double WaveGoneAt = 36.0;

    /// <summary>The largest mesh spacing, in world units, at which the vertices may rise and fall with the waves.</summary>
    /// <remarks>
    /// <para>Purpose: A wave needs at least 8 vertices along its shortest wavelength of 2.3 units, which is a spacing of 0.29 units or less. A coarser mesh gets the waves in its normal only.</para>
    /// <para>When to use: By <see cref="WaveHeightOn"/>.</para>
    /// <para>Expected outcome: 0.29.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WaveSpacingLimit = 0.29;

    /// <summary>Gives the strength of the waves for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: Waves show at the closest view only. A hex is 10 units wide on every map, so the band is the same everywhere.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: 1 at 26 units or nearer, 0 at 36 or farther, and a straight line between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    public static double WaveStrength(double distance) => Math.Clamp((WaveGoneAt - distance) / (WaveGoneAt - WaveFullUntil), 0.0, 1.0);

    /// <summary>Tells whether the mesh is fine enough for the waves to move its vertices.</summary>
    /// <remarks>
    /// <para>Purpose: Decided from the spacing and not from the map's name, so every map and battle follows the same rule.</para>
    /// <para>When to use: When the terrain is built.</para>
    /// <para>Expected outcome: True at a spacing of 0.29 units or less.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spacing">The largest distance between two neighbor vertices, in world units.</param>
    public static bool WaveHeightOn(double spacing) => spacing <= WaveSpacingLimit + 1e-9;

    /// <summary>One sine wave of the sea.</summary>
    /// <remarks>
    /// <para>Purpose: The height at a point is the amplitude times the sine of the wave vector dotted with the point, minus the angular speed times the time.</para>
    /// <para>When to use: Returned by <see cref="Waves"/>.</para>
    /// <para>Expected outcome: An immutable record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Kx">The east-west part of the wave vector, in radians per world unit.</param>
    /// <param name="Kz">The north-south part of the wave vector.</param>
    /// <param name="Omega">The angular speed in radians per second.</param>
    /// <param name="Amplitude">The height in world units.</param>
    public sealed record Wave(double Kx, double Kz, double Omega, double Amplitude);

    /// <summary>The wavelengths, directions in degrees, speeds and amplitudes of the three waves.</summary>
    private static readonly (double Wavelength, double Degrees, double Speed, double Amplitude)[] Plan =
        [(2.3, 20.0, 0.6, 0.05), (3.1, 105.0, 0.75, 0.04), (4.7, 200.0, 0.9, 0.03)];

    /// <summary>Gives the three waves for a world.</summary>
    /// <remarks>
    /// <para>Purpose: Their total height is at most 0.12 units. On a map that wraps, each wave's east-west part is rounded so that the world's width holds a whole number of its periods, so the mesh does not crack where the world joins at 180 degrees.</para>
    /// <para>When to use: When the terrain is built, and by the tests.</para>
    /// <para>Expected outcome: Three waves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="worldWidth">The world's width in world units.</param>
    /// <param name="wraps">Whether the world wraps east and west.</param>
    public static IReadOnlyList<Wave> Waves(double worldWidth, bool wraps)
    {
        var waves = new List<Wave>();
        foreach ((double wavelength, double degrees, double speed, double amplitude) in Plan)
        {
            double k = 2.0 * Math.PI / wavelength;
            double kx = k * Math.Cos(degrees * Math.PI / 180.0);
            double kz = k * Math.Sin(degrees * Math.PI / 180.0);
            if (wraps && worldWidth > 0.0)
            {
                kx = 2.0 * Math.PI * Math.Round(kx * worldWidth / (2.0 * Math.PI)) / worldWidth;
            }

            waves.Add(new Wave(kx, kz, speed * Math.Sqrt((kx * kx) + (kz * kz)), amplitude));
        }

        return waves;
    }

    /// <summary>Gives the height of the waves at a point and a time.</summary>
    /// <remarks>
    /// <para>Purpose: The shader's sum of sines, in C# for the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: At most 0.12 units in size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="waves">The waves.</param>
    /// <param name="x">The east-west world position.</param>
    /// <param name="z">The north-south world position.</param>
    /// <param name="seconds">The time.</param>
    public static double WaveHeight(IReadOnlyList<Wave> waves, double x, double z, double seconds) =>
        waves.Sum(wave => wave.Amplitude * Math.Sin((wave.Kx * x) + (wave.Kz * z) - (wave.Omega * seconds)));
}
