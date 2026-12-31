using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>Credits a turn's kills, flights, city cells and honors.</summary>
/// <remarks>
/// <para>Purpose: The counts that come from the ledger's rows.</para>
/// <para>When to use: By <see cref="ServiceTracker"/>.</para>
/// <para>Expected outcome: The book holds the credits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ServiceCredit
{
    /// <summary>Gives each surviving unit that had a part in a unit's destruction one kill.</summary>
    /// <param name="book">The records.</param>
    /// <param name="ledger">The ledger.</param>
    public static void Kills(ServiceBook book, CombatLedger ledger)
    {
        foreach (UnitLoss loss in ledger.Losses)
        {
            IEnumerable<UnitId> killers = loss.Cause switch
            {
                LossCause.RangedAttack or LossCause.ReturnFire or LossCause.Melee => ledger.KillersOf.TryGetValue(loss.Unit, out ImmutableArray<UnitId> units) ? units : [],
                LossCause.AirStrike or LossCause.AirBaseLost => ledger.StrikeKills.TryGetValue(loss.Unit, out UnitId striker) ? [striker] : [],
                _ => [],
            };
            foreach (UnitId killer in killers.Where(id => book.Alive(id) is { } unit && unit.Owner != loss.Owner))
            {
                book.Edit(killer, record => record with { Kills = record.Kills + 1 });
            }
        }
    }

    /// <summary>Counts each strike and drop as a sortie, the city cells razed and the infantry that dropped.</summary>
    /// <param name="book">The records.</param>
    /// <param name="ledger">The ledger.</param>
    public static void Flights(ServiceBook book, CombatLedger ledger)
    {
        // Each drop writes a flight beside its drop row, so the drops are not counted again here.
        foreach (FlightRecord flight in ledger.Flights)
        {
            book.Edit(flight.Unit, record => record with { Sorties = record.Sorties + 1 });
        }

        foreach ((UnitId striker, HexCell _, int cells) in ledger.StrikeCityCells)
        {
            book.Edit(striker, record => record with { CityCellsDestroyed = record.CityCellsDestroyed + cells });
        }

        foreach (AirDropRecord drop in ledger.Drops)
        {
            foreach (UnitId infantry in drop.Infantry.Where(id => book.Alive(id)?.Cell == drop.Target))
            {
                book.Edit(infantry, record => record with { Drops = record.Drops + 1 });
            }
        }
    }

    /// <summary>Adds the honors of the cities taken and razed.</summary>
    /// <param name="map">The map.</param>
    /// <param name="book">The records.</param>
    /// <param name="state">The state after control.</param>
    /// <param name="ledger">The ledger.</param>
    /// <param name="changes">The control changes.</param>
    public static void Honors(GameMap map, ServiceBook book, MatchState state, CombatLedger ledger, ImmutableArray<ControlChange> changes)
    {
        foreach (ControlChange change in changes.Where(change => change.From is not null && change.From != change.To && CityHexNames.NameOf(map, change.Cell) is not null))
        {
            foreach (MatchUnit unit in state.Units.Where(unit => unit.Cell == change.Cell && unit.Owner == change.To && unit.Carrier is null && unit.Type is UnitType.Infantry or UnitType.Armor))
            {
                book.Edit(unit.Id, record => WithHonor(record, change.Cell));
            }
        }

        foreach ((UnitId striker, HexCell cell, int cells) in ledger.StrikeCityCells)
        {
            if (cells >= 1 && CityHexNames.NameOf(map, cell) is not null)
            {
                book.Edit(striker, record => WithHonor(record, cell));
            }
        }
    }

    /// <summary>Puts a city first among a record's honors, unless it is there.</summary>
    /// <param name="record">The record.</param>
    /// <param name="cell">The city's hex.</param>
    private static ServiceRecord WithHonor(ServiceRecord record, HexCell cell) =>
        record.Honors.Contains(cell) ? record : record with { Honors = record.Honors.Insert(0, cell) };
}
