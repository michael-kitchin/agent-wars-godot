using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>Adds a finished tactical battle to the service records.</summary>
/// <remarks>
/// <para>Purpose: A battle counts as one fight under fire for each surviving parent, with the steps it took as hits, and each enemy parent destroyed as a kill, as <c>doc/combat-rules-v4.md</c> (The Service Record) defines. Nothing is written during the beats.</para>
/// <para>When to use: By <see cref="BattleEnd"/> when a battle closes.</para>
/// <para>Expected outcome: The closed state with new records, and no record for a unit that is gone. A fight already counted for the battle's turn is not counted again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ServiceBattleCredit
{
    /// <summary>Gives the closed state with the records of the battle.</summary>
    /// <param name="start">The state when the battle closed, before anything was written back.</param>
    /// <param name="closed">The state after the write-back and the removals.</param>
    /// <param name="battle">The battle, with every parent that it destroyed.</param>
    public static MatchState Apply(MatchState start, MatchState closed, Battle battle)
    {
        Dictionary<UnitId, MatchUnit> before = start.Units.ToDictionary(unit => unit.Id);
        Dictionary<UnitId, MatchUnit> alive = closed.Units.ToDictionary(unit => unit.Id);
        var records = closed.ServiceRecords.Where(pair => alive.ContainsKey(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        var book = new ServiceBook(alive, records);
        MatchUnit[] parents = [.. battle.InitialPlaced.Keys.Union(battle.SubUnits.Select(unit => unit.Id.Parent)).Select(book.Alive).OfType<MatchUnit>()];
        foreach (MatchUnit parent in parents)
        {
            int hits = before.TryGetValue(parent.Id, out MatchUnit? entered) ? Math.Max(0, parent.StepsLost - entered.StepsLost) : 0;
            book.Edit(parent.Id, record =>
                ServiceTracker.Fought(record, record.BattleTurn ?? battle.StrategicTurn, true) with { BattleTurn = null, HitsTaken = record.HitsTaken + hits });
        }

        HashSet<UnitId> destroyed = [.. battle.DestroyedParents.Select(entry => entry.Unit.Id)];
        foreach (MatchUnit lost in battle.DestroyedParents.Select(entry => entry.Unit))
        {
            // Cargo lost with its carrier is no kill of its own.
            if (lost.Carrier is { } carrier && destroyed.Contains(carrier))
            {
                continue;
            }

            Owner? other = lost.Owner == battle.Parties.Lead ? battle.Parties.Opposing : lost.Owner == battle.Parties.Opposing ? battle.Parties.Lead : null;
            foreach (MatchUnit parent in parents.Where(unit => unit.Owner == other))
            {
                book.Edit(parent.Id, record => record with { Kills = record.Kills + 1 });
            }
        }

        return closed with { ServiceRecords = records.Where(pair => !pair.Value.Equals(ServiceRecord.Empty)).ToImmutableSortedDictionary() };
    }
}
