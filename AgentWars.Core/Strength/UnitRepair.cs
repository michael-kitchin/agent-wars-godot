using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>One step that a unit regained at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Lets the turn report name repaired units and their price.</para>
/// <para>When to use: Written by <see cref="UnitRepair"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The repaired unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Cell">Its hex.</param>
/// <param name="Price">The production points the hex paid.</param>
public sealed record RepairedUnit(UnitId Unit, Owner Owner, HexCell Cell, int Price);

/// <summary>What the repairs of a turn did.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state, what each hex spent and which units were repaired.</para>
/// <para>When to use: Returned by <see cref="UnitRepair.Run"/>.</para>
/// <para>Expected outcome: A hex that spent nothing is not in <see cref="Spent"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the repairs.</param>
/// <param name="Spent">The points each hex spent, which production takes off that hex's points.</param>
/// <param name="Repaired">One row for each repair, in the order made.</param>
public sealed record RepairResult(MatchState State, IReadOnlyDictionary<HexCell, int> Spent, ImmutableArray<RepairedUnit> Repaired);

/// <summary>Repairs damaged units in their side's cities at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: A unit regains at most one step a turn, paid from its hex's production of that turn.</para>
/// <para>When to use: After control changes and before production.</para>
/// <para>Expected outcome: With step losses off, the state unchanged and nothing spent. Neutral never repairs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitRepair
{
    /// <summary>Repairs what each controlled hex can pay for.</summary>
    /// <remarks>
    /// <para>Purpose: Walks the hexes in control order, and in a hex the units with most steps lost first, then by unit ID as ordinal text, until the next price does not fit.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The units with a step back and the points spent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state after control changes.</param>
    public static RepairResult Run(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        Dictionary<HexCell, int> spent = [];
        ImmutableArray<RepairedUnit>.Builder repaired = ImmutableArray.CreateBuilder<RepairedUnit>();
        if (!state.Settings.StepLosses || !state.Units.Any(UnitStrength.IsDamaged))
        {
            return new RepairResult(state, spent, repaired.ToImmutable());
        }

        GameLog.Debug("Repairing units after turn {0}", state.TurnNumber);
        ILookup<HexCell, MatchUnit> units = state.Units.ToLookup(unit => unit.Cell);
        foreach ((HexCell hex, Owner owner) in state.Control)
        {
            if (owner.Seat is null || units[hex].Any(unit => unit.Owner != owner))
            {
                continue;
            }

            HexInfrastructure infra = state.Infrastructure.GetValueOrDefault(hex);
            if (infra.UrbanCells <= 0 || (map.Hexes.TryGetValue(hex, out StrategicHex? strategic) && strategic.Role == HexRole.NeutralBorder))
            {
                continue;
            }

            int points = (state.Production.GetValueOrDefault(hex)?.StoredPoints ?? 0) + infra.UrbanCells;
            foreach (MatchUnit unit in units[hex]
                .Where(unit => unit.Carrier is null && UnitStrength.IsDamaged(unit) && CanServe(infra, unit.Type))
                .OrderByDescending(unit => unit.StepsLost)
                .ThenBy(unit => unit.Id.ToString(), StringComparer.Ordinal))
            {
                int price = RankBenefits.RepairPrice(map.Profile.Rules, state.Settings, unit.Type, ServiceLookup.Of(state, unit.Id));
                if (spent.GetValueOrDefault(hex) + price > points)
                {
                    break;
                }

                spent[hex] = spent.GetValueOrDefault(hex) + price;
                repaired.Add(new RepairedUnit(unit.Id, unit.Owner, hex, price));
            }
        }

        if (repaired.Count == 0)
        {
            return new RepairResult(state, spent, repaired.ToImmutable());
        }

        HashSet<UnitId> back = [.. repaired.Select(row => row.Unit)];
        MatchState after = state with { Units = [.. state.Units.Select(unit => back.Contains(unit.Id) ? unit with { StepsLost = unit.StepsLost - 1 } : unit)] };
        return new RepairResult(after, spent, repaired.ToImmutable());
    }

    /// <summary>Whether a hex has what a unit's type needs for repair.</summary>
    /// <remarks>
    /// <para>Purpose: A ship needs a seaport and an air unit an airport.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: True for every other type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="infra">The hex's infrastructure now.</param>
    /// <param name="type">The unit type.</param>
    private static bool CanServe(HexInfrastructure infra, UnitType type) => type switch
    {
        UnitType.Naval => infra.Seaports > 0,
        UnitType.Air => infra.Airports > 0,
        _ => true,
    };
}
