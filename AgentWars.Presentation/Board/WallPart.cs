using System.Collections.Immutable;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>One solid part of a fortification wall: a bastion, or the curtain wall.</summary>
/// <remarks>
/// <para>Purpose: A part is a line with a width and a height, which is all that a mesh or a flat drawing needs.</para>
/// <para>When to use: Made by <see cref="FortificationWalls.Parts"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Line">The center line. A bastion's runs from one arm's end through the corner to the other's, and a curtain's holds the wall line's corners.</param>
/// <param name="Closed">Whether the line returns to its start, as the curtain's does.</param>
/// <param name="Width">The width across the line.</param>
/// <param name="Height">The height above the terrain.</param>
public sealed record WallPart(ImmutableArray<PlanePoint> Line, bool Closed, double Width, double Height);

/// <summary>The two outlines of a wall part, half its width to each side of its line.</summary>
/// <remarks>
/// <para>Purpose: The sides of a wall, with sharp corners.</para>
/// <para>When to use: Made by <see cref="FortificationWalls.Band"/>.</para>
/// <para>Expected outcome: One point on each side for each point of the line. For the parts of <see cref="FortificationWalls.Parts"/>, <paramref name="Inner"/> is toward the hex's middle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Inner">The side on the left of the line's direction.</param>
/// <param name="Outer">The side on the right.</param>
public readonly record struct WallBand(ImmutableArray<PlanePoint> Inner, ImmutableArray<PlanePoint> Outer);

/// <summary>A place along a wall part where the terrain's height is read.</summary>
/// <remarks>
/// <para>Purpose: A wall follows the hill, and its cap is level from side to side.</para>
/// <para>When to use: Made by <see cref="FortificationWalls.Samples"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Center">The point on the line.</param>
/// <param name="Inner">The point on the inner side.</param>
/// <param name="Outer">The point on the outer side.</param>
public readonly record struct WallSample(PlanePoint Center, PlanePoint Inner, PlanePoint Outer);
