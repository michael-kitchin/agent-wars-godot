namespace AgentWars.Presentation.Panels;

/// <summary>The sizes and the anchor of a popup that opens beside a click.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>AnchoredPopupPlacementArgs</c>, and keeps <see cref="PopupPlacement.Place"/> to one parameter.</para>
/// <para>When to use: Built by the stack callout when it opens.</para>
/// <para>Expected outcome: An immutable value. All sizes are in pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AnchorX">The x of the click.</param>
/// <param name="AnchorY">The y of the click.</param>
/// <param name="Width">The popup's width.</param>
/// <param name="Height">The popup's height.</param>
/// <param name="ViewportWidth">The window's width.</param>
/// <param name="ViewportHeight">The window's height.</param>
/// <param name="Offset">How far below and to the right of the click the popup opens.</param>
public readonly record struct PopupRequest(double AnchorX, double AnchorY, double Width, double Height, double ViewportWidth, double ViewportHeight, double Offset);
