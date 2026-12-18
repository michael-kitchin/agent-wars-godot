using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Builds states with an open battle for the tests of a handover.</summary>
/// <remarks>
/// <para>Purpose: Gives each case a match on the Caribbean map whose seats have the kinds the case needs and whose units fight on one hex.</para>
/// <para>When to use: By the handover tests.</para>
/// <para>Expected outcome: A real battle started by <see cref="BattleSession.Start"/>, so its stash and shape are the real ones.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HandoverWorld
{
    /// <summary>A callback that an AI commander asked for, which a handover must clear or keep.</summary>
    private static readonly CallbackSubscription Callback = new("unit_destroyed", "{}", 1);

    /// <summary>Makes a match with no battle yet.</summary>
    /// <remarks>
    /// <para>Purpose: The state before a battle, so a case can hand a seat over first.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: Every seat has one callback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kinds of the seats, in order.</param>
    public static (GameMap Map, MatchState State) Match(params SeatKind[] kinds)
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, kinds);
        return (map, state with { Seats = [.. state.Seats.Select(seat => seat with { Memory = seat.Memory with { Callbacks = [Callback] } })] });
    }

    /// <summary>Starts the battle of two seats on the first seat's first home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a real battle of the seats' present kinds.</para>
    /// <para>When to use: By the cases, after any handover that comes before the battle.</para>
    /// <para>Expected outcome: A state with an open battle.</para>
    /// <para>Exceptions: Fails the case when the battle cannot start.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    public static MatchState Fight(GameMap map, MatchState state)
    {
        var hex = state.Seats[0].Home.Hexes[0];
        MatchState contested = state with { Units = [.. state.Units.Select(unit => unit with { Cell = hex })] };
        return BattleSession.Start(map, contested, hex, new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle could not start.");
    }

    /// <summary>Gives the open battle other parties.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the battle against Neutral, which cannot start, so that its handover can be tested.</para>
    /// <para>When to use: By the cases of a battle against Neutral.</para>
    /// <para>Expected outcome: The same battle with the given parties, no quiet streak for a battle with a person, and the stash of those parties' AI seats, as a started battle would have it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with a battle.</param>
    /// <param name="parties">The new parties.</param>
    public static MatchState Against(MatchState state, BattleParties parties)
    {
        MatchState set = state with { Battle = state.Battle! with { Parties = parties, QuietBeatStreak = parties.Shape == BattleShape.TwoParty ? 0 : null }, CallbackStash = CallbackStash.None };
        SeatId[] ai = [.. new[] { parties.Lead, parties.Opposing }.Select(owner => owner.Seat).OfType<SeatId>().Where(seat => set.Seats.Any(row => row.Id == seat && row.Kind == SeatKind.Ai))];
        CallbackStash stash = new([.. ai.Select(seat => new SeatCallbacks(seat, set.Seats.First(row => row.Id == seat).Memory.Callbacks))]);
        return ai.Aggregate(set, (current, seat) => current.WithSeat(seat, row => row with { Memory = row.Memory with { Callbacks = [] } })) with { CallbackStash = stash };
    }
}
