using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Checks a human party's beat orders before and after they are played.</summary>
/// <remarks>
/// <para>Purpose: The battle runner checks a commit by playing it against a copy of the match, and after a refused beat it must know whose orders to take back. Both play one party's orders alone with a throwaway random source.</para>
/// <para>When to use: By <see cref="BattleRunner"/>.</para>
/// <para>Expected outcome: A refusal text or a seat. Only <see cref="Commit"/> changes the match, and only when a boarding is refused after the beat's fire.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BeatChecks
{
    /// <summary>Checks a party's orders for the beat without playing the beat.</summary>
    /// <remarks>
    /// <para>Purpose: A bad row refuses the whole commit, as the reference's commit does, so the human can fix it before the beat is due. The match's own draws do not change. A boarding refused after the beat's fire keeps what that fire did to the match, as the reference's refused commit does (a kept reference bug, by the user's decision), and the battle stays as it was.</para>
    /// <para>When to use: Before a human party's orders are committed.</para>
    /// <para>Expected outcome: Null when the orders hold and the match unchanged, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match with its battle.</param>
    /// <param name="map">The map.</param>
    /// <param name="seat">The party's seat.</param>
    /// <param name="orders">The orders.</param>
    public static string? Commit(HostedMatch match, GameMap map, SeatId seat, BeatOrders orders)
    {
        if (!orders.HasAnyOrders || match.State.Battle is not { } battle)
        {
            return null;
        }

        if (RepeatedUnit(orders) is { } repeated)
        {
            return $"Duplicate beat order for {repeated}";
        }

        BeatAttempt attempt = BattleBeat.Resolve(map, match.State, [(seat, orders)], new SeededRandomSources());
        if (attempt.StateWhenRefused is { } left)
        {
            GameLog.Info("Kept the fire of a refused beat commit in battle {0}", battle.Id);
            match.Adopt(left with { Battle = battle });
        }

        return attempt.Failure;
    }

    /// <summary>Finds a sub-unit that was given two orders of one kind.</summary>
    /// <remarks>
    /// <para>Purpose: The beat plays every strike and shot of its list, so a client that names one sub-unit many times would fire it many times. The game's own client and the reply reader never send such a list.</para>
    /// <para>When to use: Before a person's orders are tried.</para>
    /// <para>Expected outcome: The first such sub-unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The orders.</param>
    private static SubUnitId? RepeatedUnit(BeatOrders orders)
    {
        IEnumerable<SubUnitId>[] kinds =
        [
            orders.Moves.Select(row => row.Unit),
            orders.Ranged.Select(row => row.Unit),
            orders.Strikes.Select(row => row.Unit),
            orders.Drops.Select(row => row.Unit),
            orders.Ferries.Select(row => row.Unit),
            orders.Embarks.Select(row => row.Unit),
        ];
        return kinds.SelectMany(units => units.GroupBy(unit => unit).Where(group => group.Count() > 1).Select(group => (SubUnitId?)group.Key)).FirstOrDefault();
    }

    /// <summary>Finds the party whose orders refused the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The lead's orders are checked first, so the lead refused the beat unless its own orders pass alone. Only a human opposing party of a two-party battle can refuse after that.</para>
    /// <para>When to use: When a beat was refused, before the match changes.</para>
    /// <para>Expected outcome: The seat whose orders are taken back, or null when the lead is not a seat.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no battle is active.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match with its battle.</param>
    /// <param name="plans">The orders of each seat.</param>
    public static SeatId? RefusedParty(GameMap map, MatchState state, IReadOnlyDictionary<SeatId, BeatOrders> plans)
    {
        Battle battle = state.Battle ?? throw new InvalidOperationException("No battle is active.");
        SeatId? lead = battle.Parties.Lead.Seat;
        if (lead is not { } leadSeat || !state.IsHuman(battle.Parties.Opposing) || battle.Parties.Opposing.Seat is not { } other || !plans.TryGetValue(leadSeat, out BeatOrders? own))
        {
            return lead;
        }

        return BattleBeat.Resolve(map, state, [(leadSeat, own)], new SeededRandomSources()).Failure is null ? other : lead;
    }
}
