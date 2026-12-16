namespace AgentWars.Presentation.Surface;

/// <summary>How large a coin's count badge is on the screen.</summary>
/// <remarks>
/// <para>Purpose: The reference draws its badge in <c>bold 13px</c> on a 36 px marker at every zoom. The coin here grows with the zoom, so the badge keeps Electron's ratio of 13 to 36 of the coin's screen diameter, held between 13 and 20 pixels. These functions give the numbers apart from the engine.</para>
/// <para>When to use: When the camera's distance or the viewport's height changes.</para>
/// <para>Expected outcome: Whole screen pixels for the badge and the world size of one font pixel for its label.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CoinBadgeSize
{
    /// <summary>The reference's badge size, which is also the smallest.</summary>
    public const double ReferencePixels = 13.0;

    /// <summary>The largest badge size.</summary>
    public const double MaxPixels = 20.0;

    /// <summary>The badge's share of the coin's screen diameter: the reference's 13 px on a 36 px marker.</summary>
    public const double CoinShare = 13.0 / 36.0;

    /// <summary>Gives the badge's size for a coin's size on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The coin's diameter times <see cref="CoinShare"/>, held between the two limits.</para>
    /// <para>When to use: By <see cref="Step"/>.</para>
    /// <para>Expected outcome: A number from 13 to 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="coinPixels">The coin's diameter on the screen.</param>
    public static double Pixels(double coinPixels) => Math.Clamp(coinPixels * CoinShare, ReferencePixels, MaxPixels);

    /// <summary>Gives a coin's diameter on the screen at the camera's target.</summary>
    /// <remarks>
    /// <para>Purpose: A coin is twice <see cref="TokenStem.DrawnRadius"/> world units across, and one world unit at distance <c>d</c> is <c>viewportHeight / (2 d tan(fov / 2))</c> pixels.</para>
    /// <para>When to use: When the camera's distance or the viewport's height changes.</para>
    /// <para>Expected outcome: A positive number of pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public static double CoinPixels(double distance, double viewportHeight) =>
        2.0 * TokenStem.DrawnRadius * Math.Max(1.0, viewportHeight) / (2.0 * Math.Max(0.001, distance) * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0));

    /// <summary>Gives the pixel size of a fixed-size label whose text covers a number of screen pixels.</summary>
    /// <remarks>
    /// <para>Purpose: With a fixed size, one font pixel is this many world units at a distance of 1. The screen is <c>2 tan(fov / 2)</c> units high there, so a font of <paramref name="fontSize"/> pixels covers <paramref name="badgePixels"/> screen pixels when the font pixel is that over the viewport's height times the ratio of the two.</para>
    /// <para>When to use: When the badge's step or the viewport's height changes.</para>
    /// <para>Expected outcome: A small positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="badgePixels">The wanted size on the screen.</param>
    /// <param name="fontSize">The label's font size in the engine.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public static double LabelPixelSize(double badgePixels, int fontSize, double viewportHeight) =>
        2.0 * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0) / Math.Max(1.0, viewportHeight) * badgePixels / Math.Max(1, fontSize);

    /// <summary>Gives the badge's size in whole pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The labels are written only when the step changes.</para>
    /// <para>When to use: Each frame, with the numbers from <see cref="CoinPixels"/>.</para>
    /// <para>Expected outcome: A whole number from 13 to 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="coinPixels">The coin's diameter on the screen.</param>
    public static int Step(double coinPixels) => (int)Math.Round(Pixels(coinPixels), MidpointRounding.AwayFromZero);
}
