using AgentWars.Core.CommanderTools;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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
    /// <para>Purpose: Runs <see cref="ConsultEvents.Evaluate"/> and, when a consultation follows, <see cref="ConsultPreparation.Prepare"/> and a new workspace.</para>
    /// <para>When to use: Once for each seat and each turn.</para>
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
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(settings);
        bool orders = OrdersEnabled(settings);
        ConsultDecision decision = ConsultEvents.Evaluate(map, state, seat, facts, mode, orders);
        GameLog.Info("{0} on turn {1}: consulted {2}, {3} events, {4} subscriptions", seat, state.TurnNumber, decision.Consult, decision.Overrides.Length, decision.Subscriptions.Length);
        if (!decision.Consult)
        {
            return new ConsultOpened(decision, null, SeatPlanning.Of(decision.State, decision.State, seat));
        }

        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, decision.State, seat, orders), seat);
        return new ConsultOpened(decision, workspace, SeatPlanning.Take(workspace));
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
