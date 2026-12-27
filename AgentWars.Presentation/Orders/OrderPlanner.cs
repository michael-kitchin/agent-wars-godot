using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Orders;

/// <summary>Turns a double-click into orders, using the core's own checks on the planning state.</summary>
/// <remarks>
/// <para>Purpose: Decides what a double-click means for the current selection and aim, so a player gets an answer at once. The host judges every order again, and its answer wins.</para>
/// <para>When to use: Build one for each view, from <see cref="PlanningState.From"/>, and call <see cref="Plan"/> for each double-click.</para>
/// <para>Expected outcome: A plan that is all or nothing for the whole selection: one march for each unit, or drafts for each unit, or a single refusal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderPlanner
{
    /// <summary>The refusal for a selection of air and non-air units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text for a grouped march of both.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MixedAirRefusal = "Cannot issue grouped movement for mixed air and non-air units.";

    /// <summary>The refusal for a march that includes a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles never move.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MissileMarchRefusal = "Missiles cannot move. Deselect them to plan a march.";

    /// <summary>The map.</summary>
    private readonly GameMap _map;

    /// <summary>The state rebuilt from the view.</summary>
    private readonly MatchState _state;

    /// <summary>The seat that plans.</summary>
    private readonly SeatId _seat;

    /// <summary>Creates a planner for one view.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the map, the planning state and the seat for every check.</para>
    /// <para>When to use: Once for each view that arrives.</para>
    /// <para>Expected outcome: A planner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="planning">The state from <see cref="PlanningState.From"/>.</param>
    /// <param name="seat">The seat that plans.</param>
    public OrderPlanner(GameMap map, MatchState planning, SeatId seat)
    {
        _map = map;
        _state = planning;
        _seat = seat;
    }

    /// <summary>Decides what a double-click does.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's double-click decision table and its group checks. With no aim, a non-air selection marches, an all-air selection ferries, and a mixed one is refused. With an aim, every selected unit must pass the core's check.</para>
    /// <para>When to use: On each double-click, and for the hover preview of a march.</para>
    /// <para>Expected outcome: A plan. A group refusal names the first unit that fails, as the reference does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="current">The drafts before the click.</param>
    /// <param name="request">What the player did.</param>
    public OrderPlan Plan(OrderDrafts current, PlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Selection.IsDefaultOrEmpty)
        {
            return new OrderPlan(PlanKind.Ignore);
        }

        return request.Mode == AimMode.None ? PlanMovement(current, request) : PlanAimed(current, request);
    }

    /// <summary>Plans a march or a ferry.</summary>
    /// <remarks>
    /// <para>Purpose: The double-click without an aim.</para>
    /// <para>When to use: By <see cref="Plan"/>.</para>
    /// <para>Expected outcome: A plan, following the table of the order lifecycle document.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="current">The drafts before the click.</param>
    /// <param name="request">The request.</param>
    private OrderPlan PlanMovement(OrderDrafts current, PlanRequest request)
    {
        ImmutableArray<UnitId> units = request.Selection;
        bool allThere = units.All(unit => _state.Units.FirstOrDefault(candidate => candidate.Id == unit)?.Cell == request.Target);
        bool anyMissile = units.Any(unit => unit.Type == UnitType.Missile);
        bool anyAir = units.Any(unit => unit.Type == UnitType.Air);
        bool anyGround = units.Any(unit => unit.Type is not (UnitType.Air or UnitType.Missile));
        if (allThere)
        {
            return new OrderPlan(request.OnPiece ? PlanKind.Ignore : PlanKind.Deselect);
        }

        if (anyMissile)
        {
            return units.All(unit => unit.Type == UnitType.Missile)
                ? new OrderPlan(request.OnPiece ? PlanKind.Ignore : PlanKind.Deselect)
                : Refuse(MissileMarchRefusal);
        }

        if (anyAir && anyGround)
        {
            return Refuse(MixedAirRefusal);
        }

        return anyAir ? PlanFerry(current, request) : PlanMarch(request);
    }

    /// <summary>Plans a grouped march.</summary>
    /// <remarks>
    /// <para>Purpose: One standing order for each unit, each checked with the core's assignment rules.</para>
    /// <para>When to use: By <see cref="PlanMovement"/>.</para>
    /// <para>Expected outcome: A march plan, or the first refusal with the unit's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private OrderPlan PlanMarch(PlanRequest request)
    {
        ImmutableArray<StandingOrderRequest>.Builder marches = ImmutableArray.CreateBuilder<StandingOrderRequest>();
        foreach (UnitId unit in request.Selection)
        {
            var march = new StandingOrderRequest(unit, StandingOrderType.March) { Target = request.Target };
            StateChange change = StandingOrderAssignment.Assign(_map, _state, Owner.Of(_seat), march);
            if (change.State is null)
            {
                return Refuse(Named(unit, change.Refusal));
            }

            marches.Add(march);
        }

        return new OrderPlan(PlanKind.March) { Marches = marches.ToImmutable() };
    }

    /// <summary>Plans a ferry for an all-air selection.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry is legal over a chain of the seat's intact airports. Units already based there are skipped.</para>
    /// <para>When to use: By <see cref="PlanMovement"/>.</para>
    /// <para>Expected outcome: A drafts plan, a deselect when it is illegal on empty ground, or a refusal when it is illegal on a coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="current">The drafts before the click.</param>
    /// <param name="request">The request.</param>
    private OrderPlan PlanFerry(OrderDrafts current, PlanRequest request)
    {
        OrderDrafts drafts = current;
        int valid = 0;
        string? ignored = null;
        foreach (UnitId unit in request.Selection)
        {
            var order = new FerryOrder(unit, request.Target);
            string? problem = AirRules.Check(_map, _state, _seat, order);
            if (problem is null)
            {
                drafts = drafts.With(order);
                valid++;
            }
            else if (string.Equals(problem, FerryRoutes.AlreadyBased, StringComparison.Ordinal))
            {
                ignored ??= Named(unit, problem);
            }
            else
            {
                return request.OnPiece ? Refuse(Named(unit, problem)) : new OrderPlan(PlanKind.Deselect);
            }
        }

        return valid > 0 ? new OrderPlan(PlanKind.Drafts) { Drafts = drafts } : request.OnPiece ? Refuse(ignored ?? "No selected units for ferry targeting") : new OrderPlan(PlanKind.Deselect);
    }

    /// <summary>Plans a ranged attack, strike, drop or launch.</summary>
    /// <remarks>
    /// <para>Purpose: Every selected unit must pass the core's check, or nothing is queued.</para>
    /// <para>When to use: By <see cref="Plan"/> when an aim is on.</para>
    /// <para>Expected outcome: A drafts plan with one order per unit, or the first refusal with the unit's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="current">The drafts before the click.</param>
    /// <param name="request">The request.</param>
    private OrderPlan PlanAimed(OrderDrafts current, PlanRequest request)
    {
        OrderDrafts drafts = current;
        foreach (UnitId unit in request.Selection)
        {
            (string? problem, Func<OrderDrafts, OrderDrafts> add) = request.Mode switch
            {
                AimMode.Ranged => Aimed(new RangedAttack(unit, request.Target), order => FireRules.Check(_map, _state, _seat, order), order => drafts => drafts.With(order)),
                AimMode.Strike => Aimed(new AirStrike(unit, request.Target, request.StrikeTarget), order => AirRules.Check(_map, _state, _seat, order), order => drafts => drafts.With(order)),
                AimMode.Drop => Aimed(new AirDropOrder(unit, request.Target), order => AirRules.Check(_map, _state, _seat, order), order => drafts => drafts.With(order)),
                _ => Aimed(new MissileLaunch(unit, request.Target), order => FireRules.Check(_map, _state, _seat, order), order => drafts => drafts.With(order)),
            };
            if (problem is not null)
            {
                return Refuse(Named(unit, problem));
            }

            drafts = add(drafts);
        }

        return new OrderPlan(PlanKind.Drafts) { Drafts = drafts };
    }

    /// <summary>Checks one aimed order and prepares the draft that adds it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the four aimed kinds on one code path.</para>
    /// <para>When to use: By <see cref="PlanAimed"/>.</para>
    /// <para>Expected outcome: The core's refusal, or null, and a function that adds the order to a set of drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="TOrder">The kind of order.</typeparam>
    /// <param name="order">The order to check.</param>
    /// <param name="check">The core's check.</param>
    /// <param name="adder">Makes the function that adds the order.</param>
    private static (string? Problem, Func<OrderDrafts, OrderDrafts> Add) Aimed<TOrder>(TOrder order, Func<TOrder, string?> check, Func<TOrder, Func<OrderDrafts, OrderDrafts>> adder) =>
        (check(order), adder(order));

    /// <summary>Makes a refusal plan.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the code that refuses.</para>
    /// <para>When to use: By the planning methods.</para>
    /// <para>Expected outcome: A refused plan with the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The reason.</param>
    private static OrderPlan Refuse(string text) => new(PlanKind.Refused) { Refusal = text };

    /// <summary>Puts a unit's name in front of a reason, as the reference does for a group.</summary>
    /// <remarks>
    /// <para>Purpose: The player needs to know which unit of the group failed.</para>
    /// <para>When to use: For every refusal of a unit.</para>
    /// <para>Expected outcome: The unit's label, a colon and the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="reason">The reason, or null.</param>
    private static string Named(UnitId unit, string? reason) => $"{UnitLabels.Of(unit)}: {reason ?? "The order was refused."}";
}
