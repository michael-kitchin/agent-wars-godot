using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Board;

/// <summary>One corner of the street overlay.</summary>
/// <remarks>
/// <para>Purpose: Where the overlay is on the ground and where it is on the street grid.</para>
/// <para>When to use: In a <see cref="StreetPatch"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world X.</param>
/// <param name="Z">The world Z.</param>
/// <param name="U">The grid coordinate along the city turn, where 1 is one line spacing and a whole number lies on a line.</param>
/// <param name="V">The grid coordinate at right angles to it.</param>
/// <param name="Lift">The height above the ground, in world units.</param>
public readonly record struct StreetVertex(double X, double Z, double U, double V, double Lift);

/// <summary>The street overlay of one strategic hex, or of a battle map.</summary>
/// <remarks>
/// <para>Purpose: The mesh that the client draws the streets and the paved tint on, clipped to the real outline of each urban cell.</para>
/// <para>When to use: Made by <see cref="StreetGrid"/>.</para>
/// <para>Expected outcome: Triangles whose corners index <see cref="Vertices"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The strategic hex, or the hex fought over.</param>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">Three indices for each triangle.</param>
public sealed record StreetPatch(HexCell Hex, ImmutableArray<StreetVertex> Vertices, ImmutableArray<int> Indices);
