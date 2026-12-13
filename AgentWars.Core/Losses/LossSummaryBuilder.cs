using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Sorts the units a turn lost into the six groups.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's buildTurnLossSummary as the strategic note calls it. A unit goes to the first group that claims it: direct fire, return fire, melee, missile, then air strike, and every other loss goes to the other group.</para>
/// <para>When to use: Once for each turn, before the losses are attributed.</para>
/// <para>Expected outcome: The units in the groups, each in the order the reference gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LossSummaryBuilder
{
    /// <summary>Builds the summary.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: Each owner that lost a unit, with its groups filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts of the turn.</param>
    public static TurnLossSummary Build(TurnLossFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        GameLog.Trace("Sorting {0} lost units into groups", facts.Removed.Length);
        List<UnitId> snapshotOrder = [];
        Dictionary<UnitId, RemovedUnit> snapshots = [];
        foreach (RemovedUnit unit in facts.Removed.Concat(facts.MissileRemoved).Concat(facts.AirStrikeRemoved).Concat(facts.DropCarriers))
        {
            if (snapshots.TryAdd(unit.Unit, unit))
            {
                snapshotOrder.Add(unit.Unit);
            }
            else
            {
                snapshots[unit.Unit] = unit;
            }
        }

        List<(UnitId Unit, LossBucket Cause)> causes = [];
        HashSet<UnitId> assigned = [];
        void Assign(IEnumerable<UnitId> units, Func<UnitId, LossBucket> cause)
        {
            foreach (UnitId unit in units.Where(unit => assigned.Add(unit)))
            {
                causes.Add((unit, cause(unit)));
            }
        }

        HashSet<UnitId> strikersLost = [.. facts.StrikeMoves.Concat(facts.DropMoves).Where(move => !move.ReturnsToBase).Select(move => move.Unit)];
        Assign(facts.DirectKills.Select(edge => edge.Victim), _ => LossBucket.Ranged);
        Assign(facts.ReturnKills.Select(edge => edge.Victim), _ => LossBucket.ReturnFire);
        Assign(facts.Kills.Select(edge => edge.Victim), _ => LossBucket.Melee);
        Assign(facts.MissileRemoved.Select(unit => unit.Unit), _ => LossBucket.MissileStrike);
        Assign(facts.AirStrikeRemoved.Concat(facts.DropCarriers).Select(unit => unit.Unit), unit => strikersLost.Contains(unit) ? LossBucket.ReturnFire : LossBucket.AirStrike);
        Assign(snapshotOrder, _ => LossBucket.Other);
        List<Owner> owners = [];
        Dictionary<Owner, PlayerLossSummary> byOwner = [];
        foreach ((UnitId unit, LossBucket cause) in causes)
        {
            if (!snapshots.TryGetValue(unit, out RemovedUnit? snapshot))
            {
                continue;
            }

            if (!byOwner.TryGetValue(snapshot.Owner, out PlayerLossSummary? summary))
            {
                owners.Add(snapshot.Owner);
                summary = PlayerLossSummary.Empty;
            }

            byOwner[snapshot.Owner] = summary.With(cause, summary.Of(cause).Add(new LostUnit(snapshot.Type, facts.Labels.TryGetValue(unit, out string? label) ? label : UnitLabels.Of(unit), unit)));
        }

        return new TurnLossSummary([.. owners.Select(owner => new OwnerLosses(owner, byOwner[owner]))]);
    }
}
