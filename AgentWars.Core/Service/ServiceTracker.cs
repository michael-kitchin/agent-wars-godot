using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>Adds one resolved strategic turn to the service records.</summary>
/// <remarks>
/// <para>Purpose: A unit's fights, kills, hits, sorties, drops, sealift, distance and honors, as <c>doc/combat-rules-v4.md</c> (The Service Record) defines them.</para>
/// <para>When to use: Once in each resolved turn, after control is resolved and the air units without a base are removed, and before attrition and repair, which read the ranks.</para>
/// <para>Expected outcome: The ledger's state with new records. Only units that are left have one, and an empty record is not kept. No number is drawn.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
internal static class ServiceTracker
{
    /// <summary>Gives the ledger's state with the records of this turn.</summary>
    /// <param name="map">The map.</param>
    /// <param name="start">The state when the resolution began.</param>
    /// <param name="ledger">The ledger after control and the air bases.</param>
    /// <param name="changes">The control changes of the turn.</param>
    public static MatchState Apply(GameMap map, MatchState start, CombatLedger ledger, ImmutableArray<ControlChange> changes)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(ledger);
        MatchState state = ledger.State;
        Dictionary<UnitId, MatchUnit> alive = state.Units.ToDictionary(unit => unit.Id);
        Dictionary<UnitId, ServiceRecord> records = state.ServiceRecords.Where(pair => alive.ContainsKey(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        var book = new ServiceBook(alive, records);
        int turn = start.TurnNumber;

        foreach ((UnitId unit, bool underFire) in ledger.Fought)
        {
            book.Edit(unit, record => Fought(record, turn, underFire));
        }

        ServiceCredit.Kills(book, ledger);
        foreach (UnitDamage hit in ledger.Damage)
        {
            book.Edit(hit.Unit, record => record with { HitsTaken = record.HitsTaken + 1 });
        }

        ServiceCredit.Flights(book, ledger);
        foreach (MatchUnit unit in state.Units.Where(unit => unit.Type != UnitType.Missile))
        {
            if (HexLines.Distance(unit.Cell, unit.Origin.StrategicCell) is { } distance)
            {
                book.Edit(unit.Id, record => distance > record.Farthest ? record with { Farthest = distance } : record);
            }
        }

        ServiceCredit.Honors(map, book, state, ledger, changes);
        ServiceSealift.Apply(book, start, state);
        foreach (MatchUnit unit in state.Units)
        {
            int? pending = ledger.LeftToBattle.Contains(unit.Cell) ? turn : null;
            book.Edit(unit.Id, record => record.BattleTurn == pending ? record : record with { BattleTurn = pending });
        }

        return state with { ServiceRecords = records.Where(pair => !pair.Value.Equals(ServiceRecord.Empty)).ToImmutableSortedDictionary() };
    }

    /// <summary>Drops the records of units that are gone.</summary>
    /// <remarks>
    /// <para>Purpose: A unit removed later in the resolution than <see cref="Apply"/>, such as by the end of the turn, keeps no record.</para>
    /// <para>When to use: Once at the end of each resolved turn.</para>
    /// <para>Expected outcome: The state with a record only for each unit that is left, or the same state when nothing is gone. No number is drawn.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The state at the end of the turn.</param>
    public static MatchState Prune(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        HashSet<UnitId> alive = [.. state.Units.Select(unit => unit.Id)];
        return state.ServiceRecords.Keys.All(alive.Contains)
            ? state
            : state with { ServiceRecords = state.ServiceRecords.RemoveRange(state.ServiceRecords.Keys.Where(unit => !alive.Contains(unit)).ToArray()) };
    }

    /// <summary>Counts a turn's fight and fight under fire, each once a turn.</summary>
    /// <param name="record">The record.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="underFire">Whether the unit was under fire.</param>
    internal static ServiceRecord Fought(ServiceRecord record, int turn, bool underFire)
    {
        if (record.LastFoughtTurn != turn)
        {
            record = record with { Fights = record.Fights + 1, LastFoughtTurn = turn };
        }

        return underFire && record.LastUnderFireTurn != turn ? record with { FightsUnderFire = record.FightsUnderFire + 1, LastUnderFireTurn = turn } : record;
    }
}
