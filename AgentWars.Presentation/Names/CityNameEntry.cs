using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Names;

/// <summary>A named city cell, as the map holds it.</summary>
/// <remarks>
/// <para>Purpose: What does not change while a map is shown: the label, the strategic hex that holds the cell, and where the cell is.</para>
/// <para>When to use: Made once for each named cell by <see cref="CityNameTable"/>.</para>
/// <para>Expected outcome: World units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The cell's id.</param>
/// <param name="Text">The label, with ties written as <c>Alpha / Beta</c>.</param>
/// <param name="Parent">The strategic hex that holds the cell.</param>
/// <param name="X">The cell's middle x, in the map's own world.</param>
/// <param name="Z">The cell's middle z.</param>
/// <param name="Span">The cell's width across its flats.</param>
public sealed record CityNameEntry(string Key, string Text, HexCell Parent, double X, double Z, double Span);
