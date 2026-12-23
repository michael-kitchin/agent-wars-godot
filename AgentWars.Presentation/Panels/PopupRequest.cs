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
    /// <summary>The x of the click.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the x of the click.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AnchorX { get; init; }

    /// <summary>The y of the click.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the y of the click.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AnchorY { get; init; }

    /// <summary>The popup's width.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the popup's width.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Width { get; init; }

    /// <summary>The popup's height.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the popup's height.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Height { get; init; }

    /// <summary>The window's width.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the window's width.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ViewportWidth { get; init; }

    /// <summary>The window's height.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the window's height.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ViewportHeight { get; init; }

    /// <summary>How far below and to the right of the click the popup opens.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how far below and to the right of the click the popup opens.</para>
    /// <para>When to use: Set it when a <see cref="PopupRequest"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Offset { get; init; }
}
