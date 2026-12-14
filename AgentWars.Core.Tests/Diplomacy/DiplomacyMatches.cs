using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Builds small matches for the tests of messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Gives each test a match with the seat kinds it needs, without repeating the setup.</para>
/// <para>When to use: Call <see cref="Match"/> with the seat kinds.</para>
/// <para>Expected outcome: A match on western Europe with the default options.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class DiplomacyMatches
{
    /// <summary>Starts a match.</summary>
    /// <remarks>
    /// <para>Purpose: Most diplomacy rules read only the seats and the options.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A state with one seat for each kind, in order, and fog of war off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The seat kinds, from two to four.</param>
    public static MatchState Match(params SeatKind[] kinds) =>
        StoredStates.Start("western_europe", StoredStates.Settings(false), 4242, [.. kinds.Select(kind => new SeatRequest(kind))]);

    /// <summary>Returns a state with its options replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests that change one option.</para>
    /// <para>When to use: When a test needs other options.</para>
    /// <para>Expected outcome: A copy of the state with the diplomacy settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="settings">The new settings.</param>
    public static MatchState With(MatchState state, DiplomacySettings settings) => state with { Settings = state.Settings with { Diplomacy = settings } };

    /// <summary>Returns a state in which a seat is knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the seat with a knockout on the current turn.</para>
    /// <para>When to use: When a test needs a seat that is out.</para>
    /// <para>Expected outcome: A copy of the state in which the seat is not active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static MatchState KnockOut(MatchState state, SeatId seat) =>
        state.WithSeat(seat, own => own with { Knockout = new SeatKnockout(state.TurnNumber, null, []) });
}
