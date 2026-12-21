using AgentWars.Core.CommanderTools;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Consultations;

/// <summary>Opens a seat's turn for a model-led commander.</summary>
/// <remarks>
/// <para>Purpose: Decides whether the seat is consulted at all, and when it is, prepares its state and makes the workspace. The decision comes first because it changes the seat's memory whether or not a consultation follows, and the workspace takes the state after that.</para>
/// <para>When to use: At the start of each turn, for each model-led seat that is still in the match.</para>
/// <para>Expected outcome: An opening that holds the decision, the workspace of a consulted seat, and the seat's part of the evaluated state for one that is not.</para>
/// <para>Exceptions: An argument null exception when an argument is missing.</para>
/// </remarks>
public static class ConsultOpening
{
    /// <summary>Opens the seat's turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs <see cref="Evaluate"/> and then <see cref="Begin"/> on the state it gave, for a caller that has no talk between the two.</para>
    /// <para>When to use: Once for each seat and each turn, when nothing happens between the decision and the workspace.</para>
    /// <para>Expected outcome: A workspace when the seat is consulted, and null with the evaluation's planning when it is not.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="state">The live state at the start of the turn.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="facts">What the last turn left behind, or null on the first turn.</param>
    /// <param name="mode">Whether events or every turn call for a consultation.</param>
    /// <param name="settings">Which tool groups are on.</param>
    public static ConsultOpened Open(GameMap map, MatchState state, SeatId seat, TurnFacts? facts, ConsultMode mode, ConsultSettings settings)
    {
        ConsultDecision decision = Evaluate(map, state, seat, facts, mode, settings);
        return Begin(map, decision.State, seat, decision, settings);
    }

    /// <summary>Decides whether the seat is consulted by its policy.</summary>
    /// <remarks>
    /// <para>Purpose: Runs <see cref="ConsultEvents.Evaluate"/>. The decision changes the seat's memory whether or not a consultation follows, so the host stores its state before the round of talks.</para>
    /// <para>When to use: At the start of a turn, before the talks, once for each model-led seat.</para>
    /// <para>Expected outcome: The decision, with the state that holds the seat's changed memory.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="state">The live state at the start of the turn.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="facts">What the last turn left behind, or null on the first turn.</param>
    /// <param name="mode">Whether events or every turn call for a consultation.</param>
    /// <param name="settings">Which tool groups are on.</param>
    public static ConsultDecision Evaluate(GameMap map, MatchState state, SeatId seat, TurnFacts? facts, ConsultMode mode, ConsultSettings settings)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(settings);
        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, facts, mode, OrdersEnabled(settings));
        GameLog.Info("{0} on turn {1}: consulted {2}, {3} events, {4} subscriptions", seat, state.TurnNumber, decision.Consult, decision.Overrides.Length, decision.Subscriptions.Length);
        return decision;
    }

    /// <summary>Prepares the seat's workspace from the live state.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose policy said no is still consulted when a message is unread, as in the reference. With messages off its prompt would not show the message, so nothing is consulted for it. Preparing the workspace updates the seat's campaign, which spares pact partners, so it must come after the talks.</para>
    /// <para>When to use: After the talks, once for each model-led seat, with the live state that already holds the evaluation and the talks.</para>
    /// <para>Expected outcome: A workspace when the policy or an unread message calls for a consultation, and null with the seat's own planning when not.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="state">The live state, which holds the evaluation and what the talks stored.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="decision">What <see cref="Evaluate"/> decided.</param>
    /// <param name="settings">Which tool groups are on.</param>
    public static ConsultOpened Begin(GameMap map, MatchState state, SeatId seat, ConsultDecision decision, ConsultSettings settings)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(decision);
        ArgumentNullException.ThrowIfNull(settings);
        bool unread = !decision.Consult && settings.Messages && UnreadPromptMessages(state, seat) > 0;
        if (unread)
        {
            GameLog.Info("{0} on turn {1}: consulted because a message is unread", seat, state.TurnNumber);
        }

        if (!decision.Consult && !unread)
        {
            return new ConsultOpened(decision, null, SeatPlanning.Of(state, state, seat));
        }

        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, OrdersEnabled(settings)), seat, withBattleView: false);
        return new ConsultOpened(unread ? decision with { Consult = true } : decision, workspace, SeatPlanning.Take(workspace));
    }

    /// <summary>Counts the messages that the seat's prompt shows as new.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>countUnreadPromptMessages</c> of the reference.</para>
    /// <para>When to use: By <see cref="Begin"/>, and by the host to tell whether a message reached a seat.</para>
    /// <para>Expected outcome: Zero when nobody can exchange messages, and otherwise the lines of the seat's threads that are new.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static int UnreadPromptMessages(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        return DiplomacyGates.Mode(state, true) == SideMessageMode.Off ? 0 : TalkSides.Threads(state, seat, true).Sum(thread => thread.Lines.IsDefaultOrEmpty ? 0 : thread.Lines.Count(line => line.IsNew));
    }

    /// <summary>Tells whether the order tools are on.</summary>
    /// <remarks>
    /// <para>Purpose: The campaign and operations only run for a seat that can give standing orders.</para>
    /// <para>When to use: Before the events are evaluated.</para>
    /// <para>Expected outcome: True with the default settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The consultation's settings.</param>
    private static bool OrdersEnabled(ConsultSettings settings) =>
        ToolGroups.FlagsFor(ToolGroups.ForConsult(settings.EnabledGroups is { } groups ? ToolGroups.NamesForGroups(groups) : null, settings.UsePrecomputation)).OrdersEnabled;
}
