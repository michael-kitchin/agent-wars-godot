using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>One side's marches in a beat.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalSeatMarch</c>.</para>
/// <para>When to use: As the input of <see cref="BeatHeadOn.WithoutHolders"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Side">The side that gave the orders.</param>
/// <param name="Orders">Its marches.</param>
internal sealed record SideMarch(Owner Side, ImmutableArray<BeatMove> Orders);

/// <summary>The marches that remain after head-on contact, and the contacts found.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalHeadOnOutcome</c>.</para>
/// <para>When to use: Returned by <see cref="BeatHeadOn.WithoutHolders"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="First">The first side's marches without the ones that hold their cell.</param>
/// <param name="Second">The second side's marches without the ones that hold their cell.</param>
/// <param name="Contacts">The contacts, in the order of their cells.</param>
internal sealed record HeadOnOutcome(ImmutableArray<BeatMove> First, ImmutableArray<BeatMove> Second, ImmutableArray<HeadOnPick<SubUnitId>> Contacts);

/// <summary>Head-on contact between two sides' marches in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalHeadOnContact.ts</c>. When two units of opposed sides would cross the same border in opposite directions, one draw decides which cell is held, and the units that start in the held cell do not move, so both sides meet in it. The draw is made through <see cref="IRandomSources"/>, in the same pair order as a strategic turn, with a seed that names the battle and its beat.</para>
/// <para>When to use: Once a beat, with both sides' marches, before they are played.</para>
/// <para>Expected outcome: The marches that remain and the contacts, as a pure function of the battle, the seed and the draws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BeatHeadOn
{
    /// <summary>Takes the moves of the units that hold their cell out of both sides' marches.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>withoutTacticalHeadOnHolderMoves</c>.</para>
    /// <para>When to use: Once a beat.</para>
    /// <para>Expected outcome: Both sides' marches without the holders' orders, in their order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="first">The first side's marches.</param>
    /// <param name="second">The second side's marches.</param>
    /// <param name="random">The random sources.</param>
    public static HeadOnOutcome WithoutHolders(BattleContext context, MarchPlanCache cache, SideMarch first, SideMarch second, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        Battle battle = context.Battle;
        GameLog.Debug("Resolving head-on contact of battle {0} beat {1}", battle.Id, battle.Beat);
        string scope = string.Create(CultureInfo.InvariantCulture, $"{context.State.Seed}|tactical|{battle.StrategicTurn}|{battle.Id}|{battle.Beat}");
        (ImmutableArray<HeadOnPick<SubUnitId>> contacts, HashSet<SubUnitId> cancelled) = HeadOnContact.Resolve(
            [.. Movers(context, cache, first), .. Movers(context, cache, second)],
            scope,
            random);
        return new HeadOnOutcome(
            [.. first.Orders.Where(order => !cancelled.Contains(order.Unit))],
            [.. second.Orders.Where(order => !cancelled.Contains(order.Unit))],
            contacts);
    }

    /// <summary>Lists the units of a side that would change cell, with the cell where each would stop.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalSeatMovers</c>. The side's orders are checked in order on a copy that the earlier ones moved. A later order for the same unit replaces the earlier stop but keeps its place in the list.</para>
    /// <para>When to use: By <see cref="WithoutHolders"/> only.</para>
    /// <para>Expected outcome: One mover for each unit whose stop differs from its cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="march">The side's marches.</param>
    private static List<(SubUnitId Unit, Owner Owner, HexCell From, HexCell To)> Movers(BattleContext context, MarchPlanCache cache, SideMarch march)
    {
        if (march.Orders.IsEmpty)
        {
            return [];
        }

        BattleContext current = context;
        var stops = new OrderedDictionary<SubUnitId, HexCell>();
        foreach (BeatMove order in march.Orders)
        {
            MovementOutcome outcome = MovementOutcomes.ForSide(current, cache, march.Side, order);
            if (!outcome.Ok || current.Find(order.Unit) is not { } unit)
            {
                continue;
            }

            SubUnit moved = BattleProjection.WithMarchStop(unit, outcome.Applied);
            current = current with { Battle = current.Battle with { SubUnits = [.. current.Battle.SubUnits.Select(candidate => candidate.Id == order.Unit ? moved : candidate)] } };
            stops[order.Unit] = outcome.Applied;
        }

        return [.. stops.Select(pair => (Unit: pair.Key, Original: context.Find(pair.Key), To: pair.Value))
            .Where(row => row.Original is not null && row.Original.Cell != row.To)
            .Select(row => (row.Unit, march.Side, row.Original?.Cell ?? row.To, row.To))];
    }
}
