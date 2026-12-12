namespace AgentWars.Presentation.Surface;

/// <summary>A ray in world space, in double precision.</summary>
/// <remarks>
/// <para>Purpose: Carries where a ray starts and which way it goes. World X runs east, Y up and Z south.</para>
/// <para>When to use: As the input of <see cref="GroundRay.Cast"/> and <see cref="SurfacePicker"/>.</para>
/// <para>Expected outcome: A value that compares by its six numbers. The direction need not have length 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="OriginX">The start's X.</param>
/// <param name="OriginY">The start's Y.</param>
/// <param name="OriginZ">The start's Z.</param>
/// <param name="DirectionX">The direction's X.</param>
/// <param name="DirectionY">The direction's Y.</param>
/// <param name="DirectionZ">The direction's Z.</param>
public readonly record struct GroundRayStart(double OriginX, double OriginY, double OriginZ, double DirectionX, double DirectionY, double DirectionZ);

/// <summary>Where a ray met the ground.</summary>
/// <remarks>
/// <para>Purpose: The hit point and the distance from the ray's start, in world units.</para>
/// <para>When to use: As the result of <see cref="GroundRay.Cast"/>.</para>
/// <para>Expected outcome: A value that compares by its four numbers. X is unwrapped on a wrapping ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The hit's X.</param>
/// <param name="Y">The hit's height.</param>
/// <param name="Z">The hit's Z.</param>
/// <param name="Distance">The distance along the unit direction.</param>
public readonly record struct GroundHit(double X, double Y, double Z, double Distance);
