namespace AgentWars.Presentation.Surface;

/// <summary>Where the stem of a unit's coin stands.</summary>
/// <remarks>
/// <para>Purpose: A coin faces the camera exactly, so it floats and its place on the ground is unclear. A stem from the coin's lower rim down to the ground fixes that. The coin is drawn with a radius of 2 units. Its lower rim, as the camera sees it, lies 0.8 of that radius toward the camera on the ground and 0.56 of it below the coin's middle, because the camera looks down at 55 degrees. The stem goes straight down from there to the ground at that point, not at the middle of the hex.</para>
/// <para>When to use: When a coin is placed, when the camera turns and when the relief changes.</para>
/// <para>Expected outcome: The stem's ground point, its top and its foot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TokenStem
{
    /// <summary>The coin's drawn radius in world units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's marker is 0.6 of a hex, and a hex is 10 units across.</para>
    /// <para>When to use: By <see cref="Of"/> and the coin stack, which scales the coin to it.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double DrawnRadius = 2.0;

    /// <summary>How far toward the camera the stem stands, in drawn radii.</summary>
    /// <remarks>
    /// <para>Purpose: The sine of the camera's tilt, about 0.8.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 0.8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double TowardCamera = 0.8;

    /// <summary>How far below the coin's middle the stem starts, in drawn radii.</summary>
    /// <remarks>
    /// <para>Purpose: The cosine of the camera's tilt, about 0.56.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 0.56.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double BelowMiddle = 0.56;

    /// <summary>The shortest stem.</summary>
    /// <remarks>
    /// <para>Purpose: A stem that is only a few pixels long would show as a smudge, so it never gets shorter than this.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 0.1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MinLength = 0.1;

    /// <summary>Gives where a coin's stem stands.</summary>
    /// <remarks>
    /// <para>Purpose: Works out the ground point from the coin's place and the camera's turn, then the heights of the top and the foot.</para>
    /// <para>When to use: Whenever a stack's place, the camera's turn or the relief changes.</para>
    /// <para>Expected outcome: A stem whose top is at least <see cref="MinLength"/> above its foot.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null ground.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin's hex.</param>
    /// <param name="z">The world Z of the coin's hex.</param>
    /// <param name="rotationDegrees">The camera's rotation.</param>
    public static TokenStemPlace Of(DrawnGround ground, double x, double z, double rotationDegrees) => Of(ground, x, z, rotationDegrees, 0.0);

    /// <summary>Gives where the stem of a lifted coin stands.</summary>
    /// <remarks>
    /// <para>Purpose: A selected stack lifts, and a flying coin rides above its resting place. The stem still reaches the coin, so its top rises by the lift and the foot stays on the ground.</para>
    /// <para>When to use: Whenever a stack with a lift is placed.</para>
    /// <para>Expected outcome: As <see cref="Of(DrawnGround, double, double, double)"/>, with the top raised by exactly the lift and the foot unchanged.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null ground.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin's hex.</param>
    /// <param name="z">The world Z of the coin's hex.</param>
    /// <param name="rotationDegrees">The camera's rotation.</param>
    /// <param name="lift">How far the coin is lifted above its resting place, in world units.</param>
    public static TokenStemPlace Of(DrawnGround ground, double x, double z, double rotationDegrees, double lift)
    {
        ArgumentNullException.ThrowIfNull(ground);
        (double towardX, double towardZ) = CameraPose.Rotate(0.0, 1.0, rotationDegrees);
        double reach = TowardCamera * DrawnRadius;
        double stemX = x + (towardX * reach);
        double stemZ = z + (towardZ * reach);
        double middle = MiddleHeight(ground, x, z);
        double foot = ground.HeightAt(stemX, stemZ);
        double top = Math.Max(middle - (BelowMiddle * DrawnRadius), foot + MinLength) + lift;
        return new TokenStemPlace(stemX, stemZ, top, foot);
    }

    /// <summary>Gives the height of the middle of a drawn coin.</summary>
    /// <remarks>
    /// <para>Purpose: The one answer to where a coin is, for the stem and for whatever the client puts beside a coin, such as a dice chip.</para>
    /// <para>When to use: When something is placed at a coin.</para>
    /// <para>Expected outcome: The coin's underside height plus half its drawn thickness.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null ground.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin's hex.</param>
    /// <param name="z">The world Z of the coin's hex.</param>
    /// <returns>The height in world units.</returns>
    public static double MiddleHeight(DrawnGround ground, double x, double z)
    {
        ArgumentNullException.ThrowIfNull(ground);
        double drawnHalfThickness = TokenPlacement.Thickness / 2.0 * (DrawnRadius / TokenPlacement.Radius);
        return TokenPlacement.UndersideHeight(ground, x, z) + drawnHalfThickness;
    }
}

/// <summary>The place of one stem.</summary>
/// <remarks>
/// <para>Purpose: Carries the ground point and the two heights from <see cref="TokenStem.Of"/> to the node that draws the stem.</para>
/// <para>When to use: By the coin stack.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world X of the stem.</param>
/// <param name="Z">The world Z of the stem.</param>
/// <param name="TopHeight">The height of the stem's top, at the coin's lower rim.</param>
/// <param name="FootHeight">The height of the ground at the stem.</param>
public readonly record struct TokenStemPlace(double X, double Z, double TopHeight, double FootHeight)
{
    /// <summary>The stem's length.</summary>
    /// <remarks>
    /// <para>Purpose: The cylinder's height.</para>
    /// <para>When to use: By the node that draws the stem.</para>
    /// <para>Expected outcome: The top's height minus the foot's, at least <see cref="TokenStem.MinLength"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Length => TopHeight - FootHeight;
}
