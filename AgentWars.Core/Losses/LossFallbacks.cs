using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Works out the fallback blame for losses that no kill edge explains.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's buildFallbacks and baseLossCause.</para>
/// <para>When to use: By LossContext.Of.</para>
/// <para>Expected outcome: The fallback for each unit lost to a lost air base, an air strike, a missile or a flight that did not return.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LossFallbacks
{
    /// <summary>Builds the fallbacks.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: A fallback for each unit it covers. A later rule replaces an earlier one for the same unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts of the turn.</param>
    /// <param name="unitFacts">The owner and type of every unit.</param>
    /// <param name="lossHexes">Where each unit was lost.</param>
    public static Dictionary<UnitId, LossFallback> Build(TurnLossFacts facts, Dictionary<UnitId, (Owner Owner, UnitType Type)> unitFacts, Dictionary<UnitId, HexCell> lossHexes)
    {
        Dictionary<UnitId, LossFallback> fallbacks = [];
        foreach (UnitId victim in facts.BaseLoss)
        {
            if (lossHexes.TryGetValue(victim, out HexCell hex) && unitFacts.TryGetValue(victim, out (Owner Owner, UnitType Type) fact))
            {
                fallbacks[victim] = BaseLossCause(hex, fact.Owner, facts);
            }
        }

        foreach (RemovedUnit removed in facts.AirStrikeRemoved)
        {
            if (!unitFacts.TryGetValue(removed.Unit, out (Owner Owner, UnitType Type) fact))
            {
                continue;
            }

            StrikeMove[] strikers = lossHexes.TryGetValue(removed.Unit, out HexCell hex) ? [.. facts.StrikeMoves.Where(move => move.Target == hex && move.Owner != fact.Owner)] : [];
            fallbacks[removed.Unit] = new LossFallback(strikers.Length > 0 ? [.. strikers.Select(move => move.Owner).Distinct()] : null, [.. strikers.Select(move => move.Unit)]);
        }

        foreach (StrikeMove move in facts.StrikeMoves.Concat(facts.DropMoves).Where(move => !move.ReturnsToBase))
        {
            fallbacks[move.Unit] = new LossFallback(Defenders(move.Target, move.Owner, facts), []);
        }

        foreach (LaunchFact launch in facts.Launches)
        {
            foreach (UnitId destroyed in launch.DestroyedAir)
            {
                fallbacks[destroyed] = new LossFallback([launch.Owner], [launch.Unit]);
            }
        }

        return fallbacks;
    }

    /// <summary>Names the owners who held a hex against a flight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's hexDefenders: the other owners that had units on the hex, else its controller, else nobody known.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The owners, or null when unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex.</param>
    /// <param name="victimOwner">The owner of the flight.</param>
    /// <param name="facts">The facts of the turn.</param>
    private static ImmutableArray<Owner>? Defenders(HexCell hex, Owner victimOwner, TurnLossFacts facts)
    {
        ImmutableArray<Owner> owners = [.. facts.UnitsBefore.Where(unit => unit.Cell == hex && unit.Owner != victimOwner).Select(unit => unit.Owner).Distinct()];
        if (owners.Length > 0)
        {
            return owners;
        }

        return facts.ControllerBefore.TryGetValue(hex, out Owner controller) && controller != victimOwner ? [controller] : null;
    }

    /// <summary>Blames the loss of an air unit whose base was gone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's baseLossCause: whoever took the hex, else the strikers or missiles that destroyed its airport.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The fallback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex.</param>
    /// <param name="victimOwner">The owner of the lost unit.</param>
    /// <param name="facts">The facts of the turn.</param>
    private static LossFallback BaseLossCause(HexCell hex, Owner victimOwner, TurnLossFacts facts)
    {
        if (facts.Transitions.FirstOrDefault(change => change.Cell == hex && change.To != victimOwner) is { } taken)
        {
            return new LossFallback([taken.To], []);
        }

        List<(UnitId Unit, Owner Owner)> actors = [];
        if (facts.StrikeInfrastructure.Any(change => change.Cell == hex && change.Type == StrikeTarget.Airport))
        {
            actors.AddRange(facts.StrikeMoves.Where(move => move.Target == hex).Select(move => (move.Unit, move.Owner)));
        }

        if (facts.MissileInfrastructure.Any(change => change.Cell == hex && change.Type == StrikeTarget.Airport))
        {
            actors.AddRange(facts.Launches.Where(launch => launch.Target == hex).Select(launch => (launch.Unit, launch.Owner)));
        }

        (UnitId Unit, Owner Owner)[] foreign = [.. actors.Where(actor => actor.Owner != victimOwner)];
        return new LossFallback([.. foreign.Select(actor => actor.Owner).Distinct()], [.. foreign.Select(actor => actor.Unit)]);
    }
}
