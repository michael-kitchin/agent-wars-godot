using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>Runs the talks and the consultations of one battle beat in the reference's order.</summary>
/// <remarks>
/// <para>Purpose: Ports the launch of the reference's <c>startTacticalPlanning</c> and the waits of <c>consultSeatsThroughPool</c>: one talk round for the seats that will be consulted, every talk settled before any orders call, and then every consultation started together, lead first, with the loop waiting for all of them.</para>
/// <para>When to use: By the host that runs a battle, once for each beat that has a seat to consult.</para>
/// <para>Expected outcome: The consultation results in the order of the seats, whatever order they finish in.</para>
/// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
/// </remarks>
public static class BattleRound
{
    /// <summary>Lists the seats to consult.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is consulted unless it is not a seat the host may launch, which covers a neutral party and a human, or its plan for this beat is already decided, with orders or with exit.</para>
    /// <para>When to use: At the start of a beat's planning.</para>
    /// <para>Expected outcome: The lead party's seat first, then the opposing party's seat, as the reference launches them.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="plans">The plans that are already stored.</param>
    /// <param name="canLaunch">Tells whether the host may consult the seat.</param>
    public static ImmutableArray<SeatId> Launchable(Battle battle, BattlePlans plans, Func<SeatId, bool> canLaunch)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(canLaunch);
        ImmutableArray<(SeatId Seat, BeatOrders Plan)> stored = plans.List(battle.Id);
        List<SeatId> seats = [];
        foreach (SeatId? party in new[] { battle.Parties.Lead.Seat, battle.Parties.Opposing.Seat })
        {
            if (party is not { } seat || seats.Contains(seat) || !canLaunch(seat))
            {
                continue;
            }

            if (stored.Any(row => row.Seat == seat && BeatOrders.IsDecided(row.Plan)))
            {
                GameLog.Debug("Skipping the launch of {0} in battle {1}, because its plan is decided", seat, battle.Id);
                continue;
            }

            seats.Add(seat);
        }

        return [.. seats];
    }

    /// <summary>Runs one beat's talks and consultations.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order that the models see: the talks come first, and the host settles their messages before the first consultation reads them.</para>
    /// <para>When to use: Once for each beat, with the seats from <see cref="Launchable"/>.</para>
    /// <para>Expected outcome: Every talk starts together and settles, then <paramref name="settle"/> runs, then every consultation starts together in seat order and settles.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <typeparam name="TTalk">What a talk gives.</typeparam>
    /// <typeparam name="TConsult">What a consultation gives.</typeparam>
    /// <param name="seats">The seats to consult.</param>
    /// <param name="talk">Runs one seat's talk.</param>
    /// <param name="settle">Applies the talks' results to the match before the consultations read it.</param>
    /// <param name="consult">Runs one seat's consultation.</param>
    /// <param name="cancellationToken">Cancels the round.</param>
    public static async Task<ImmutableArray<(SeatId Seat, TConsult Result)>> RunAsync<TTalk, TConsult>(
        ImmutableArray<SeatId> seats,
        Func<SeatId, Task<TTalk>> talk,
        Func<ImmutableArray<(SeatId Seat, TTalk Result)>, Task> settle,
        Func<SeatId, Task<TConsult>> consult,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(talk);
        ArgumentNullException.ThrowIfNull(settle);
        ArgumentNullException.ThrowIfNull(consult);
        if (seats.IsDefaultOrEmpty)
        {
            return [];
        }

        cancellationToken.ThrowIfCancellationRequested();
        Task<TTalk>[] talks = [.. seats.Select(talk)];
        await Task.WhenAll(talks).ConfigureAwait(false);
        await settle([.. seats.Select((seat, index) => (seat, talks[index].Result))]).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        Task<TConsult>[] consults = [.. seats.Select(consult)];
        await Task.WhenAll(consults).ConfigureAwait(false);
        return [.. seats.Select((seat, index) => (seat, consults[index].Result))];
    }
}
