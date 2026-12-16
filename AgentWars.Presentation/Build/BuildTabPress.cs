using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Build;

/// <summary>What a press on a Build tab card was on.</summary>
/// <remarks>
/// <para>Purpose: Tells a press on the card from a press on the Keep building pill, so the pill never opens a popup or changes the selection.</para>
/// <para>When to use: Raised by the card, handled by <see cref="BuildTabState.Press"/>.</para>
/// <para>Expected outcome: Row for the card and Keep for the pill.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BuildTabPressKind
{
    /// <summary>A press on the card.</summary>
    /// <remarks>
    /// <para>Purpose: A press on the card opens its hex, or with Shift selects it.</para>
    /// <para>When to use: Raised by the card's own input.</para>
    /// <para>Expected outcome: The state decides what to open or select.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Row,

    /// <summary>A press on the Keep building pill.</summary>
    /// <remarks>
    /// <para>Purpose: A press on the pill only sends the Keep building change.</para>
    /// <para>When to use: Raised by the pill's button.</para>
    /// <para>Expected outcome: The state gives an edit and never an open or a selection change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Keep,
}

/// <summary>A press on a Build tab card.</summary>
/// <remarks>
/// <para>Purpose: Carries the kind, the hex and whether Shift was held.</para>
/// <para>When to use: Raised by the card's control.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What was pressed.</param>
/// <param name="Cell">The card's hex.</param>
/// <param name="Shift">Whether Shift was held.</param>
public sealed record BuildTabPress(BuildTabPressKind Kind, HexCell Cell, bool Shift);
