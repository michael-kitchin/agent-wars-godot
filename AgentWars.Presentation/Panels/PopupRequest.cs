namespace AgentWars.Presentation.Panels;

/// <summary>The sizes and the anchor of a popup that opens beside a click.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>AnchoredPopupPlacementArgs</c>, and keeps <see cref="PopupPlacement.Place"/> to one parameter.</para>
/// <para>When to use: Built by the stack callout when it opens.</para>
/// <para>Expected outcome: An immutable value. All sizes are in pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct PopupRequest
{
    /// <summary>The horizontal position of the click that opens the popup.</summary>
    /// <remarks>
    /// <para>Purpose: Sets where the popup's left edge starts before it is kept inside the window.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it when it opens a popup beside a click; <see cref="PopupPlacement.Place"/> reads it.</para>
    /// <para>Expected outcome: Pixels from the window's left edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AnchorX { get; init; }

    /// <summary>The vertical position of the click that opens the popup.</summary>
    /// <remarks>
    /// <para>Purpose: Sets where the popup's top edge starts before it is kept inside the window.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it when it opens a popup beside a click; <see cref="PopupPlacement.Place"/> reads it.</para>
    /// <para>Expected outcome: Pixels from the window's top edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AnchorY { get; init; }

    /// <summary>The width of the popup to place.</summary>
    /// <remarks>
    /// <para>Purpose: Limits how far right the popup may start so that its right edge stays inside the window.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it when it opens a popup beside a click; <see cref="PopupPlacement.Place"/> reads it.</para>
    /// <para>Expected outcome: Pixels. A popup wider than the window starts at the left edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Width { get; init; }

    /// <summary>The height of the popup to place.</summary>
    /// <remarks>
    /// <para>Purpose: Limits how far down the popup may start so that its bottom edge stays inside the window.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it when it opens a popup beside a click; <see cref="PopupPlacement.Place"/> reads it.</para>
    /// <para>Expected outcome: Pixels. A popup taller than the window starts at the top edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Height { get; init; }

    /// <summary>The width of the window the popup must fit in.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the right edge that the popup is kept inside.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it when it opens a popup beside a click; <see cref="PopupPlacement.Place"/> reads it.</para>
    /// <para>Expected outcome: Pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ViewportWidth { get; init; }

    /// <summary>The height of the window the popup must fit in.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the bottom edge that the popup is kept inside.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it when it opens a popup beside a click; <see cref="PopupPlacement.Place"/> reads it.</para>
    /// <para>Expected outcome: Pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ViewportHeight { get; init; }

    /// <summary>How far below and to the right of the click the popup opens.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the popup from covering the point that was clicked.</para>
    /// <para>When to use: <c>PopupLayer</c> sets it to 12; <see cref="PopupPlacement.Place"/> adds it to both anchor coordinates.</para>
    /// <para>Expected outcome: Pixels added to each anchor coordinate before the popup is kept inside the window; zero opens it at the click.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Offset { get; init; }
}
