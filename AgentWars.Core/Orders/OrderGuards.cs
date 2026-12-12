using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Orders;

/// <summary>Checks an envelope against the state before the host accepts it.</summary>
/// <remarks>
/// <para>Purpose: Keeps illegal or hostile orders out of the resolution. The messages never say whether a hidden unit exists.</para>
/// <para>When to use: On every envelope from a client or a commander.</para>
/// <para>Expected outcome: Null for a legal envelope, or one sentence naming the first problem.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderGuards
{
    /// <summary>Finds the first problem in an envelope, checking in a fixed order.</summary>
    /// <remarks>
    /// <para>Purpose: Checks, in order: a missing list or null entry, the turn, two orders for one unit, ownership, and a one-cell step on the line.</para>
    /// <para>When to use: Before committing or resolving an envelope.</para>
    /// <para>Expected outcome: Null when legal. Another seat's unit and an unknown unit give the same text, and the sent ID is never repeated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The current state.</param>
    /// <param name="envelope">The envelope to check.</param>
    public static string? FindProblem(GameState state, OrderEnvelope envelope)
    {
        GameLog.Debug("Checking orders of {0} for turn {1}", envelope.Seat, envelope.TurnNumber);
        if (envelope.Orders.IsDefault || envelope.Orders.Any(order => order is null))
        {
            return "The orders are missing or hold an empty entry.";
        }

        if (envelope.TurnNumber != state.TurnNumber)
        {
            return "The orders are for a different turn.";
        }

        if (envelope.Orders.GroupBy(order => order.UnitId, StringComparer.Ordinal).Any(group => group.Count() > 1))
        {
            return "A unit has more than one order.";
        }

        foreach (MoveOrder order in envelope.Orders)
        {
            GameUnit? unit = state.Units.FirstOrDefault(candidate => string.Equals(candidate.Id, order.UnitId, StringComparison.Ordinal));
            if (unit is null || unit.Owner != envelope.Seat)
            {
                return "An order names a unit that is not yours.";
            }

            if (order.ToCell < 0 || order.ToCell >= state.CellCount)
            {
                return "An order moves a unit off the line.";
            }

            if (Math.Abs((long)order.ToCell - unit.Cell) != 1)
            {
                return "A unit can move exactly one cell.";
            }
        }

        return null;
    }
}
