namespace AgentWars.Presentation.Surface;

/// <summary>A point or a direction in a terrain model's own space.</summary>
/// <remarks>
/// <para>Purpose: The models that carry lines are built here, where they can be tested, and this project has no engine vector.</para>
/// <para>When to use: In <see cref="HintMeshData"/> and <see cref="HintEdges"/>.</para>
/// <para>Expected outcome: An immutable value with Y up.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">Across.</param>
/// <param name="Y">Up.</param>
/// <param name="Z">Along.</param>
public readonly record struct HintPoint(double X, double Y, double Z)
{
    /// <summary>The sum of two.</summary>
    public static HintPoint operator +(HintPoint a, HintPoint b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    /// <summary>The difference of two.</summary>
    public static HintPoint operator -(HintPoint a, HintPoint b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>A multiple.</summary>
    public static HintPoint operator *(HintPoint a, double factor) => new(a.X * factor, a.Y * factor, a.Z * factor);

    /// <summary>The length of the direction.</summary>
    public double Length => Math.Sqrt(Dot(this));

    /// <summary>The dot product.</summary>
    /// <param name="other">The other direction.</param>
    public double Dot(HintPoint other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);

    /// <summary>The cross product.</summary>
    /// <param name="other">The other direction.</param>
    public HintPoint Cross(HintPoint other) => new((Y * other.Z) - (Z * other.Y), (Z * other.X) - (X * other.Z), (X * other.Y) - (Y * other.X));

    /// <summary>The direction at length 1, or zero.</summary>
    public HintPoint Normalized() => Length is var length && length > 0.0 ? this * (1.0 / length) : default;

    /// <summary>The direction tipped about the X axis and then turned about the Y axis, as the engine turns a model.</summary>
    /// <param name="tilt">The turn about X, in radians.</param>
    /// <param name="yaw">The turn about Y, in radians.</param>
    public HintPoint Turned(double tilt, double yaw)
    {
        double y = (Y * Math.Cos(tilt)) - (Z * Math.Sin(tilt));
        double z = (Y * Math.Sin(tilt)) + (Z * Math.Cos(tilt));
        return new((X * Math.Cos(yaw)) + (z * Math.Sin(yaw)), y, (z * Math.Cos(yaw)) - (X * Math.Sin(yaw)));
    }
}
