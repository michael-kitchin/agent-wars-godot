using System.Collections.Immutable;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>The result of starting a battle in a match.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>StartTacticalBattleIpcResult</c>: the new state, or the text of the refusal.</para>
/// <para>When to use: Returned by <see cref="BattleSession.Start"/>.</para>
/// <para>Expected outcome: A state or a refusal, never both.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state with the battle running, or null.</param>
/// <param name="Refusal">The reference's text of why no battle started, or null.</param>
/// <param name="Skipped">The number of parents that could not place every sub-unit.</param>
public sealed record BattleStartResult(MatchState? State, string? Refusal, int Skipped);

/// <summary>Starts a battle in a match and reads one back from a saved match.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>startTacticalBattleForEnclosingHex</c> and <c>tacticalBattlePersistence.ts</c>. A battle is placed, set on the state, and the cargo assignments and the AI parties' callbacks that the strategic map held are put aside until it ends.</para>
/// <para>When to use: When a player or the strategic phase starts a battle, and when a saved match is loaded.</para>
/// <para>Expected outcome: Pure functions of the match state and the draws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleSession
{
    /// <summary>The text of the refusal when a battle already runs.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AlreadyRunning = "A tactical battle is already in progress.";

    /// <summary>The text of the refusal when no reason is known.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CouldNotStart = "Could not start tactical battle.";

    /// <summary>Starts a battle in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Places the battle with the next id of the turn, sets it on the state, counts it, marks every human party as having fought this turn, captures the cargo links of the parents that fight and stashes the callbacks of the AI parties.</para>
    /// <para>When to use: When a battle is started.</para>
    /// <para>Expected outcome: The new state, or the reference's refusal. The turn's notes of an earlier battle are not kept in the port's memory, so there is nothing to clear.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex that is fought over.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="duringResolution">Whether a battle may start while the turn resolves.</param>
    /// <param name="id">The battle's id, or null for the next id of the turn. Its text seeds the placement, so a test that replays the reference's battle, and the host when it starts a running battle again in the copy that the match file holds, give that battle's id.</param>
    public static BattleStartResult Start(GameMap map, MatchState state, HexCell hex, IRandomSources random, bool duringResolution = false, BattleId? id = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        if (state.Battle is not null)
        {
            return new BattleStartResult(null, AlreadyRunning, 0);
        }

        BattlePlacement placed = BattleStart.Place(map, state, hex, id ?? BattleId.For(hex, state.TurnNumber, state.BattlesThisTurn + 1), random, duringResolution);
        if (placed.Battle is not { } battle)
        {
            return new BattleStartResult(null, placed.Failure ?? CouldNotStart, placed.Skipped);
        }

        GameLog.Debug("Starting battle {0} with {1} sub-units", battle.Id, battle.SubUnits.Length);
        HashSet<UnitId> parents = [.. battle.SubUnits.Select(unit => unit.Id.Parent)];
        MatchState started = state with
        {
            // The reference clears every tactical turn note when a battle starts, so a commander's strategy of an earlier battle is gone, and only the broadcasts stay.
            Seats = [.. state.Seats.Select(seat => seat.Memory.BattleBeats.Any(entry => entry.Strategy is not null) ? seat with { Memory = seat.Memory with { BattleBeats = [.. seat.Memory.BattleBeats.Select(entry => entry with { Strategy = null }).Where(entry => entry.Propaganda.Length > 0)] } } : seat)],
            Battle = battle,
            BattlesThisTurn = state.BattlesThisTurn + 1,
            FoughtThisTurn = state.FoughtThisTurn.Union(new[] { battle.Parties.Lead, battle.Parties.Opposing }.Where(state.CountsAsHuman).Select(owner => owner.Seat ?? default)),
            TransportBaseline = [.. state.Units.Where(unit => unit.Carrier is { } carrier && (parents.Contains(unit.Id) || parents.Contains(carrier))).Select(unit => new TransportLink(unit.Id, unit.Carrier ?? unit.Id))],
        };
        return new BattleStartResult(Stash(started, battle.Parties), null, placed.Skipped);
    }

    /// <summary>Puts away the callbacks of the AI parties while they fight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>stashOpponentCallbackSubscriptionsForTacticalBattle</c>. The opposing party is stashed when it is an AI seat, and the lead party too when it is another AI seat. A battle with no AI opposing party has an empty stash.</para>
    /// <para>When to use: When a battle starts.</para>
    /// <para>Expected outcome: The state with the stash set and the stashed seats' callbacks cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with the battle set.</param>
    /// <param name="parties">The parties.</param>
    private static MatchState Stash(MatchState state, BattleParties parties)
    {
        SeatId? opposing = AiSeat(state, parties.Opposing);
        SeatId? lead = opposing is null ? null : AiSeat(state, parties.Lead);
        List<SeatId> seats = [];
        if (opposing is { } first)
        {
            seats.Add(first);
        }

        if (lead is { } second && second != opposing)
        {
            seats.Add(second);
        }

        MatchState cleared = state;
        List<SeatCallbacks> stashed = [];
        foreach (SeatId seat in seats)
        {
            stashed.Add(new SeatCallbacks(seat, cleared.Seats.First(candidate => candidate.Id == seat).Memory.Callbacks));
            cleared = cleared.WithSeat(seat, own => own with { Memory = own.Memory with { Callbacks = [] } });
        }

        return cleared with { CallbackStash = new CallbackStash([.. stashed]) };
    }

    /// <summary>Gives the seat of an owner when it is an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isAiSeatId</c>.</para>
    /// <para>When to use: By <see cref="Stash"/> only.</para>
    /// <para>Expected outcome: The seat, or null for a human seat or Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    private static SeatId? AiSeat(MatchState state, Owner owner) =>
        owner.Seat is { } seat && state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai) ? seat : null;

    /// <summary>Drops a battle that no longer fits the strategic state it was saved with.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's restore checks. A saved battle is kept only when the match is in planning, in the battle's turn, and every parent unit still exists. Otherwise the battle, its cargo links and its stash are cleared.</para>
    /// <para>When to use: When a saved match is loaded.</para>
    /// <para>Expected outcome: The same state, or the state with no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The loaded state.</param>
    public static MatchState RestoreIfConsistent(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Battle is not { } battle)
        {
            return state;
        }

        HashSet<UnitId> present = [.. state.Units.Select(unit => unit.Id)];
        bool consistent = state.Phase == MatchPhase.Planning && state.TurnNumber == battle.StrategicTurn && battle.SubUnits.All(unit => present.Contains(unit.Id.Parent));
        return consistent ? state : state with { Battle = null, TransportBaseline = null, CallbackStash = null };
    }

    /// <summary>Closes the battle of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>endTacticalBattleSession</c> and its two bailout forms: the transport links come back, the weakened parents may be removed, and the battle is cleared.</para>
    /// <para>When to use: When a battle ends, whichever way.</para>
    /// <para>Expected outcome: The state with no battle and the parents the battle destroyed, those of its beats and of the exit.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="mode">How the battle is closed.</param>
    public static BattleEnd End(GameMap map, MatchState state, BattleEndMode mode)
    {
        ArgumentNullException.ThrowIfNull(map);
        return BattleEnd.Close(state, mode);
    }
}
