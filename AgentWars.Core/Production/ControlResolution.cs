using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Production;

/// <summary>Decides who controls each hex after combat and movement.</summary>
/// <remarks>
/// <para>Purpose: Gives a hex to the one owner whose units stand on it, or on an empty hex to the one owner whose units crossed it. Neutral wins an empty hex that it crossed. A hex with several owners keeps its controller, and so does a hex with a fortified cell.</para>
/// <para>When to use: At the end of a turn, before production.</para>
/// <para>Expected outcome: A new state and the changes in hex order. A hex that changes from one controller to another loses its queue, points and kept item.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ControlResolution
{
    /// <summary>Resolves control.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules above to every hex that holds a unit, has a controller or was crossed.</para>
    /// <para>When to use: Once at the end of each turn.</para>
    /// <para>Expected outcome: The changed state and the list of changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="traversed">The hexes that each owner crossed.</param>
    public static (MatchState State, ImmutableArray<ControlChange> Changes) Resolve(MatchState state, IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(traversed);
        GameLog.Debug("Resolving control of the hexes after turn {0}", state.TurnNumber);
        Dictionary<HexCell, HashSet<Owner>> occupants = [];
        foreach (MatchUnit unit in state.Units)
        {
            if (!occupants.TryGetValue(unit.Cell, out HashSet<Owner>? owners))
            {
                owners = [];
                occupants[unit.Cell] = owners;
            }

            owners.Add(unit.Owner);
        }

        SortedSet<HexCell> hexes = [.. occupants.Keys, .. state.Control.Keys, .. traversed.Values.SelectMany(cells => cells)];
        MatchState current = state;
        ImmutableArray<ControlChange>.Builder changes = ImmutableArray.CreateBuilder<ControlChange>();
        foreach (HexCell hex in hexes)
        {
            Owner? next = NextController(hex, occupants, traversed);
            Owner? before = current.Control.TryGetValue(hex, out Owner found) ? found : null;
            if (next is not { } winner || before == winner || Fortifications.FortifiedCount(current, hex) > 0)
            {
                continue;
            }

            current = current with { Control = current.Control.SetItem(hex, winner) };
            changes.Add(new ControlChange(hex, before, winner));
            if (before is not null)
            {
                current = current with { Production = current.Production.Remove(hex) };
            }
        }

        return (current, changes.ToImmutable());
    }

    /// <summary>Finds the owner that takes a hex, if any.</summary>
    /// <remarks>
    /// <para>Purpose: One occupant takes the hex, several take nothing, and an empty hex goes to Neutral when it crossed the hex, or else to the single seat that did.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The owner, or null when nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="occupants">The owners of the units on each hex.</param>
    /// <param name="traversed">The hexes that each owner crossed.</param>
    private static Owner? NextController(HexCell hex, Dictionary<HexCell, HashSet<Owner>> occupants, IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed)
    {
        if (occupants.TryGetValue(hex, out HashSet<Owner>? owners))
        {
            return owners.Count == 1 ? owners.First() : null;
        }

        if (traversed.TryGetValue(Owner.Neutral, out ImmutableSortedSet<HexCell>? neutral) && neutral.Contains(hex))
        {
            return Owner.Neutral;
        }

        Owner[] seats = [.. traversed.Where(pair => pair.Key != Owner.Neutral && pair.Value.Contains(hex)).Select(pair => pair.Key)];
        return seats.Length == 1 ? seats[0] : null;
    }
}
