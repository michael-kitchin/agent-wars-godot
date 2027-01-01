namespace AgentWars.Presentation.Surface;

/// <summary>Where a model starts on the drawn ground and how high it is drawn there.</summary>
/// <remarks>
/// <para>Purpose: Most models stand at the ground under their middle. A merged block is wide enough to span a slope, so it starts at the lowest ground under it and its roof stays at the height that it has over its middle. Its light must sit on the same roof.</para>
/// <para>When to use: When a model or a light is placed, and again when the relief changes.</para>
/// <para>Expected outcome: The base height and the drawn height in world units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SlopedBase
{
    /// <summary>The most world units between two places where the ground is read, which is about the smallest street square of a map.</summary>
    public const double SampleDistance = 0.18;

    /// <summary>Gives the base and the drawn height of a model.</summary>
    /// <remarks>
    /// <para>Purpose: The ground is read over the whole footprint, at its corners and at points at most <see cref="SampleDistance"/> apart, because a wide block can span a dip that its corners miss.</para>
    /// <para>When to use: For each block and heap.</para>
    /// <para>Expected outcome: For a spot without <see cref="HintSpot.OnLowestGround"/>, the ground under the middle and the spot's own height.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="spot">The model's spot.</param>
    /// <param name="width">The world units that one unit of the model's width covers.</param>
    public static (double Base, double Height) Of(DrawnGround ground, HintSpot spot, double width)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(spot);
        double middle = ground.HeightAt(spot.Point.X, spot.Point.Z);
        double height = spot.Scale * spot.Height;
        if (!spot.OnLowestGround)
        {
            return (middle, height);
        }

        double across = width * spot.Width * spot.StretchX;
        double down = width * spot.Width * spot.StretchZ;

        // An even count of parts, so that the middle is read too.
        int columns = 2 * (int)Math.Ceiling(across / (2.0 * SampleDistance));
        int rows = 2 * (int)Math.Ceiling(down / (2.0 * SampleDistance));
        (double cosine, double sine) = (Math.Cos(spot.Yaw), Math.Sin(spot.Yaw));
        double lowest = middle;
        for (int column = 0; column <= columns; column++)
        {
            for (int row = 0; row <= rows; row++)
            {
                double x = across * (((double)column / columns) - 0.5);
                double z = down * (((double)row / rows) - 0.5);

                // A turn about the up axis takes +X toward -Z, as the client's basis does.
                lowest = Math.Min(lowest, ground.HeightAt(spot.Point.X + (x * cosine) + (z * sine), spot.Point.Z - (x * sine) + (z * cosine)));
            }
        }

        return (lowest, height + (middle - lowest));
    }
}
