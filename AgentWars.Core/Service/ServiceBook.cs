using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>The records of the units that are left, while they are being written.</summary>
/// <remarks>
/// <para>Purpose: A missile has no service and a unit that is gone keeps none, so every write goes through one gate.</para>
/// <para>When to use: By <see cref="ServiceTracker"/> and its helpers.</para>
/// <para>Expected outcome: An edit of a unit that is gone does nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="alive">The units that are left, by id.</param>
/// <param name="records">The records being written.</param>
internal sealed class ServiceBook(IReadOnlyDictionary<UnitId, MatchUnit> alive, Dictionary<UnitId, ServiceRecord> records)
{
    /// <summary>Gives a unit that is left, or null.</summary>
    /// <param name="unit">The unit's id.</param>
    public MatchUnit? Alive(UnitId unit) => alive.GetValueOrDefault(unit);

    /// <summary>Gives a unit's record.</summary>
    /// <param name="unit">The unit's id.</param>
    public ServiceRecord Of(UnitId unit) => records.GetValueOrDefault(unit, ServiceRecord.Empty);

    /// <summary>Edits the record of a unit that is left.</summary>
    /// <param name="unit">The unit's id.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="includeMissiles">Whether a missile's record is edited too.</param>
    public void Edit(UnitId unit, Func<ServiceRecord, ServiceRecord> edit, bool includeMissiles = false)
    {
        if (alive.TryGetValue(unit, out MatchUnit? found) && (includeMissiles || found.Type != UnitType.Missile))
        {
            records[unit] = edit(Of(unit));
        }
    }
}
