using System.Collections.Immutable;

namespace AgentWars.Presentation.Symbols;

/// <summary>The outline of one unit symbol, read from its SVG file.</summary>
/// <remarks>
/// <para>Purpose: Holds the closed, flattened contours of the symbol's shapes in the file's own coordinates, with the view box that maps them to the coin.</para>
/// <para>When to use: Made by <see cref="SymbolSvgReader"/> and read by <see cref="SymbolRegion"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The symbol's name, such as <c>air</c>.</param>
/// <param name="ViewBox">The file's view box: its left, its top, its width and its height.</param>
/// <param name="Contours">Each closed contour, as points in the file's coordinates. The last point is not repeated.</param>
public sealed record SymbolOutline(
    string Name,
    (double MinX, double MinY, double Width, double Height) ViewBox,
    ImmutableArray<ImmutableArray<(double X, double Y)>> Contours);
