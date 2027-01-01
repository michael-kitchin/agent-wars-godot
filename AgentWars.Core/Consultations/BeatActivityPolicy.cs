using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Consultations;

/// <summary>Tells who acted on a beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seatHadTacticalBeatResolutionActions</c> and <c>enemyHadTacticalBeatResolutionActions</c>, which decide whether an idle seat or an active enemy calls for a consultation. In a battle between two sides the reference lists every march under the opposing party's moves, lead first, and reads the owner of each march. In a battle with a human the lead's marches are the human's and the opposing party's are the opponent's.</para>
/// <para>When to use: By <see cref="BattleConsults"/> after a beat.</para>
/// <para>Expected outcome: A yes or no for each question.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BeatActivityPolicy
{
    /// <summary>Tells whether the seat's sub-units marched or fought on the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Idle detection. In a battle between two sides any march of the seat counts, a march that stayed on its cell included, and so does a ranged or air order and a kill. In a battle with a human, only a march or an order of the opposing party counts.</para>
    /// <para>When to use: For the seat that is asked.</para>
    /// <para>Expected outcome: True when the seat marched, fired or scored a kill.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match, whose seats name the owner of an ID.</param>
    /// <param name="battle">The battle after the beat.</param>
    /// <param name="playback">The beat's playback.</param>
    /// <param name="seat">The seat.</param>
    public static bool SeatActed(MatchState state, Battle battle, BeatPlayback playback, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(playback);
        GameLog.Trace("Reading whether {0} acted on beat {1}", seat, battle.Beat);
        Owner own = Owner.Of(seat);
        if (battle.Parties.Shape == BattleShape.TwoParty)
        {
            if (AllMoves(playback).Any(move => OwnerOf(state, battle, move.Unit) == own) || FiredOwners(battle, playback).Contains(own))
            {
                return true;
            }
        }
        else if (battle.Parties.Opposing == own && (!playback.OpposingMoves.IsEmpty || playback.OpposingFired))
        {
            return true;
        }

        HashSet<SubUnitId> ids = [.. battle.SubUnits.Where(unit => unit.Owner == own).Select(unit => unit.Id)];
        return Killers(playback).Any(ids.Contains);
    }

    /// <summary>Tells whether another seat's sub-units marched, fired, scored a kill or damaged a sub-unit of the seat on the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Enemy-observable detection. Neutral fire that damages nothing of the seat does not count. A march that stayed on its cell does not either.</para>
    /// <para>When to use: For the seat that is asked.</para>
    /// <para>Expected outcome: True when another seat marched to a new cell, fired or scored a kill, or a sub-unit of the seat was hit and still stands.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match, whose seats name the owner of an ID.</param>
    /// <param name="battle">The battle after the beat.</param>
    /// <param name="playback">The beat's playback.</param>
    /// <param name="seat">The seat.</param>
    public static bool EnemyActed(MatchState state, Battle battle, BeatPlayback playback, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(playback);
        GameLog.Trace("Reading whether the enemies of {0} acted on beat {1}", seat, battle.Beat);
        Owner own = Owner.Of(seat);
        if (battle.Parties.Shape == BattleShape.TwoParty)
        {
            if (AllMoves(playback).Any(move => OwnerOf(state, battle, move.Unit) is { Seat: not null } owner && owner != own && HasMoved(move))
                || FiredOwners(battle, playback).Any(owner => owner != own))
            {
                return true;
            }
        }
        else if (playback.LeadMoves.Any(HasMoved) || playback.LeadFired)
        {
            return true;
        }

        // Return fire or anti-air fire that only damaged a sub-unit of the seat is the enemy's doing too.
        if (playback.Damaged.Any(row => row.Owner == own))
        {
            return true;
        }

        HashSet<SubUnitId> enemies = [.. battle.SubUnits.Where(unit => unit.Owner.Seat is not null && unit.Owner != own).Select(unit => unit.Id)];
        return Killers(playback).Any(enemies.Contains);
    }

    /// <summary>Lists every march of a beat of a battle between two sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts both parties' marches in one list, lead first.</para>
    /// <para>When to use: By <see cref="SeatActed"/> and <see cref="EnemyActed"/> for a battle between two sides.</para>
    /// <para>Expected outcome: The lead's marches and then the opposing party's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The beat's playback.</param>
    internal static ImmutableArray<PlaybackMarch> AllMoves(BeatPlayback playback) => [.. playback.LeadMoves, .. playback.OpposingMoves];

    /// <summary>Tells whether a march changed the cell of its sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>hasNonNoopMarchMoves</c>.</para>
    /// <para>When to use: By <see cref="EnemyActed"/>.</para>
    /// <para>Expected outcome: True when it started and stopped on different cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="move">The march.</param>
    private static bool HasMoved(PlaybackMarch move) => move.From != move.To;

    /// <summary>Names the owner of a march's sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalPlaybackUnitOwner</c>: the battle's roster first, then the seat whose side code the ID carries. A sub-unit that was lost on the beat is no longer on the roster.</para>
    /// <para>When to use: By <see cref="SeatActed"/> and <see cref="EnemyActed"/>.</para>
    /// <para>Expected outcome: The owner, or neutral when nothing names one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="unit">The sub-unit.</param>
    internal static Owner OwnerOf(MatchState state, Battle battle, SubUnitId unit)
    {
        if (battle.SubUnits.FirstOrDefault(row => row.Id == unit) is { } found)
        {
            return found.Owner;
        }

        MatchSeat? seat = state.Seats.FirstOrDefault(candidate => candidate.Code == unit.Parent.Side);
        return seat is null ? Owner.Neutral : Owner.Of(seat.Id);
    }

    /// <summary>Names the parties that gave ranged or air orders.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiSeatsWithRangedOrAirOrders</c>.</para>
    /// <para>When to use: By <see cref="SeatActed"/> and <see cref="EnemyActed"/> for a battle between two sides.</para>
    /// <para>Expected outcome: The lead, the opposing party, both or neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="playback">The beat's playback.</param>
    private static IEnumerable<Owner> FiredOwners(Battle battle, BeatPlayback playback)
    {
        if (playback.LeadFired)
        {
            yield return battle.Parties.Lead;
        }

        if (playback.OpposingFired)
        {
            yield return battle.Parties.Opposing;
        }
    }

    /// <summary>Lists the killers of every kill of the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads direct fire, air strikes, return fire and melee, in that order.</para>
    /// <para>When to use: By <see cref="SeatActed"/> and <see cref="EnemyActed"/>.</para>
    /// <para>Expected outcome: Each killer once for each kill it shares.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The beat's playback.</param>
    private static IEnumerable<SubUnitId> Killers(BeatPlayback playback) =>
        new[] { playback.KillsByDirectFire, playback.KillsByAirStrike, playback.KillsByReturnFire, playback.KillsByMelee }.SelectMany(bucket => bucket).SelectMany(kill => kill.Killers);
}
