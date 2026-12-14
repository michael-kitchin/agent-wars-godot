using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Operations;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Takes units out of a sea operation when the reply gave them orders of their own.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>releaseUnitsTheReplyTook</c>. A unit that the reply re-orders, or a ship that left its muster, stops belonging to its operation, so the operation does not call it back.</para>
/// <para>When to use: After the reply's moves and standing orders have been applied, once for each final reply, in a strategic consultation with orders on.</para>
/// <para>Expected outcome: The stored sea operations of the seat lose the released units and ships. Air operations are not touched.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OperationRelease
{
    /// <summary>Releases the units.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each sea operation with the facts of the consultation's view and the workspace's orders, and keeps only the units it still has.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: The number of units released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static int Apply(ConsultWorkspace workspace)
    {
        ImmutableArray<Operation> stored = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Operations;
        int released = 0;
        List<Operation> next = [];
        foreach (Operation operation in stored)
        {
            if (operation.Method != OperationMethod.Sea)
            {
                next.Add(operation);
                continue;
            }

            ImmutableArray<UnitId> gone = SeaOperationAdvance.ReleasedIds(operation, OperationFactsBuilder.Build(workspace.View, operation, workspace.State));
            if (gone.IsEmpty)
            {
                next.Add(operation);
                continue;
            }

            released += gone.Length;
            next.Add(operation with { Units = [.. operation.Units.Where(unit => !gone.Contains(unit))], Carriers = [.. operation.Carriers.Where(ship => !gone.Contains(ship))] });
        }

        if (released > 0)
        {
            ImmutableArray<Operation> written = [.. next.OrderBy(operation => operation.Id, StringComparer.Ordinal)];
            workspace.TryApply(state => state.WithSeat(workspace.Seat, seat => seat with { Memory = seat.Memory with { Operations = written } }));
        }

        return released;
    }
}
