using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>The stub game's fixed order script, shared by scripted commanders and scripted players. A stand-in for real planning.</summary>
/// <remarks>
/// <para>Purpose: Gives every seat, human or AI, the same simple behavior, so a match is the same whoever plays.</para>
/// <para>When to use: Whenever a scripted seat must choose orders.</para>
/// <para>Expected outcome: At most one legal order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StubOrderScript
{
    /// <summary>Moves one own unit one cell toward the middle of the line.</summary>
    /// <remarks>
    /// <para>Purpose: Takes own unit number <c>(TurnNumber - 1) % OwnUnits.Length</c> and moves it toward <c>CellCount / 2</c>, or gives no order if it is already there.</para>
    /// <para>When to use: Once for each view a scripted seat plans.</para>
    /// <para>Expected outcome: A list of zero or one legal orders, and none for a seat with no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static ImmutableArray<MoveOrder> ChooseOrders(SeatView view)
    {
        GameLog.Debug("Choosing scripted orders for {0} on turn {1}", view.Seat, view.TurnNumber);
        if (view.OwnUnits.IsEmpty)
        {
            return [];
        }

        GameUnit unit = view.OwnUnits[(view.TurnNumber - 1) % view.OwnUnits.Length];
        int middle = view.CellCount / 2;
        return unit.Cell == middle ? [] : [new MoveOrder(unit.Id, unit.Cell + Math.Sign(middle - unit.Cell))];
    }
}
