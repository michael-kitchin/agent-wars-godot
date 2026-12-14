using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Build;

/// <summary>One button that opens a hex's build popup.</summary>
/// <remarks>
/// <para>Purpose: What a map marker shows: the hex, the production text, whether its popup is the open one, and whether units or glyphs share the hex.</para>
/// <para>When to use: In the list that <see cref="BuildMarkers.Of"/> returns.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Text">The production text, such as the mark and the points.</param>
/// <param name="Tip">The marker's tip sentence.</param>
/// <param name="Selected">Whether the hex is in the build selection.</param>
/// <param name="Crowded">Whether a unit or a port glyph shares the hex, so the marker sits lower.</param>
public sealed record BuildMarker(HexCell Cell, string Text, string Tip, bool Selected, bool Crowded);
