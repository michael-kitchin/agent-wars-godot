using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Operations;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Applies the <c>orders</c> rows of a reply, in the order the model wrote them.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>processV3OrdersArray</c>. A row may refuse because an earlier row changed the match: a cleared embarkation, a cancelled order. So the rows are applied one by one, with each reason put in its place.</para>
/// <para>When to use: By <see cref="ReplyApplication.ApplyRows"/>, once for each reply that is read.</para>
/// <para>Expected outcome: The workspace holds the standing orders and the debarking the rows asked for. The moves, ranged attacks and embark orders are returned in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderRowApplication
{
    /// <summary>The row actions that a unit aboard an operation's carrier may not take.</summary>
    /// <remarks>
    /// <para>Purpose: Each of these would take the unit out of the operation that carries it, so the row is refused before its own checks.</para>
    /// <para>When to use: By <see cref="Apply"/>, for rows outside a battle.</para>
    /// <para>Expected outcome: The six action names the reference lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] CargoRefusedActions = ["assign_order", "cancel_order", "explicit_move", "disembark", "embark", "transport_move"];

    /// <summary>Applies the rows.</summary>
    /// <remarks>
    /// <para>Purpose: A unit aboard an operation's carrier takes no order, because the order would take it out of the operation. That is checked before the row's own checks.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The effects of the rows. The production fields are left for the caller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="rows">The rows as read.</param>
    /// <param name="tactical">True in a battle, where aboard units are not looked up.</param>
    public static ReplyRowEffects Apply(ConsultWorkspace workspace, ImmutableArray<OrderEntry> rows, bool tactical)
    {
        ImmutableArray<UnitCellRow>.Builder moves = ImmutableArray.CreateBuilder<UnitCellRow>();
        ImmutableArray<UnitCellRow>.Builder ranged = ImmutableArray.CreateBuilder<UnitCellRow>();
        ImmutableArray<OrderEntry.Embark>.Builder embarks = ImmutableArray.CreateBuilder<OrderEntry.Embark>();
        ImmutableArray<string>.Builder reasons = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<UnitLanding>.Builder landings = ImmutableArray.CreateBuilder<UnitLanding>();
        ImmutableArray<string>.Builder standing = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<Operation> operations = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Operations;
        foreach (OrderEntry row in rows.IsDefault ? [] : rows)
        {
            (string? action, string? unit) = Named(row);
            if (!tactical && action is not null && unit is not null && CargoRefusedActions.Contains(action, StringComparer.Ordinal) && CargoRefusal(workspace.State, operations, unit) is { } refusal)
            {
                reasons.Add(refusal);
                continue;
            }

            switch (row)
            {
                case OrderEntry.Dropped dropped:
                    reasons.Add(dropped.Reason);
                    break;
                case OrderEntry.AssignOrder assign:
                    if (StandingOrderRows.Assign(workspace, assign) is { } error)
                    {
                        reasons.Add($"assign_order {assign.Unit}: {error}");
                    }
                    else
                    {
                        standing.Add(assign.Unit);
                    }

                    break;
                case OrderEntry.CancelOrder cancel:
                    StandingOrderRows.Cancel(workspace, cancel.Unit);
                    standing.Add(cancel.Unit);
                    break;
                case OrderEntry.ExplicitMove move:
                    Debark(workspace, move.Unit, tactical ? null : landings);
                    moves.Add(new UnitCellRow(move.Unit, move.Destination));
                    break;
                case OrderEntry.RangedAttack attack:
                    ranged.Add(new UnitCellRow(attack.Unit, attack.Target));
                    break;
                case OrderEntry.TransportMove transport:
                    if (transport.Destination is { } to)
                    {
                        moves.Add(new UnitCellRow(transport.Ship, to));
                    }
                    else
                    {
                        reasons.Add($"transport_move {transport.Unit}: destination {transport.Code} is not on this map");
                    }

                    break;
                case OrderEntry.Disembark disembark:
                    Disembark(workspace, disembark, moves, reasons, tactical ? null : landings);
                    break;
                case OrderEntry.Embark embark:
                    embarks.Add(embark);
                    break;
                default:
                    break;
            }
        }

        return new ReplyRowEffects
        {
            Moves = moves.ToImmutable(),
            RangedAttacks = ranged.ToImmutable(),
            Embarks = embarks.ToImmutable(),
            DropReasons = reasons.ToImmutable(),
            Landings = landings.ToImmutable(),
            AppliedStandingOrderCount = standing.Count,
            StandingOrderUnits = standing.ToImmutable(),
        };
    }

    /// <summary>Gets the action name and unit text of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The cargo check needs the action and unit of every row kind, including a dropped row, which keeps what the model wrote.</para>
    /// <para>When to use: By <see cref="Apply"/>, once for each row, before the cargo check.</para>
    /// <para>Expected outcome: The action and unit, or two nulls for a row kind that has neither, such as a ranged attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as read.</param>
    private static (string? Action, string? Unit) Named(OrderEntry row) => row switch
    {
        OrderEntry.Dropped dropped => (dropped.Action, dropped.Unit),
        OrderEntry.AssignOrder assign => ("assign_order", assign.Unit),
        OrderEntry.CancelOrder cancel => ("cancel_order", cancel.Unit),
        OrderEntry.ExplicitMove move => ("explicit_move", move.Unit),
        OrderEntry.TransportMove transport => ("transport_move", transport.Unit),
        OrderEntry.Disembark disembark => ("disembark", disembark.Unit),
        OrderEntry.Embark embark => ("embark", embark.Unit),
        _ => (null, null),
    };

    /// <summary>Gives the reason a unit aboard an operation's carrier takes no order.</summary>
    /// <remarks>
    /// <para>Purpose: The text tells the model how to free the unit: cancel the air operation, or give the ship a standing order of its own.</para>
    /// <para>When to use: By <see cref="Apply"/>, for rows whose action is in the refused list.</para>
    /// <para>Expected outcome: The reason, or null when the text names no unit or the unit is not cargo of an operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match as the consultation sees it.</param>
    /// <param name="operations">The seat's operations.</param>
    /// <param name="unitText">The unit as written.</param>
    private static string? CargoRefusal(MatchState state, ImmutableArray<Operation> operations, string unitText)
    {
        if (RowUnits.Find(state, unitText) is not { } unit || OperationForce.CarryingUnit(operations, unit.Id, unit.Carrier) is not { } cargo)
        {
            return null;
        }

        string aboard = $"operations order dropped: {unitText} is aboard {cargo.Carrier} in {cargo.OperationId} and takes no order.";
        return cargo.Method == OperationMethod.Air ? $"{aboard} To take it out, cancel {cargo.OperationId}." : $"{aboard} To take it out, give {cargo.Carrier} a standing order of your own.";
    }

    /// <summary>Takes a unit off its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: A move order from a ship's hex is the way to land a unit, so an explicit move clears the unit's carrier before the move is checked.</para>
    /// <para>When to use: By <see cref="Apply"/> for an explicit move, and by <c>Disembark</c>.</para>
    /// <para>Expected outcome: True when the unit was aboard and the workspace now shows it with no carrier. False when the text names no unit or the unit is not aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unitText">The unit as written.</param>
    /// <param name="landings">Where to note the unit and its carrier, or null for a battle reply.</param>
    private static bool Debark(ConsultWorkspace workspace, string unitText, ImmutableArray<UnitLanding>.Builder? landings)
    {
        if (RowUnits.Find(workspace.State, unitText) is not { Carrier: not null } unit)
        {
            return false;
        }

        workspace.TryApply(state => state with { Units = [.. state.Units.Select(candidate => candidate.Id == unit.Id ? candidate with { Carrier = null } : candidate)] });
        landings?.Add(new UnitLanding(unit.Id, unit.Carrier.Value));
        return true;
    }

    /// <summary>Applies a disembark row.</summary>
    /// <remarks>
    /// <para>Purpose: A unit must be aboard and the destination must be on the map. Then it leaves its carrier and a move to the destination is queued.</para>
    /// <para>When to use: By <see cref="Apply"/> for each disembark row.</para>
    /// <para>Expected outcome: Either a reason is added, or the unit is landed and its move added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="row">The disembark row.</param>
    /// <param name="moves">The moves collected so far, which receives the landing move.</param>
    /// <param name="reasons">The reasons collected so far, which receives a refusal.</param>
    /// <param name="landings">Where to note the unit and its carrier, or null for a battle reply.</param>
    private static void Disembark(ConsultWorkspace workspace, OrderEntry.Disembark row, ImmutableArray<UnitCellRow>.Builder moves, ImmutableArray<string>.Builder reasons, ImmutableArray<UnitLanding>.Builder? landings)
    {
        if (RowUnits.Find(workspace.State, row.Unit) is not { Carrier: not null })
        {
            reasons.Add($"disembark {row.Unit}: unit is not embarked");
        }
        else if (row.Destination is not { } destination)
        {
            reasons.Add($"disembark {row.Unit}: destination {row.Code} is not on this map");
        }
        else
        {
            Debark(workspace, row.Unit, landings);
            moves.Add(new UnitCellRow(row.Unit, destination));
        }
    }
}
