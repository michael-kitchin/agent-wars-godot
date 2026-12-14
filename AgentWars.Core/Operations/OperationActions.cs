using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Applies the actions of an operation step to the match.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationActions.ts</c>: marches, defends, hold fire and cancels go through the standing order edits of the seat, a boarding goes through the boarding rules, and an unload takes the unit off its carrier. An action that is refused is logged and counted as failed, and the others go on.</para>
/// <para>When to use: By the turn flow after each step.</para>
/// <para>Expected outcome: Static helpers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationActions
{
    /// <summary>Applies the actions in order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>applyOperationActions</c>.</para>
    /// <para>When to use: After each step of an operation.</para>
    /// <para>Expected outcome: The state after the actions and how many of them worked. A cancel of a unit with no order counts as worked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that leads the operation.</param>
    /// <param name="actions">The actions.</param>
    public static (MatchState State, int Succeeded) Apply(GameMap map, MatchState state, SeatId seat, IEnumerable<OperationAction> actions)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(actions);
        int succeeded = 0;
        MatchState current = state;
        foreach (OperationAction action in actions)
        {
            (MatchState next, bool worked) = ApplyOne(map, current, seat, action);
            current = next;
            if (worked)
            {
                succeeded++;
            }
        }

        return (current, succeeded);
    }

    /// <summary>Applies one action to the match.</summary>
    /// <remarks>
    /// <para>Purpose: Turns each kind of action into the right edit: a march with en-route engagement, a defend, a hold fire, a cancel, a boarding, or an unload that clears the unit's carrier.</para>
    /// <para>When to use: By <see cref="Apply"/> for each action in turn.</para>
    /// <para>Expected outcome: The state after the action and whether it worked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that leads the operation.</param>
    /// <param name="action">The action.</param>
    private static (MatchState State, bool Worked) ApplyOne(GameMap map, MatchState state, SeatId seat, OperationAction action)
    {
        switch (action.Kind)
        {
            case OperationActionKind.March:
                return Edit(map, state, seat, new AssignOrderEdit(action.Unit, StandingOrderType.March, action.Hex, null, null, [], null) { EngagesEnRoute = true }, action);
            case OperationActionKind.Defend:
                return Edit(map, state, seat, new AssignOrderEdit(action.Unit, StandingOrderType.Defend, action.Hex, null, null, [], null), action);
            case OperationActionKind.HoldFire:
                return Edit(map, state, seat, new AssignOrderEdit(action.Unit, StandingOrderType.HoldFire, null, null, null, [], null), action);
            case OperationActionKind.CancelOrder:
                return Edit(map, state, seat, new CancelOrderEdit(action.Unit), action);
            case OperationActionKind.Embark:
                return Embark(map, state, seat, action);
            default:
                return (state with { Units = [.. state.Units.Select(unit => unit.Id == action.Unit ? unit with { Carrier = null } : unit)] }, true);
        }
    }

    /// <summary>Applies a standing order edit for an action.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the seat edit and logs a refusal. Cancelling a unit that has no order is not a failure, because the unit is already as the operation wants.</para>
    /// <para>When to use: By <see cref="ApplyOne"/> for the march, defend, hold fire and cancel actions.</para>
    /// <para>Expected outcome: The state of the edit result and whether the edit worked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that leads the operation.</param>
    /// <param name="edit">The edit to apply.</param>
    /// <param name="action">The action that the edit stands for, used for the log line.</param>
    private static (MatchState State, bool Worked) Edit(GameMap map, MatchState state, SeatId seat, SeatEdit edit, OperationAction action)
    {
        EditResult result = SeatEdits.Apply(map, state, seat, edit);
        if (result.Refusal is not { } refusal)
        {
            return (result.State, true);
        }

        if (edit is CancelOrderEdit && refusal.Contains("No standing order found", StringComparison.Ordinal))
        {
            return (result.State, true);
        }

        GameLog.Info("An operation action was refused for {0}: {1} {2}: {3}", seat, action.Kind, action.Unit, refusal);
        return (result.State, false);
    }

    /// <summary>Boards a unit on its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the boarding with the boarding rules and boards only when the check passes, then confirms from the state that the unit really sits on the carrier.</para>
    /// <para>When to use: By <see cref="ApplyOne"/> for an embark action.</para>
    /// <para>Expected outcome: The state after the boarding and whether the unit ended up aboard. An action with no carrier fails and leaves the state alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that leads the operation.</param>
    /// <param name="action">The embark action.</param>
    private static (MatchState State, bool Worked) Embark(GameMap map, MatchState state, SeatId seat, OperationAction action)
    {
        if (action.Carrier is not { } carrier)
        {
            return (state, false);
        }

        BoardingOrder order = new(action.Unit, carrier);
        MatchState boarded = BoardingRules.Check(map, state, seat, order) is null ? BoardingRules.Board(state, order) : state;
        bool worked = boarded.Units.Any(unit => unit.Id == action.Unit && unit.Carrier == carrier);
        if (!worked)
        {
            GameLog.Info("An operation embark did not assign the ship for {0}: {1} on {2}", seat, action.Unit, carrier);
        }

        return (boarded, worked);
    }
}
