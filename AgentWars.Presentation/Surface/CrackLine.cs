using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>One crack of a pattern.</summary>
/// <remarks>
/// <para>Purpose: The geometry of a crack on the face and on the side wall.</para>
/// <para>When to use: By <see cref="CrackMesh"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Angle">Where it starts on the rim, in radians.</param>
/// <param name="Width">How heavy the line is.</param>
/// <param name="Face">The points across the top face, in shares of the radius, rim first.</param>
/// <param name="Branch">A short side crack on the face, or empty.</param>
/// <param name="Side">The points down the wall, as an angle and a height from 1 at the top to 0 at the foot.</param>
/// <param name="Notch">Whether the rim is chipped here.</param>
public sealed record CrackLine(
    double Angle,
    double Width,
    ImmutableArray<(double X, double Z)> Face,
    ImmutableArray<(double X, double Z)> Branch,
    ImmutableArray<(double Angle, double Height)> Side,
    bool Notch);
