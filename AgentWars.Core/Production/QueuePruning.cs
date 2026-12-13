using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Production;

/// <summary>Removes queue rows that a hex can no longer build after it lost infrastructure.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>pruneBuildQueueForInfrastructureState</c>, so a damaged hex does not keep orders it can never fill.</para>
/// <para>When to use: After a hit changes the counts of a hex.</para>
/// <para>Expected outcome: A queue, stored points and kept item that agree with what the hex can build.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class QueuePruning
{
    /// <summary>Prunes one hex.</summary>
    /// <remarks>
    /// <para>Purpose: With no city cell left, everything is cleared. Otherwise the rows that the counts do not allow are dropped, treating sea access as present because a queued ship finishes even when the port has no water next to it. A kept item that is gone is no longer kept, and a kept item follows the last row.</para>
    /// <para>When to use: After the counts of a hex changed.</para>
    /// <para>Expected outcome: The new state. Stored points stay unless no city cell is left.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    public static MatchState Apply(GameMap map, MatchState state, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Pruning the queue of {0}", hex);
        if (!state.Production.TryGetValue(hex, out HexProduction? current))
        {
            return state;
        }

        HexInfrastructure infra = state.Infrastructure.GetValueOrDefault(hex);
        if (infra.UrbanCells <= 0)
        {
            return state with { Production = state.Production.Remove(hex) };
        }

        int intact = Fortifications.FortifiedCount(state, hex) + Fortifications.FortifiableCells(map, state, hex).Length;
        ImmutableArray<QueueItem> allowed = BuildRules.ItemsFor(map.Profile.Rules, infra, true, intact);
        if (current.Queue.IsDefaultOrEmpty)
        {
            return current.KeepBuilding is { } kept && !allowed.Contains(kept) ? state.WithProduction(hex, current with { KeepBuilding = null }) : state;
        }

        ImmutableArray<QueueEntry> filtered = [.. current.Queue.Where(entry => allowed.Contains(entry.Item))];
        QueueItem? keeping = current.KeepBuilding is null ? null : filtered.IsEmpty ? null : filtered[^1].Item;
        return state.WithProduction(hex, current with { Queue = filtered, KeepBuilding = keeping });
    }
}
