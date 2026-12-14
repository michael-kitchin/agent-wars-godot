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
    /// <summary>Nothing to draw.</summary>
    public static HoverRoute None { get; } = new([], null);
}
