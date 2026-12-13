using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>What the attribution of a turn's losses reads.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's LossAttributionContext: the owner and type of every unit that took part, the kill lists of each cause, where each unit was lost, who carried each unit, and the fallback blame.</para>
/// <para>When to use: Built once for each turn by Of.</para>
/// <para>Expected outcome: An immutable view over the facts of the turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LossContext
{
    /// <summary>The owner and type of every unit that took part.</summary>
    /// <remarks>
    /// <para>Purpose: The owner and type of every unit that took part.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The map the facts gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Dictionary<UnitId, (Owner Owner, UnitType Type)> Facts { get; init; }

    /// <summary>The killers of each victim, for the groups that have kill lists.</summary>
    /// <remarks>
    /// <para>Purpose: The killers of each victim, for the groups that have kill lists.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The map the facts gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Dictionary<LossBucket, Dictionary<UnitId, ImmutableArray<UnitId>>> Kills { get; init; }

    /// <summary>The hex where each unit was lost.</summary>
    /// <remarks>
    /// <para>Purpose: The hex where each unit was lost.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The map the facts gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Dictionary<UnitId, HexCell> LossHexOf { get; init; }

    /// <summary>The carrier of each unit lost with its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The carrier of each unit lost with its carrier.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The map the facts gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyDictionary<UnitId, UnitId> CarrierOf { get; init; }

    /// <summary>The blame for losses that no kill edge explains.</summary>
    /// <remarks>
    /// <para>Purpose: The blame for losses that no kill edge explains.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The map the facts gave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Dictionary<UnitId, LossFallback> Fallbacks { get; init; }

    /// <summary>Reads the context from the facts of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: The context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts of the turn.</param>
    public static LossContext Of(TurnLossFacts facts)
    {
        Dictionary<UnitId, (Owner Owner, UnitType Type)> unitFacts = [];
        foreach (MatchUnit unit in facts.UnitsBefore.Concat(facts.UnitsAfter))
        {
            unitFacts[unit.Id] = (unit.Owner, unit.Type);
        }

        foreach (StrikeMove move in facts.StrikeMoves)
        {
            unitFacts[move.Unit] = (move.Owner, move.Type);
        }

        foreach (StrikeMove move in facts.DropMoves)
        {
            unitFacts[move.Unit] = (move.Owner, UnitType.Air);
        }

        foreach (LaunchFact launch in facts.Launches)
        {
            unitFacts[launch.Unit] = (launch.Owner, UnitType.Missile);
        }

        foreach (RemovedUnit unit in facts.Removed)
        {
            unitFacts[unit.Unit] = (unit.Owner, unit.Type);
        }

        Dictionary<UnitId, HexCell> lossHexes = [];
        foreach (RemovedUnit unit in facts.Removed)
        {
            lossHexes[unit.Unit] = unit.Cell;
        }

        foreach (StrikeMove move in facts.DropMoves.Where(move => !move.ReturnsToBase))
        {
            lossHexes[move.Unit] = move.Target;
        }

        return new LossContext
        {
            Facts = unitFacts,
            Kills = new Dictionary<LossBucket, Dictionary<UnitId, ImmutableArray<UnitId>>>
            {
                [LossBucket.Ranged] = ByVictim(facts.DirectKills),
                [LossBucket.ReturnFire] = ByVictim(facts.ReturnKills),
                [LossBucket.Melee] = ByVictim(facts.Kills),
            },
            LossHexOf = lossHexes,
            CarrierOf = facts.CarrierByCargo,
            Fallbacks = LossFallbacks.Build(facts, unitFacts, lossHexes),
        };
    }

    /// <summary>Maps each victim to the killers of its first kill edge.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's killerIdsByVictim.</para>
    /// <para>When to use: By Of.</para>
    /// <para>Expected outcome: One entry for each victim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edges">The kill edges.</param>
    private static Dictionary<UnitId, ImmutableArray<UnitId>> ByVictim(ImmutableArray<KillEdge> edges)
    {
        Dictionary<UnitId, ImmutableArray<UnitId>> result = [];
        foreach (KillEdge edge in edges)
        {
            result.TryAdd(edge.Victim, edge.Killers);
        }

        return result;
    }

    /// <summary>Finds the killers that the kill lists give for a victim.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's edgeKillerIds: the list of the loss's own group first, then the other groups in order. The first list that names the victim wins, even when it is empty.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The unit IDs, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The lost unit.</param>
    /// <param name="cause">The unit's group.</param>
    public ImmutableArray<UnitId> EdgeKillers(UnitId victim, LossBucket cause)
    {
        foreach (LossBucket key in LossBuckets.All.Where(key => key == cause).Concat(LossBuckets.All.Where(key => key != cause)))
        {
            if (Kills.TryGetValue(key, out Dictionary<UnitId, ImmutableArray<UnitId>>? map) && map.TryGetValue(victim, out ImmutableArray<UnitId> ids))
            {
                return ids;
            }
        }

        return [];
    }

    /// <summary>Keeps the killers that belong to another owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's foreignKillers: each unit once, and only units whose owner is known and is not the victim's.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The killers with their types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The candidate units.</param>
    /// <param name="victimOwner">The owner of the lost unit.</param>
    public ImmutableArray<LossKiller> Foreign(IEnumerable<UnitId> ids, Owner victimOwner)
    {
        List<LossKiller> kept = [];
        foreach (UnitId id in ids)
        {
            if (Facts.TryGetValue(id, out (Owner Owner, UnitType Type) fact) && fact.Owner != victimOwner && kept.All(killer => killer.Unit != id))
            {
                kept.Add(new LossKiller(id, fact.Type));
            }
        }

        return [.. kept];
    }

    /// <summary>Lists the owners of some killers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's ownersOf: each owner once, in order.</para>
    /// <para>When to use: By the attribution.</para>
    /// <para>Expected outcome: The owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="killers">The killers.</param>
    public ImmutableArray<Owner> OwnersOf(ImmutableArray<LossKiller> killers) => [.. killers.Select(killer => Facts[killer.Unit].Owner).Distinct()];
}
