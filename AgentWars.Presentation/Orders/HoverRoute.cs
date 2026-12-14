using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Orders;

/// <summary>What the pointer's hex shows for the units that are selected.</summary>
/// <remarks>
/// <para>Purpose: The reference draws the route that a double-click would order, one for each stack of the selection, and an X on the hovered hex when any selected unit could not take the order.</para>
/// <para>When to use: Built by <see cref="HoverRoutes.For"/> and drawn by the order layer.</para>
/// <para>Expected outcome: Either lines, or an invalid hex, or nothing at all. Never lines and an invalid hex together.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lines">The preview lines, one route for each origin hex.</param>
/// <param name="InvalidAt">The hovered hex when the order is not possible, or null.</param>
public sealed record HoverRoute(ImmutableArray<OrderLineSpec> Lines, HexCell? InvalidAt)
{
    /// <summary>Why the order is not possible, in the words of the rules, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The blocked tip names the reason, so the route keeps it where the X is drawn.</para>
    /// <para>When to use: When <see cref="InvalidAt"/> is set.</para>
    /// <para>Expected outcome: The first refusal of a selected unit, or null for a mixed selection of air and ground units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Refusal { get; init; }

    /// <summary>The hexes that armor of the selection enters after its own, where it must stop.</summary>
    /// <remarks>
    /// <para>Purpose: The effects tip names the rugged, arctic and city hexes that an armor march enters.</para>
    /// <para>When to use: When the order is possible.</para>
    /// <para>Expected outcome: Every hex of an armor unit's route except its first, or an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> ArmorHexes { get; init; } = [];

    /// <summary>Nothing to draw.</summary>
    public static HoverRoute None { get; } = new([], null);
}
