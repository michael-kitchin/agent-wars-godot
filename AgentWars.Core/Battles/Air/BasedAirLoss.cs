using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>The loss of the air units based at a hex.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>destroyBasedAirUnitsAtHex</c>. When an airport of the hex is rubbled, every air unit that stands on the hex is deleted with the units it carries, wherever its airport was.</para>
/// <para>When to use: After a strike or a shot rubbles an airport.</para>
/// <para>Expected outcome: The state without those units and their passengers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BasedAirLoss
{
    /// <summary>Deletes the air units at a strategic hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the loss to the state.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: The air units that were deleted, in unit order, and the state without them and their passengers.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    public static (MatchState State, ImmutableArray<MatchUnit> AirUnits) Remove(MatchState state, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Destroying the air units based at {0}", hex);
        ImmutableArray<MatchUnit> based = [.. state.Units.Where(unit => unit.Cell == hex && unit.Type == UnitType.Air)];
        if (based.IsEmpty)
        {
            return (state, based);
        }

        HashSet<UnitId> gone = [.. based.Select(unit => unit.Id)];
        MatchState without = state with { Units = [.. state.Units.Where(unit => !gone.Contains(unit.Id))] };
        return (Cargo.RemovePassengers(without, based.Select(unit => unit.Id)).State, based);
    }
}
