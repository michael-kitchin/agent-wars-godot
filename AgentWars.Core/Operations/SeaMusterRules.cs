using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Decides whether the force of a sea operation is ready to sail.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaMusterRules.ts</c>.</para>
/// <para>When to use: By the muster phase.</para>
/// <para>Expected outcome: Static rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeaMusterRules
{
    /// <summary>Decides whether the troops and ships at the muster hex are enough to load.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>seaMusterReady</c>. Without ships it is never ready. After the timeout the ships must carry at least the minimum, which is the stored minimum for a campaign lift and the larger of that and three quarters of the remaining force for a raid. Before it everything remaining must be present and enough ships.</para>
    /// <para>When to use: Each turn of the muster phase.</para>
    /// <para>Expected outcome: True when the force should load now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="presentTypes">The types of the troops at the muster hex.</param>
    /// <param name="remainingUnitCount">The troops that remain in the operation.</param>
    /// <param name="shipsPresentCount">The ships at the muster hex.</param>
    /// <param name="remainingShipCount">The ships that remain in the operation.</param>
    /// <param name="timedOut">Whether the muster has run its turns.</param>
    /// <param name="minUnitsAtTimeout">The least troops to sail with at the timeout.</param>
    /// <param name="campaignLift">Whether the operation is a campaign lift.</param>
    public static bool Ready(ImmutableArray<UnitType> presentTypes, int remainingUnitCount, int shipsPresentCount, int remainingShipCount, bool timedOut, int minUnitsAtTimeout, bool campaignLift)
    {
        if (shipsPresentCount == 0)
        {
            return false;
        }

        if (timedOut)
        {
            int carried = Math.Min(presentTypes.Length, TroopsShipsCanCarry(presentTypes, shipsPresentCount));
            int needed = campaignLift ? minUnitsAtTimeout : Math.Max(minUnitsAtTimeout, (int)Math.Ceiling(OperationRules.SeaRaidTimeoutMinShare * remainingUnitCount));
            return carried >= needed;
        }

        return presentTypes.Length == remainingUnitCount && shipsPresentCount >= Math.Min(remainingShipCount, LiftRules.ShipsNeeded(presentTypes));
    }

    /// <summary>Counts the troops that a number of ships can carry.</summary>
    /// <remarks>
    /// <para>Purpose: Fills ships one at a time with the lift rules' loading order, so the timeout check knows how many of the waiting troops could sail.</para>
    /// <para>When to use: By <see cref="Ready"/> after the muster has timed out.</para>
    /// <para>Expected outcome: The troops loaded on the ships. Loading stops at the first ship that takes nobody.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="types">The types of the waiting troops.</param>
    /// <param name="shipCount">The ships at the muster hex.</param>
    private static int TroopsShipsCanCarry(ImmutableArray<UnitType> types, int shipCount)
    {
        SideCode side = new(SeatKind.Ai, 1);
        List<UnitId> waiting = [.. types.Select((type, index) => new UnitId(side, type, index + 1))];
        int carried = 0;
        for (int ship = 0; ship < shipCount; ship++)
        {
            ImmutableArray<UnitId> aboard = LiftRules.FillShip(waiting);
            if (aboard.IsEmpty)
            {
                break;
            }

            carried += aboard.Length;
            waiting.RemoveAll(aboard.Contains);
        }

        return carried;
    }
}
