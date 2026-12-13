using System.Collections.Immutable;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Orders;

/// <summary>The orders of one turn that the client holds until Ready.</summary>
/// <remarks>
/// <para>Purpose: Ranged attacks, strikes, ferries, drops and launches stay in the client until Ready, while marches go to the host at once as standing orders. This is the set of the first kind.</para>
/// <para>When to use: Keep one for the turn. Replace it with the result of each change, and send <see cref="ToOrderSet"/> with Ready.</para>
/// <para>Expected outcome: An immutable set. A new draft replaces the unit's earlier draft of the same kind. An air unit holds at most one of strike, ferry and drop, because the host refuses a whole Ready when one unit has two of them, and the newest wins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OrderDrafts
{
    /// <summary>The set with no drafts.</summary>
    /// <remarks>
    /// <para>Purpose: A new turn starts here, and so does a cleared set.</para>
    /// <para>When to use: At the start of every turn.</para>
    /// <para>Expected outcome: A set with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static OrderDrafts Empty { get; } = new();

    /// <summary>The ranged attacks.</summary>
    /// <remarks>
    /// <para>Purpose: One per firing unit.</para>
    /// <para>When to use: When listing or drawing attacks.</para>
    /// <para>Expected outcome: The attacks, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RangedAttack> RangedAttacks { get; init; } = [];

    /// <summary>The air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: One per striking air unit, never beside a ferry or a drop of the same unit.</para>
    /// <para>When to use: When listing or drawing strikes.</para>
    /// <para>Expected outcome: The strikes, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirStrike> AirStrikes { get; init; } = [];

    /// <summary>The ferries.</summary>
    /// <remarks>
    /// <para>Purpose: One per ferrying air unit, never beside a strike or a drop of the same unit.</para>
    /// <para>When to use: When listing or drawing ferries.</para>
    /// <para>Expected outcome: The ferries, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<FerryOrder> Ferries { get; init; } = [];

    /// <summary>The air drops.</summary>
    /// <remarks>
    /// <para>Purpose: One per dropping air unit, never beside a strike or a ferry of the same unit.</para>
    /// <para>When to use: When listing or drawing drops.</para>
    /// <para>Expected outcome: The drops, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirDropOrder> AirDrops { get; init; } = [];

    /// <summary>The missile launches.</summary>
    /// <remarks>
    /// <para>Purpose: One per launching missile.</para>
    /// <para>When to use: When listing or drawing launches.</para>
    /// <para>Expected outcome: The launches, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MissileLaunch> MissileLaunches { get; init; } = [];

    /// <summary>The number of drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the Orders tab and Ready say how many orders are queued.</para>
    /// <para>When to use: When showing a count.</para>
    /// <para>Expected outcome: The sum over all five kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => RangedAttacks.Length + AirStrikes.Length + Ferries.Length + AirDrops.Length + MissileLaunches.Length;

    /// <summary>Tells whether a unit holds a draft.</summary>
    /// <remarks>
    /// <para>Purpose: The selection panel marks a unit that has an order.</para>
    /// <para>When to use: When drawing a unit's row.</para>
    /// <para>Expected outcome: True when any draft names the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public bool Has(UnitId unit) =>
        RangedAttacks.Any(order => order.Unit == unit) || AirStrikes.Any(order => order.Unit == unit) || Ferries.Any(order => order.Unit == unit)
        || AirDrops.Any(order => order.Unit == unit) || MissileLaunches.Any(order => order.Unit == unit);

    /// <summary>Adds a ranged attack, replacing the unit's earlier one.</summary>
    /// <remarks>
    /// <para>Purpose: A unit fires at one target a turn.</para>
    /// <para>When to use: After the planner accepts an attack.</para>
    /// <para>Expected outcome: A new set with the attack last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The attack.</param>
    public OrderDrafts With(RangedAttack order) => this with { RangedAttacks = [.. RangedAttacks.Where(other => other.Unit != order.Unit), order] };

    /// <summary>Adds an air strike, replacing the unit's earlier strike, ferry or drop.</summary>
    /// <remarks>
    /// <para>Purpose: The newest of the three wins, because the host refuses a Ready in which one air unit has two of them.</para>
    /// <para>When to use: After the planner accepts a strike.</para>
    /// <para>Expected outcome: A new set with the strike last and no other air order of the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The strike.</param>
    public OrderDrafts With(AirStrike order) => WithoutAirOrders(order.Unit) with { AirStrikes = [.. AirStrikes.Where(other => other.Unit != order.Unit), order] };

    /// <summary>Adds a ferry, replacing the unit's earlier strike, ferry or drop.</summary>
    /// <remarks>
    /// <para>Purpose: The newest of the three wins.</para>
    /// <para>When to use: After the planner accepts a ferry.</para>
    /// <para>Expected outcome: A new set with the ferry last and no other air order of the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The ferry.</param>
    public OrderDrafts With(FerryOrder order) => WithoutAirOrders(order.Unit) with { Ferries = [.. WithoutAirOrders(order.Unit).Ferries, order] };

    /// <summary>Adds an air drop, replacing the unit's earlier strike, ferry or drop.</summary>
    /// <remarks>
    /// <para>Purpose: The newest of the three wins.</para>
    /// <para>When to use: After the planner accepts a drop.</para>
    /// <para>Expected outcome: A new set with the drop last and no other air order of the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The drop.</param>
    public OrderDrafts With(AirDropOrder order) => WithoutAirOrders(order.Unit) with { AirDrops = [.. WithoutAirOrders(order.Unit).AirDrops, order] };

    /// <summary>Adds a missile launch, replacing the unit's earlier one.</summary>
    /// <remarks>
    /// <para>Purpose: A missile launches once.</para>
    /// <para>When to use: After the planner accepts a launch.</para>
    /// <para>Expected outcome: A new set with the launch last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The launch.</param>
    public OrderDrafts With(MissileLaunch order) => this with { MissileLaunches = [.. MissileLaunches.Where(other => other.Unit != order.Unit), order] };

    /// <summary>Removes every draft of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Cancelling a row of the Orders tab removes that unit's order only.</para>
    /// <para>When to use: When the player cancels a draft.</para>
    /// <para>Expected outcome: A new set without the unit's drafts. Other units are untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public OrderDrafts Without(UnitId unit) => this with
    {
        RangedAttacks = [.. RangedAttacks.Where(order => order.Unit != unit)],
        AirStrikes = [.. AirStrikes.Where(order => order.Unit != unit)],
        Ferries = [.. Ferries.Where(order => order.Unit != unit)],
        AirDrops = [.. AirDrops.Where(order => order.Unit != unit)],
        MissileLaunches = [.. MissileLaunches.Where(order => order.Unit != unit)],
    };

    /// <summary>Keeps only the drafts of units that still exist.</summary>
    /// <remarks>
    /// <para>Purpose: A new view may no longer list a unit that held a draft.</para>
    /// <para>When to use: Each time a view arrives.</para>
    /// <para>Expected outcome: A new set without the drafts of units outside the given set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="present">The units that exist.</param>
    public OrderDrafts KeepingUnits(IReadOnlySet<UnitId> present) => this with
    {
        RangedAttacks = [.. RangedAttacks.Where(order => present.Contains(order.Unit))],
        AirStrikes = [.. AirStrikes.Where(order => present.Contains(order.Unit))],
        Ferries = [.. Ferries.Where(order => present.Contains(order.Unit))],
        AirDrops = [.. AirDrops.Where(order => present.Contains(order.Unit))],
        MissileLaunches = [.. MissileLaunches.Where(order => present.Contains(order.Unit))],
    };

    /// <summary>Turns the drafts into the set that Ready sends.</summary>
    /// <remarks>
    /// <para>Purpose: Marches are standing orders on the host, so the set has no moves.</para>
    /// <para>When to use: When the player presses Ready.</para>
    /// <para>Expected outcome: An order set with the five kinds and an empty list of moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderSet ToOrderSet() => new()
    {
        Moves = [],
        RangedAttacks = RangedAttacks,
        AirStrikes = AirStrikes,
        Ferries = Ferries,
        AirDrops = AirDrops,
        MissileLaunches = MissileLaunches,
    };

    /// <summary>Removes a unit's strike, ferry and drop.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the three air additions.</para>
    /// <para>When to use: Before adding an air order.</para>
    /// <para>Expected outcome: A set where the unit holds no air order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    private OrderDrafts WithoutAirOrders(UnitId unit) => this with
    {
        AirStrikes = [.. AirStrikes.Where(order => order.Unit != unit)],
        Ferries = [.. Ferries.Where(order => order.Unit != unit)],
        AirDrops = [.. AirDrops.Where(order => order.Unit != unit)],
    };
}
