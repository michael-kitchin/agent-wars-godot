using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Works out who is to blame for each unit a turn lost.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's lossAttributionCore and strategicLossAttribution. A loss is blamed first on the foreign units that killed it. A unit lost with its carrier shares its carrier's blame. Other losses fall back to the strikers, missiles or controllers that caused them.</para>
/// <para>When to use: Once for each turn, after the losses are sorted into groups.</para>
/// <para>Expected outcome: The same summary with an attribution on every unit that has an ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LossAttributor
{
    /// <summary>Adds the attribution to every lost unit.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: The summary with attributions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The sorted losses.</param>
    /// <param name="facts">The facts of the turn.</param>
    public static TurnLossSummary Attribute(TurnLossSummary summary, TurnLossFacts facts)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(facts);
        return Attribute(summary, LossContext.Of(facts));
    }

    /// <summary>Adds the attribution to every lost unit, from lookups the caller has built.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a battle beat build its own lookups, keyed by encoded sub-unit IDs, and share the rest of the rules.</para>
    /// <para>When to use: Once for each battle beat.</para>
    /// <para>Expected outcome: The summary with attributions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The sorted losses.</param>
    /// <param name="context">The lookups of the beat.</param>
    internal static TurnLossSummary Attribute(TurnLossSummary summary, LossContext context)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Debug("Attributing the losses of {0} owners", summary.ByOwner.Length);
        Dictionary<UnitId, (Owner Owner, LossBucket Cause)> places = [];
        foreach (OwnerLosses row in summary.ByOwner)
        {
            foreach (LossBucket bucket in LossBuckets.All)
            {
                foreach (LostUnit unit in row.Summary.Of(bucket).Where(unit => unit.Unit is not null))
                {
                    places[unit.Unit ?? default] = (row.Owner, bucket);
                }
            }
        }

        return new TurnLossSummary([.. summary.ByOwner.Select(row => new OwnerLosses(row.Owner, WithAttributions(row.Summary, places, context)))]);
    }

    /// <summary>Adds the attribution to the units of one summary.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of the groups and of the units.</para>
    /// <para>When to use: By Attribute.</para>
    /// <para>Expected outcome: The summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The owner's losses.</param>
    /// <param name="places">Where each unit was sorted.</param>
    /// <param name="context">What the attribution reads.</param>
    private static PlayerLossSummary WithAttributions(PlayerLossSummary summary, Dictionary<UnitId, (Owner Owner, LossBucket Cause)> places, LossContext context)
    {
        PlayerLossSummary result = summary;
        foreach (LossBucket bucket in LossBuckets.All)
        {
            result = result.With(bucket, [.. summary.Of(bucket).Select(unit => unit.Unit is { } id ? unit with { Attribution = AttributionFor(id, places, context, []) } : unit)]);
        }

        return result;
    }

    /// <summary>Works out the blame for one unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's attributionFor.</para>
    /// <para>When to use: By WithAttributions and by itself for a carrier.</para>
    /// <para>Expected outcome: The attribution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The unit.</param>
    /// <param name="places">Where each unit was sorted.</param>
    /// <param name="context">What the attribution reads.</param>
    /// <param name="visited">The units already followed, so a cycle ends.</param>
    private static LossAttribution AttributionFor(UnitId victim, Dictionary<UnitId, (Owner Owner, LossBucket Cause)> places, LossContext context, HashSet<UnitId> visited)
    {
        (Owner owner, LossBucket cause) = places[victim];
        HexCell? lossHex = context.LossHexOf.TryGetValue(victim, out HexCell cell) ? cell : null;
        ImmutableArray<LossKiller> edgeKillers = context.Foreign(context.EdgeKillers(victim, cause), owner);
        if (edgeKillers.Length > 0)
        {
            return new LossAttribution(owner, lossHex, context.OwnersOf(edgeKillers), edgeKillers);
        }

        if (context.CarrierOf.TryGetValue(victim, out UnitId carrierId) && places.ContainsKey(carrierId) && !visited.Contains(carrierId))
        {
            LossAttribution carrier = AttributionFor(carrierId, places, context, [.. visited, victim]);
            return new LossAttribution(
                owner,
                carrier.LossHex ?? lossHex,
                carrier.Responsible is { } responsible ? [.. responsible.Where(id => id != owner)] : null,
                [.. carrier.Killers.Where(killer => !(context.Facts.TryGetValue(killer.Unit, out (Owner Owner, UnitType Type) fact) && fact.Owner == owner))]);
        }

        if (context.Fallbacks.TryGetValue(victim, out LossFallback? fallback))
        {
            return new LossAttribution(owner, lossHex, fallback.Responsible is { } owners ? [.. owners.Where(id => id != owner)] : null, context.Foreign(fallback.Killers, owner));
        }

        return new LossAttribution(owner, lossHex, cause == LossBucket.Other ? [] : null, []);
    }
}
