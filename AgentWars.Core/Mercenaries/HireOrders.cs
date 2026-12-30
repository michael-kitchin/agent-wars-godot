using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>The result of placing or removing a hire order.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state, or the unchanged state and a refusal.</para>
/// <para>When to use: As the result of <see cref="HireOrders"/>.</para>
/// <para>Expected outcome: A refusal of null means the change was made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the change.</param>
/// <param name="Refusal">Why nothing changed, or null.</param>
/// <param name="Number">The number of the order that was placed, or null.</param>
public sealed record HireResult(MatchState State, string? Refusal, int? Number);

/// <summary>Places and removes the hire orders of a seat.</summary>
/// <remarks>
/// <para>Purpose: Placing an order reserves its fee, and removing it returns the fee. Orders are checked against the seat's own perspective, so no refusal tells a seat about a unit or a fortification it cannot see.</para>
/// <para>When to use: When a seat edits its hires during planning.</para>
/// <para>Expected outcome: A <see cref="HireResult"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireOrders
{
    /// <summary>Places a hire order.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the phase, the seat, the count and the hex in the reference's order, then reserves the fee and stores the order under the seat's next number.</para>
    /// <para>When to use: When a seat asks to hire.</para>
    /// <para>Expected outcome: The state with the order and fewer credits, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that hires.</param>
    /// <param name="request">What to hire.</param>
    public static HireResult Place(GameMap map, MatchState state, SeatId seat, HireRequest request)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("{0} places a {1} hire order", seat, request.Kind);
        if (state.Phase != MatchPhase.Planning)
        {
            return Refused(state, HireMessages.NotPlanning);
        }

        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        if (own is null || !own.IsActive)
        {
            return Refused(state, HireMessages.NotActive);
        }

        SeatPerspective view = SeatPerspective.For(map, state, seat);
        return request.Kind == HireKind.Raise ? PlaceRaise(map, state, own, view, request) : PlaceRehire(map, state, own, view, request);
    }

    /// <summary>Removes a hire order.</summary>
    /// <remarks>
    /// <para>Purpose: Drops the order and gives its reserved credits back.</para>
    /// <para>When to use: When a seat withdraws an order during planning.</para>
    /// <para>Expected outcome: The new state, or a refusal when the seat has no such order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="number">The order's number.</param>
    public static HireResult Remove(MatchState state, SeatId seat, int number)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("{0} removes hire order {1}", seat, number);
        if (state.Phase != MatchPhase.Planning)
        {
            return Refused(state, HireMessages.NotPlanning);
        }

        HireOrder? order = state.Seats.FirstOrDefault(candidate => candidate.Id == seat)?.HireOrders.FirstOrDefault(candidate => candidate.Number == number);
        if (order is null)
        {
            return Refused(state, HireMessages.OrderMissing);
        }

        return new HireResult(state.WithSeat(seat, own => own with { Credits = own.Credits + order.ReservedCredits, HireOrders = [.. own.HireOrders.Where(candidate => candidate.Number != number)] }), null, null);
    }

    /// <summary>Places a raise order.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the count, hex, type and shortage checks, and reserves the fee for all units.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="view">The seat's perspective.</param>
    /// <param name="request">The request.</param>
    private static HireResult PlaceRaise(GameMap map, MatchState state, MatchSeat own, SeatPerspective view, HireRequest request)
    {
        if (request.Count is < MercenaryPrices.MinCount or > MercenaryPrices.MaxCount)
        {
            return Refused(state, HireMessages.Count);
        }

        HexHire? hire = HireRules.Evaluate(map, state, own.Id, request.Cell, view);
        if (hire is null)
        {
            return Refused(state, HireMessages.NothingHere);
        }

        if ((hire.Blocked ?? hire.RaiseBlocked) is { } closed)
        {
            return Refused(state, closed);
        }

        if (!hire.RaiseOptions.Any(row => row.Type == request.Type))
        {
            return Refused(state, HireMessages.WrongType);
        }

        RaiseOption option = hire.RaiseOptions.First(row => row.Type == request.Type);

        int used = own.HireOrders.Where(order => order.Kind == HireKind.Raise && order.Cell == request.Cell).Sum(order => BuildRules.UnitCost(map.Profile.Rules, state.Settings, order.Type) * order.Count);
        string? shortage = Shortage(own.Credits, option.Fee * request.Count, option.UnitCost * request.Count, hire.Capacity - used);
        return shortage is not null ? Refused(state, shortage) : Reserve(state, own, request with { NeutralUnit = null }, option.Fee * request.Count);
    }

    /// <summary>Places a rehire order.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the Neutral unit in the seat's perspective, checks its hex, and refuses a second order for the same unit.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: The result. A unit the seat cannot see gets the same refusal as a unit that cannot be hired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="view">The seat's perspective.</param>
    /// <param name="request">The request.</param>
    private static HireResult PlaceRehire(GameMap map, MatchState state, MatchSeat own, SeatPerspective view, HireRequest request)
    {
        MatchUnit? unit = view.Units.FirstOrDefault(candidate => candidate.Id == request.NeutralUnit && candidate.Owner == Owner.Neutral);
        if (unit is null || !MercenaryPrices.IsHireable(unit.Type) || HireRules.Evaluate(map, state, own.Id, unit.Cell, view) is not { } hire)
        {
            return Refused(state, HireMessages.NotEligible);
        }

        if (hire.Blocked is { } closed)
        {
            return Refused(state, closed);
        }

        if (!hire.Rehires.Any(row => row.Unit == unit.Id))
        {
            return Refused(state, HireMessages.NotEligible);
        }

        RehireCandidate candidate = hire.Rehires.First(row => row.Unit == unit.Id);

        if (own.HireOrders.Any(order => order.Kind == HireKind.Rehire && order.NeutralUnit == unit.Id))
        {
            return Refused(state, HireMessages.AlreadyOrdered);
        }

        return Reserve(state, own, new HireRequest(HireKind.Rehire, unit.Cell, unit.Type, 1, unit.Id), candidate.Fee);
    }

    /// <summary>Takes the fee and stores the order.</summary>
    /// <remarks>
    /// <para>Purpose: Spends the credits and gives the order the seat's next number.</para>
    /// <para>When to use: After every check has passed.</para>
    /// <para>Expected outcome: The state with the order and the new number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="request">The request to store.</param>
    /// <param name="fee">The credits to reserve.</param>
    private static HireResult Reserve(MatchState state, MatchSeat own, HireRequest request, int fee)
    {
        if (fee > own.Credits)
        {
            return Refused(state, HireMessages.ShortCredits);
        }

        var order = new HireOrder(own.NextHireNumber, request.Kind, request.Cell, request.Type, request.Count, fee, request.NeutralUnit);
        MatchState next = state.WithSeat(own.Id, seat => seat with { Credits = seat.Credits - fee, NextHireNumber = seat.NextHireNumber + 1, HireOrders = seat.HireOrders.Add(order) });
        return new HireResult(next, null, order.Number);
    }

    /// <summary>Names what a seat lacks for an order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's shortage label.</para>
    /// <para>When to use: Before reserving a raise.</para>
    /// <para>Expected outcome: A refusal text, or null when the order fits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="balance">The seat's credits.</param>
    /// <param name="fee">The fee of the whole order.</param>
    /// <param name="cost">The production cost of the whole order.</param>
    /// <param name="capacityLeft">The capacity left in the hex for this seat.</param>
    public static string? Shortage(int balance, int fee, int cost, int capacityLeft)
    {
        bool credits = fee > 0 && fee > balance;
        bool production = cost > 0 && cost > capacityLeft;
        return credits && production ? HireMessages.ShortBoth : credits ? HireMessages.ShortCredits : production ? HireMessages.ShortProduction : null;
    }

    /// <summary>Tells why no unit can be raised although the hex could raise one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>oneUnitRaiseShortage</c>: whether credits or capacity ran out.</para>
    /// <para>When to use: By the commander tools and by the hire panel.</para>
    /// <para>Expected outcome: The note, or null when some option fits or there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The raise options.</param>
    /// <param name="capacityLeft">The capacity not yet ordered.</param>
    /// <param name="balance">The seat's credits.</param>
    public static string? OneUnitShortage(ImmutableArray<RaiseOption> options, int capacityLeft, int balance)
    {
        if (options.IsEmpty || options.Any(option => Shortage(balance, option.Fee, option.UnitCost, capacityLeft) is null))
        {
            return null;
        }

        bool capacityFits = options.Any(option => option.UnitCost <= capacityLeft);
        bool creditsFit = options.Any(option => !(option.Fee > 0 && option.Fee > balance));
        return capacityFits && !creditsFit ? HireMessages.AllocatedCredits : !capacityFits && creditsFit ? HireMessages.AllocatedCapacity : HireMessages.AllocatedBoth;
    }

    /// <summary>Builds a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the state as it was.</para>
    /// <para>When to use: By the checks above.</para>
    /// <para>Expected outcome: A result with a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The unchanged state.</param>
    /// <param name="reason">The refusal text.</param>
    private static HireResult Refused(MatchState state, string reason) => new(state, reason, null);
}
