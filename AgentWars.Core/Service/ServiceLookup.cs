using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>Reads service records.</summary>
/// <remarks>
/// <para>Purpose: A unit with no entry has an empty record, and every reader must treat it so.</para>
/// <para>When to use: Wherever a unit's record is read.</para>
/// <para>Expected outcome: A record, never null.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
/// </remarks>
public static class ServiceLookup
{
    /// <summary>Gives a unit's record.</summary>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>The stored record, or <see cref="ServiceRecord.Empty"/>.</returns>
    public static ServiceRecord Of(MatchState state, UnitId unit)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.ServiceRecords.GetValueOrDefault(unit, ServiceRecord.Empty);
    }
}
