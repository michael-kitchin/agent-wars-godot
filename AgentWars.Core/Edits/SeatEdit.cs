using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Units;

namespace AgentWars.Core.Edits;

/// <summary>One change that a seat asks for while it plans.</summary>
/// <remarks>
/// <para>Purpose: Gives every kind of planning change one shape, so the host takes edits from a client and from a commander the same way and checks them in one place.</para>
/// <para>When to use: A client or commander builds one and the host passes it to <see cref="SeatEdits.Apply"/> with the seat that sent it.</para>
/// <para>Expected outcome: A value that names what to change and nothing about who asks. The seat comes from the connection, never from the edit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record SeatEdit;

/// <summary>Gives a unit a standing order.</summary>
/// <remarks>
/// <para>Purpose: A march, defend, patrol, pursue or hold-fire order, with the same fields as <see cref="StandingOrderRequest"/>.</para>
/// <para>When to use: While the seat plans.</para>
/// <para>Expected outcome: The unit has the order, or the seat is told why not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit to command.</param>
/// <param name="Type">The kind of order.</param>
/// <param name="Target">The destination or the post to defend, where the kind needs one.</param>
/// <param name="TargetUnit">The unit to pursue, where the kind needs one.</param>
/// <param name="MaxDistance">The farthest a unit goes from its post, or null for the default.</param>
/// <param name="Waypoints">The waypoints of a patrol.</param>
/// <param name="AvoidsEnemies">Whether a march keeps away from known enemies, or null for the seat's default.</param>
public sealed record AssignOrderEdit(UnitId Unit, StandingOrderType Type, HexCell? Target, UnitId? TargetUnit, int? MaxDistance, ImmutableArray<HexCell> Waypoints, bool? AvoidsEnemies) : SeatEdit
{
    /// <summary>Whether a march fires at the nearest enemy on the way.</summary>
    /// <remarks>
    /// <para>Purpose: Only a march reads it. Null means false.</para>
    /// <para>When to use: For march orders.</para>
    /// <para>Expected outcome: True, false or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? EngagesEnRoute { get; init; }
}

/// <summary>Cancels a unit's standing order.</summary>
/// <remarks>
/// <para>Purpose: Lets a seat take back an order.</para>
/// <para>When to use: While the seat plans.</para>
/// <para>Expected outcome: The unit has no standing order, or the seat is told that it had none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit whose order goes.</param>
public sealed record CancelOrderEdit(UnitId Unit) : SeatEdit;

/// <summary>Replaces a hex's build queue.</summary>
/// <remarks>
/// <para>Purpose: A queue is changed by sending the whole list, so the protocol needs no row IDs that could show another seat's edits.</para>
/// <para>When to use: While the seat plans, for a hex it controls.</para>
/// <para>Expected outcome: The hex holds the entries that can be built there. A refusal for the first entry that cannot is given with the state that applied the rest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Entries">The new queue, in order.</param>
public sealed record SetQueueEdit(HexCell Cell, ImmutableArray<QueueEntry> Entries) : SeatEdit;

/// <summary>Turns the keep-building choice of a hex on or off.</summary>
/// <remarks>
/// <para>Purpose: Keep building repeats the last item when a queue runs dry.</para>
/// <para>When to use: While the seat plans, for a hex it controls.</para>
/// <para>Expected outcome: The choice is set, or the seat is told why not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="KeepBuilding">True to keep building.</param>
public sealed record KeepBuildingEdit(HexCell Cell, bool KeepBuilding) : SeatEdit;

/// <summary>Places a hire order.</summary>
/// <remarks>
/// <para>Purpose: Raises new mercenaries or rehires a Neutral unit.</para>
/// <para>When to use: While the seat plans.</para>
/// <para>Expected outcome: The order is placed with its fee reserved, or the seat is told why not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hiring">Raise or rehire. It is not called Kind, because that is the name of the field that tells edit types apart on the wire.</param></param>
/// <param name="Cell">The hex where the units appear.</param>
/// <param name="Type">The unit type to raise.</param>
/// <param name="Count">How many to raise.</param>
/// <param name="NeutralUnit">The Neutral unit to rehire, for a rehire.</param>
public sealed record PlaceHireEdit(HireKind Hiring, HexCell Cell, UnitType Type, int Count, UnitId? NeutralUnit) : SeatEdit;

/// <summary>Removes a hire order.</summary>
/// <remarks>
/// <para>Purpose: Returns the reserved fee.</para>
/// <para>When to use: While the seat plans.</para>
/// <para>Expected outcome: The order is gone, or the seat is told that it has no such order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The order's number for this seat.</param>
public sealed record RemoveHireEdit(int Number) : SeatEdit;

/// <summary>Dismisses a mercenary.</summary>
/// <remarks>
/// <para>Purpose: Stops paying a mercenary's upkeep.</para>
/// <para>When to use: While the seat plans.</para>
/// <para>Expected outcome: The unit becomes Neutral, or the seat is told why not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The mercenary.</param>
public sealed record DismissMercenaryEdit(UnitId Unit) : SeatEdit;

/// <summary>Changes one cargo slot of a ship or an air unit.</summary>
/// <remarks>
/// <para>Purpose: Loads a land unit into a slot, replaces its occupant, or unloads the slot, with immediate effect.</para>
/// <para>When to use: While the seat plans. Every seat may use it.</para>
/// <para>Expected outcome: The unit rides on the carrier, or the seat is told why not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Carrier">The ship or air unit.</param>
/// <param name="Slot">The slot, counted from 1.</param>
/// <param name="Unit">The unit to load, or null to unload the slot.</param>
public sealed record SetCargoSlotEdit(UnitId Carrier, int Slot, UnitId? Unit) : SeatEdit;
