using System.Collections.Immutable;

namespace AgentWars.Presentation.Symbols;

/// <summary>The triangles of one raised unit symbol, in the coin's own space.</summary>
/// <remarks>
/// <para>Purpose: The engine turns this into a mesh. Each position has a shade from 0 to 1 that the engine uses as a vertex color: the top face has shade 1 so it shows the glyph's color exactly, and each side quad has one flat shade from the light.</para>
/// <para>When to use: Made by <see cref="SymbolRelief"/> and cached by <see cref="UnitSymbols"/>.</para>
/// <para>Expected outcome: Every triangle, seen from +Y with +Z down the picture, is clockwise on the screen, which the engine draws as a front face. The indices of the side quads come first and those of the top face last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Positions">The vertices.</param>
/// <param name="Shades">One shade for each position.</param>
/// <param name="Indices">The triangles, three indices each.</param>
public sealed record SymbolMeshData(
    ImmutableArray<(double X, double Y, double Z)> Positions,
    ImmutableArray<double> Shades,
    ImmutableArray<int> Indices);
