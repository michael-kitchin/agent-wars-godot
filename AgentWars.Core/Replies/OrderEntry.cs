using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Replies;

/// <summary>One row of the <c>orders</c> list after it is read, or the reason it was dropped.</summary>
/// <remarks>
/// <para>Purpose: The reference reads each order row and applies it in one step. The port reads every row first, and keeps the rows and their drop reasons in the order the model wrote them, so the step that applies them can put a reason from an earlier row's effect in its place.</para>
/// <para>When to use: Read from <see cref="ParsedReply.Orders"/>.</para>
/// <para>Expected outcome: One of the nested records. Reading changes nothing in the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record OrderEntry
{
    /// <summary>A row the reader refused, with the reason the model is told.</summary>
    /// <param name="Reason">The reason.</param>
    /// <param name="Action">The action of the row as written, or null when the row had no unit.</param>
    /// <param name="Unit">The unit ID as written, or null when the row had none.</param>
    public sealed record Dropped(string Reason, string? Action, string? Unit) : OrderEntry;

    /// <summary>An <c>assign_order</c> row.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    /// <param name="Order">The order object as written, or null when it was not an object.</param>
    /// <param name="Cells">The cells of the hex codes in its destination, defend hex and waypoints, by code. A code that is not on the map is missing.</param>
    public sealed record AssignOrder(string Unit, JsonObject? Order, ImmutableDictionary<string, HexCell> Cells) : OrderEntry;

    /// <summary>A <c>cancel_order</c> row.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    public sealed record CancelOrder(string Unit) : OrderEntry;

    /// <summary>An <c>explicit_move</c> row.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    /// <param name="Destination">The destination.</param>
    public sealed record ExplicitMove(string Unit, HexCell Destination) : OrderEntry;

    /// <summary>A <c>ranged_attack</c> row.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    /// <param name="Target">The cell of the target hex, or of the target unit.</param>
    public sealed record RangedAttack(string Unit, HexCell Target) : OrderEntry;

    /// <summary>A <c>transport_move</c> row, which moves the ship that carries the unit.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    /// <param name="Ship">The ship's unit ID.</param>
    /// <param name="Code">The destination hex code as written.</param>
    /// <param name="Destination">The destination, or null when the code is not on the map.</param>
    public sealed record TransportMove(string Unit, string Ship, string Code, HexCell? Destination) : OrderEntry;

    /// <summary>A <c>disembark</c> row.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    /// <param name="Code">The destination hex code as written.</param>
    /// <param name="Destination">The landing cell, or null when the code is not on the map.</param>
    public sealed record Disembark(string Unit, string Code, HexCell? Destination) : OrderEntry;

    /// <summary>An <c>embark</c> row.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    /// <param name="Ship">The ship's unit ID.</param>
    public sealed record Embark(string Unit, string Ship) : OrderEntry;
}
