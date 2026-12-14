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
                    Debark(workspace, move.Unit);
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
                    Disembark(workspace, disembark, moves, reasons);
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
            AppliedStandingOrderCount = standing.Count,
            StandingOrderUnits = standing.ToImmutable(),
        };
    }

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

    private static string? CargoRefusal(MatchState state, ImmutableArray<Operation> operations, string unitText)
    {
        if (RowUnits.Find(state, unitText) is not { } unit || OperationForce.CarryingUnit(operations, unit.Id, unit.Carrier) is not { } cargo)
        {
            return null;
        }

        string aboard = $"operations order dropped: {unitText} is aboard {cargo.Carrier} in {cargo.OperationId} and takes no order.";
        return cargo.Method == OperationMethod.Air ? $"{aboard} To take it out, cancel {cargo.OperationId}." : $"{aboard} To take it out, give {cargo.Carrier} a standing order of your own.";
    }

    private static bool Debark(ConsultWorkspace workspace, string unitText)
    {
        if (RowUnits.Find(workspace.State, unitText) is not { Carrier: not null } unit)
        {
            return false;
        }

        workspace.TryApply(state => state with { Units = [.. state.Units.Select(candidate => candidate.Id == unit.Id ? candidate with { Carrier = null } : candidate)] });
        return true;
    }

    private static void Disembark(ConsultWorkspace workspace, OrderEntry.Disembark row, ImmutableArray<UnitCellRow>.Builder moves, ImmutableArray<string>.Builder reasons)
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
            Debark(workspace, row.Unit);
            moves.Add(new UnitCellRow(row.Unit, destination));
        }
    }
}
