using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Build;

/// <summary>The panel that stands on one hex to show its production.</summary>
/// <remarks>
/// <para>Purpose: Joins what a hex's build marker and its production label said, so one panel in the world replaces both.</para>
/// <para>When to use: In the list that <see cref="BuildPanels.Of"/> returns.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Text">The production text without the hammer sign, which the panel draws as its icon.</param>
/// <param name="Offered">Whether the hex offers the player a build or hire popup. It decides the panel's fill, not whether a press is taken at this moment.</param>
/// <param name="Selected">Whether the hex is in the build selection.</param>
/// <param name="IsHire">Whether the hex only hires.</param>
/// <param name="Tip">The tip sentence of an offered panel, or null.</param>
public sealed record BuildPanel(HexCell Cell, string Text, bool Offered, bool Selected, bool IsHire, string? Tip);
