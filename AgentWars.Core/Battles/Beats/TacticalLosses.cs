using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Sorts the losses of a battle beat into groups and says who caused each.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's tacticalLossAttribution and the part of lossSummaryFromResolution that a beat uses. It shares the attribution rules of the strategic turn and builds its own lookups from the beat's records, keyed by sub-unit.</para>
/// <para>When to use: Once for each resolved beat, when its loss note is written.</para>
/// <para>Expected outcome: A summary whose units carry stand-in IDs of <see cref="TacticalLossIds"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TacticalLosses
{
    /// <summary>Picks the removed units that the note files as air-strike losses.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>lossNoteAirStrikeRemovedUnits</c>. Units that an air strike destroyed, and strikers that did not come home, except those that ranged fire had already claimed.</para>
    /// <para>When to use: Before <see cref="Summarize"/>.</para>
    /// <para>Expected outcome: A subset of the removed units, in their order. The same rule holds for every owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="removed">The removed sub-units of the beat.</param>
    /// <param name="airStrikeKills">The air-strike kills. An edge with no killers still names a victim.</param>
    /// <param name="directFireKills">The direct-fire kills.</param>
    /// <param name="strikeMoves">The air-strike rows. A row that does not return marks a lost striker.</param>
    public static ImmutableArray<SubUnit> AirStrikeRemoved(IEnumerable<SubUnit> removed, IEnumerable<BattleKill> airStrikeKills, IEnumerable<BattleKill> directFireKills, IEnumerable<AirStrikeMove> strikeMoves)
    {
        ArgumentNullException.ThrowIfNull(removed);
        ArgumentNullException.ThrowIfNull(airStrikeKills);
        ArgumentNullException.ThrowIfNull(directFireKills);
        ArgumentNullException.ThrowIfNull(strikeMoves);
        GameLog.Trace("Picking the air-strike losses of a beat");
        HashSet<SubUnitId> victims = [.. airStrikeKills.Select(kill => kill.Victim)];
        HashSet<SubUnitId> ranged = [.. directFireKills.Select(kill => kill.Victim)];
        HashSet<SubUnitId> lostStrikers = [.. strikeMoves.Where(move => !move.ReturnsToBase).Select(move => move.Unit)];
        return [.. removed.Where(unit => victims.Contains(unit.Id) || (lostStrikers.Contains(unit.Id) && !ranged.Contains(unit.Id)))];
    }

    /// <summary>Sorts and attributes the losses of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the beat's whole record with no fog filtering, as the reference's note writer does.</para>
    /// <para>When to use: Once for each resolved beat.</para>
    /// <para>Expected outcome: One row for each owner that lost a unit, in the order of the first loss, each unit with its attribution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The records of the beat.</param>
    public static TurnLossSummary Summarize(TacticalLossInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Debug("Sorting the {0} losses of a beat", input.Removed.Length);
        ImmutableArray<SubUnit> airStrikeRemoved = AirStrikeRemoved(input.Removed, input.AirStrike, input.DirectFire, input.StrikeMoves);
        TurnLossSummary sorted = Sort(input, airStrikeRemoved);
        return LossAttributor.Attribute(sorted, Context(input));
    }

    /// <summary>Sorts the lost units into groups.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildTurnLossSummary</c> for a beat: an air-strike victim first, then direct fire, return fire and melee, then the strikers lost without a kill, and every other loss last.</para>
    /// <para>When to use: By <see cref="Summarize"/>.</para>
    /// <para>Expected outcome: A summary with no attributions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The records of the beat.</param>
    /// <param name="airStrikeRemoved">The units the note files as air-strike losses.</param>
    private static TurnLossSummary Sort(TacticalLossInput input, ImmutableArray<SubUnit> airStrikeRemoved)
    {
        Dictionary<SubUnitId, SubUnit> meta = input.Removed.Concat(airStrikeRemoved).GroupBy(unit => unit.Id).ToDictionary(group => group.Key, group => group.Last());
        HashSet<SubUnitId> lostStrikers = [.. input.StrikeMoves.Where(move => !move.ReturnsToBase).Select(move => move.Unit)];
        List<(SubUnitId Unit, LossBucket Cause)> causes = [];
        HashSet<SubUnitId> assigned = [];
        void Assign(IEnumerable<BattleKill> edges, Func<BattleKill, LossBucket> cause)
        {
            foreach (BattleKill edge in edges.Where(edge => assigned.Add(edge.Victim)))
            {
                causes.Add((edge.Victim, cause(edge)));
            }
        }

        LossBucket Classify(BattleKill edge)
        {
            if (!meta.TryGetValue(edge.Victim, out SubUnit? victim) || victim.Type != UnitType.Air)
            {
                return LossBucket.AirStrike;
            }

            if (edge.Killers.IsDefaultOrEmpty)
            {
                return LossBucket.ReturnFire;
            }

            return meta.TryGetValue(edge.Killers[0], out SubUnit? killer) && killer.Owner != victim.Owner ? LossBucket.ReturnFire : LossBucket.AirStrike;
        }

        Assign(input.AirStrike, Classify);
        Assign(input.DirectFire, _ => LossBucket.Ranged);
        Assign(input.ReturnFire, _ => LossBucket.ReturnFire);
        Assign(input.Melee, _ => LossBucket.Melee);
        foreach (SubUnit unit in airStrikeRemoved.Where(unit => assigned.Add(unit.Id)))
        {
            BattleKill[] named = [.. input.AirStrike.Where(edge => edge.Victim == unit.Id)];
            causes.Add((unit.Id, named.Length > 0 ? Classify(named[0]) : lostStrikers.Contains(unit.Id) ? LossBucket.ReturnFire : LossBucket.AirStrike));
        }

        foreach (SubUnit unit in meta.Values.Where(unit => !assigned.Contains(unit.Id)))
        {
            causes.Add((unit.Id, LossBucket.Other));
        }

        List<Owner> owners = [];
        Dictionary<Owner, PlayerLossSummary> byOwner = [];
        HashSet<SubUnitId> claimed = [];
        foreach ((SubUnitId id, LossBucket cause) in causes)
        {
            if (!meta.TryGetValue(id, out SubUnit? snapshot) || !claimed.Add(id))
            {
                continue;
            }

            if (!byOwner.TryGetValue(snapshot.Owner, out PlayerLossSummary? summary))
            {
                owners.Add(snapshot.Owner);
                summary = PlayerLossSummary.Empty;
            }

            byOwner[snapshot.Owner] = summary.With(cause, summary.Of(cause).Add(new LostUnit(snapshot.Type, BattleLabels.Of(id), TacticalLossIds.Encode(id))));
        }

        return new TurnLossSummary([.. owners.Select(owner => new OwnerLosses(owner, byOwner[owner]))]);
    }

    /// <summary>Builds the lookups that attribution reads.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildTacticalLossAttributionContext</c>: killers of each cause, the owner and type of every unit that took part, loss cells with lost strikers and carriers placed at their target, cargo links, and a fallback for each striker lost with no kill.</para>
    /// <para>When to use: By <see cref="Summarize"/>.</para>
    /// <para>Expected outcome: A context that holds stand-in IDs only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The records of the beat.</param>
    private static LossContext Context(TacticalLossInput input)
    {
        Dictionary<UnitId, (Owner Owner, UnitType Type)> facts = [];
        foreach (SubUnit unit in input.BeforeFerry.Concat(input.After).Concat(input.Removed))
        {
            facts[TacticalLossIds.Encode(unit.Id)] = (unit.Owner, unit.Type);
        }

        Dictionary<UnitId, Geometry.HexCell> cells = [];
        foreach (SubUnit unit in input.Removed)
        {
            cells[TacticalLossIds.Encode(unit.Id)] = unit.Cell;
        }

        foreach (AirStrikeMove move in input.StrikeMoves.Where(move => !move.ReturnsToBase))
        {
            cells[TacticalLossIds.Encode(move.Unit)] = move.Target;
        }

        foreach (AirDropMove move in input.DropMoves.Where(move => !move.ReturnsToBase))
        {
            cells[TacticalLossIds.Encode(move.Unit)] = move.Target;
        }

        HashSet<SubUnitId> removedIds = [.. input.Removed.Select(unit => unit.Id)];
        Dictionary<UnitId, UnitId> carriers = [];
        foreach (SubUnit unit in input.BeforeFerry.Where(unit => unit.EmbarkedOn is { } carrier && removedIds.Contains(unit.Id) && removedIds.Contains(carrier)))
        {
            carriers[TacticalLossIds.Encode(unit.Id)] = TacticalLossIds.Encode(unit.EmbarkedOn ?? default);
        }

        return new LossContext
        {
            Facts = facts,
            Kills = new Dictionary<LossBucket, Dictionary<UnitId, ImmutableArray<UnitId>>>
            {
                [LossBucket.Ranged] = ByVictim(input.DirectFire),
                [LossBucket.ReturnFire] = ByVictim(input.ReturnFire),
                [LossBucket.Melee] = ByVictim(input.Melee),
                [LossBucket.AirStrike] = ByVictim(input.AirStrike),
            },
            LossHexOf = cells,
            CarrierOf = carriers,
            Fallbacks = Fallbacks(input, facts),
        };
    }

    /// <summary>Credits strikers and drop carriers lost with no kill to the other sides of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Infrastructure counter-fire kills a striker with no unit shooting. The owners opposing the striker are responsible.</para>
    /// <para>When to use: By <see cref="Context"/>.</para>
    /// <para>Expected outcome: One fallback for each lost striker or carrier that no kill names. The owners are null when no other owner took part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The records of the beat.</param>
    /// <param name="facts">The owner and type of every unit that took part, in order.</param>
    private static Dictionary<UnitId, LossFallback> Fallbacks(TacticalLossInput input, Dictionary<UnitId, (Owner Owner, UnitType Type)> facts)
    {
        HashSet<SubUnitId> named = [.. input.DirectFire.Concat(input.ReturnFire).Concat(input.Melee).Concat(input.AirStrike).Select(edge => edge.Victim)];
        Dictionary<UnitId, LossFallback> fallbacks = [];
        foreach ((SubUnitId unit, Owner owner) in input.StrikeMoves.Where(move => !move.ReturnsToBase).Select(move => (move.Unit, move.Owner)).Concat(input.DropMoves.Where(move => !move.ReturnsToBase).Select(move => (move.Unit, move.Owner))))
        {
            if (named.Contains(unit))
            {
                continue;
            }

            ImmutableArray<Owner> others = [.. facts.Values.Select(fact => fact.Owner).Where(other => other != owner).Distinct()];
            fallbacks[TacticalLossIds.Encode(unit)] = new LossFallback(others.IsEmpty ? null : others, []);
        }

        return fallbacks;
    }

    /// <summary>Maps each victim to its killers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>killerIdsByVictim</c>. The first edge of a victim wins.</para>
    /// <para>When to use: By <see cref="Context"/>.</para>
    /// <para>Expected outcome: A map of stand-in IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edges">The kills of one cause.</param>
    private static Dictionary<UnitId, ImmutableArray<UnitId>> ByVictim(ImmutableArray<BattleKill> edges)
    {
        Dictionary<UnitId, ImmutableArray<UnitId>> result = [];
        foreach (BattleKill edge in edges)
        {
            result.TryAdd(TacticalLossIds.Encode(edge.Victim), edge.Killers.IsDefault ? [] : [.. edge.Killers.Select(TacticalLossIds.Encode)]);
        }

        return result;
    }
}
