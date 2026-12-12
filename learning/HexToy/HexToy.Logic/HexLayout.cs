namespace HexToy.Logic;

/// <summary>Converts between hexes and points on the ground plane for pointy-top hexes.</summary>
/// <remarks>
/// <para>Purpose: Settles the geometry once, so drawing and picking agree.</para>
/// <para>When to use: To place a hex, find the hex under a click, or outline a hex.</para>
/// <para>Expected outcome: Immutable conversions that round-trip: <see cref="HexAt"/> of a hex's center is that hex.</para>
/// </remarks>
public sealed class HexLayout
{
    /// <summary>Number of corners of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Names the six in the corner loop.</para>
    /// <para>When to use: When listing corners.</para>
    /// <para>Expected outcome: Always six.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int CornerCount = 6;

    /// <summary>Angle of the first corner, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the hexes pointy-top.</para>
    /// <para>When to use: As the start of the corner loop.</para>
    /// <para>Expected outcome: A corner at 30 degrees before the X axis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double CornerStartDegrees = -30.0;

    /// <summary>Angle between neighboring corners, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads six corners evenly around the center.</para>
    /// <para>When to use: As the step of the corner loop.</para>
    /// <para>Expected outcome: A full circle after six steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double CornerStepDegrees = 60.0;

    /// <summary>The square root of three.</summary>
    /// <remarks>
    /// <para>Purpose: Relates a pointy-top hex's width to its size, and is computed once.</para>
    /// <para>When to use: In the center formula and its inverse.</para>
    /// <para>Expected outcome: The same value in both directions, so they invert each other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly double Sqrt3 = Math.Sqrt(3.0);

    /// <summary>Creates a layout for hexes of one size.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the scale of every conversion.</para>
    /// <para>When to use: Once per board.</para>
    /// <para>Expected outcome: A layout whose hexes measure <paramref name="size"/> from center to corner.</para>
    /// </remarks>
    /// <param name="size">Distance from a hex center to a corner.</param>
    /// <exception cref="ArgumentOutOfRangeException">The size is not finite and positive.</exception>
    public HexLayout(double size)
    {
        if (!double.IsFinite(size) || size <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "The hex size must be finite and positive.");
        }

        HexSize = size;
    }

    /// <summary>Distance from a hex center to a corner.</summary>
    /// <remarks>
    /// <para>Purpose: Scales every conversion, and lets the display size things, such as the token, relative to a hex.</para>
    /// <para>When to use: In this type's formulas, and when drawing something that must fit inside a hex.</para>
    /// <para>Expected outcome: The positive size the layout was created with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double HexSize { get; }

    /// <summary>Finds the center of a hex on the ground plane.</summary>
    /// <remarks>
    /// <para>Purpose: Places a hex for drawing.</para>
    /// <para>When to use: When building the board view or moving the token.</para>
    /// <para>Expected outcome: The point at the middle of the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlanePoint CenterOf(HexCoordinate hex) =>
        new(HexSize * Sqrt3 * (hex.Q + (hex.R / 2.0)), HexSize * 1.5 * hex.R);

    /// <summary>Finds the hex that contains a point on the ground plane.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a click position into a hex. It inverts the center formulas, then rounds as cube coordinates, because rounding Q and R alone is wrong near corners.</para>
    /// <para>When to use: After picking a point on the plane.</para>
    /// <para>Expected outcome: The hex whose area holds the point; the hex may be off any board.</para>
    /// </remarks>
    /// <exception cref="OverflowException">The position is not finite, or too far away for an integer coordinate.</exception>
    public HexCoordinate HexAt(PlanePoint point)
    {
        double q = ((Sqrt3 / 3.0 * point.X) - (point.Z / 3.0)) / HexSize;
        double r = (2.0 / 3.0 * point.Z) / HexSize;
        return RoundCube(q, r);
    }

    /// <summary>Lists the six corners of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the outline for drawing and for tests of the hex's area.</para>
    /// <para>When to use: When building a hex mesh.</para>
    /// <para>Expected outcome: Six points at angles of 60 * i - 30 degrees from the center, in increasing angle order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<PlanePoint> CornersOf(HexCoordinate hex)
    {
        PlanePoint center = CenterOf(hex);
        var corners = new PlanePoint[CornerCount];
        for (int i = 0; i < CornerCount; i++)
        {
            double radians = (CornerStepDegrees * i + CornerStartDegrees) * Math.PI / 180.0;
            corners[i] = new PlanePoint(center.X + (HexSize * Math.Cos(radians)), center.Z + (HexSize * Math.Sin(radians)));
        }

        return corners;
    }

    /// <summary>Rounds fractional axial coordinates to the nearest hex by way of cube coordinates.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds Q, R and S separately, then recomputes the one that rounding changed most so the three still sum to zero.</para>
    /// <para>When to use: Only from <see cref="HexAt"/>.</para>
    /// <para>Expected outcome: The hex nearest to the fractional position.</para>
    /// </remarks>
    /// <exception cref="OverflowException">The position is not finite, or too far away for an integer coordinate.</exception>
    private static HexCoordinate RoundCube(double q, double r)
    {
        double s = -q - r;
        double roundedQ = Math.Round(q, MidpointRounding.AwayFromZero);
        double roundedR = Math.Round(r, MidpointRounding.AwayFromZero);
        double roundedS = Math.Round(s, MidpointRounding.AwayFromZero);
        double dq = Math.Abs(roundedQ - q);
        double dr = Math.Abs(roundedR - r);
        double ds = Math.Abs(roundedS - s);

        if (dq > dr && dq > ds)
        {
            roundedQ = -roundedR - roundedS;
        }
        else if (dr > ds)
        {
            roundedR = -roundedQ - roundedS;
        }

        return new HexCoordinate(checked((int)roundedQ), checked((int)roundedR));
    }
}
