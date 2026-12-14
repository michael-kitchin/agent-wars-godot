using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Sends idle air units toward the fight.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>collectTempoRuleFerries</c> and <c>buildStrategicOpponentFerryOrders</c>. An air unit that is out of strike range of every enemy ferries to the friendly airport nearest to the enemy, when that is closer than where it is.</para>
/// <para>When to use: When the complete orders of a seat that a model leads are built from a reply.</para>
/// <para>Expected outcome: Ferry orders for the air units that the model left idle, after the model's own legal ferries.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TempoRuleFerries
{
    /// <summary>Finds the ferries of the idle air units.</summary>
    /// <remarks>
    /// <para>Purpose: Takes each air unit of the seat in state order, skips those that are unavailable, hold fire or are already in strike range, and picks the airport that is closest to the nearest enemy and closer than the unit is.</para>
    /// <para>When to use: After the model's rows are known.</para>
    /// <para>Expected outcome: The ferries, in the order of the units. Nothing when the seat sees no enemy or holds no airport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="unavailable">The air units that strike, drop or ferry already.</param>
    public static ImmutableArray<FerryOrder> Collect(GameMap map, MatchState state, SeatId seat, IReadOnlySet<UnitId> unavailable)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unavailable);
        Owner owner = Owner.Of(seat);
        SeatPerspective view = SeatPerspective.For(map, state, seat);
        MatchUnit[] enemies = [.. view.Units.Where(unit => unit.Owner != owner)];
        if (enemies.Length == 0)
        {
            return [];
        }

        HexCell[] bases =
        [
            .. state.Control.Where(pair => pair.Value == owner && state.Infrastructure.GetValueOrDefault(pair.Key).Airports > 0)
                .Select(pair => pair.Key)
                .OrderBy(cell => cell.ToString(), StringComparer.Ordinal),
        ];
        if (bases.Length == 0)
        {
            return [];
        }

        HashSet<UnitId> holdingFire = TempoRuleAttacks.HoldingFire(state, owner);
        var distances = new Dictionary<HexCell, int?>();
        int? NearestEnemy(HexCell cell)
        {
            if (distances.TryGetValue(cell, out int? known))
            {
                return known;
            }

            int? nearest = null;
            foreach (MatchUnit enemy in enemies)
            {
                if (HexRange.Distance(cell, enemy.Cell) is { } away && (nearest is null || away < nearest))
                {
                    nearest = away;
                }
            }

            distances[cell] = nearest;
            return nearest;
        }

        List<FerryOrder> ferries = [];
        foreach (MatchUnit unit in state.Units.Where(candidate => candidate.Owner == owner && candidate.Type == UnitType.Air))
        {
            if (unavailable.Contains(unit.Id) || holdingFire.Contains(unit.Id) || NearestEnemy(unit.Cell) is not { } current || current <= CombatValues.AirStrikeRange)
            {
                continue;
            }

            HexCell? best = null;
            int bestDistance = 0;
            foreach (HexCell candidate in bases)
            {
                if (candidate == unit.Cell || NearestEnemy(candidate) is not { } away || away >= current)
                {
                    continue;
                }

                if (best is null || away < bestDistance)
                {
                    best = candidate;
                    bestDistance = away;
                }
            }

            if (best is { } target && AirRules.Check(map, state, seat, new FerryOrder(unit.Id, target)) is null)
            {
                ferries.Add(new FerryOrder(unit.Id, target));
            }
        }

        return [.. ferries];
    }

    /// <summary>Checks a model's ferries and adds the sweep's.</summary>
    /// <remarks>
    /// <para>Purpose: A model's ferry for a unit that strikes in the same turn, or that fails the ferry check, is dropped with a reason. The sweep then fills in the air units that are still idle.</para>
    /// <para>When to use: When a reply's ferry rows are applied.</para>
    /// <para>Expected outcome: The model's kept ferries followed by the sweep's, and the drop reasons in the order of the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="modelFerries">The ferries the model ordered.</param>
    /// <param name="striking">The units that strike this turn.</param>
    /// <param name="dropping">The units that drop this turn.</param>
    /// <param name="label">Gives the name the model knows a unit by.</param>
    public static (ImmutableArray<FerryOrder> Ferries, ImmutableArray<string> DropReasons) Build(GameMap map, MatchState state, SeatId seat, IReadOnlyList<FerryOrder> modelFerries, IReadOnlySet<UnitId> striking, IReadOnlySet<UnitId> dropping, Func<UnitId, string> label)
    {
        ArgumentNullException.ThrowIfNull(modelFerries);
        ArgumentNullException.ThrowIfNull(striking);
        ArgumentNullException.ThrowIfNull(dropping);
        ArgumentNullException.ThrowIfNull(label);
        List<FerryOrder> kept = [];
        List<string> reasons = [];
        foreach (FerryOrder order in modelFerries)
        {
            if (striking.Contains(order.Unit))
            {
                reasons.Add($"Air unit {label(order.Unit)} cannot strike and ferry in the same turn");
            }
            else if (AirRules.Check(map, state, seat, order) is { } reason)
            {
                reasons.Add($"Ferry {label(order.Unit)}: {reason}");
            }
            else
            {
                kept.Add(order);
            }
        }

        HashSet<UnitId> unavailable = [.. striking, .. dropping, .. kept.Select(order => order.Unit)];
        return ([.. kept, .. Collect(map, state, seat, unavailable)], [.. reasons]);
    }
}
