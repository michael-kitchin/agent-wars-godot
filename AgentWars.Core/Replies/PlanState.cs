using AgentWars.Core.Consultations;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>The match as a commander's plan sees it: the units of the start of the consultation and everything else as it stands.</summary>
/// <remarks>
/// <para>Purpose: In the reference a reply's routes, sweeps and checks read units from the snapshot taken when the consultation began, while the tables its tools and rows wrote are read live. A unit that a row dismissed or put ashore still stands where and as it did, for the rest of the reply.</para>
/// <para>When to use: Before any planning step that looks at units: a march route, the standing orders' own moves, the sweeps for attacks and ferries.</para>
/// <para>Expected outcome: A state whose units are the start's. Only the standing orders it came back with are kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlanState
{
    /// <summary>Gets the state a plan reads.</summary>
    /// <remarks>
    /// <para>Purpose: Swaps the units for the start's.</para>
    /// <para>When to use: Before a planning step.</para>
    /// <para>Expected outcome: A new state. The workspace is not changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static MatchState Of(ConsultWorkspace workspace) => Over(workspace.State, workspace);

    /// <summary>Gets a state with the start's units over a given state.</summary>
    /// <remarks>
    /// <para>Purpose: A step that already holds a state of its own gets the same view.</para>
    /// <para>When to use: Inside <see cref="ConsultWorkspace.TryApply"/>, where the state is passed in.</para>
    /// <para>Expected outcome: A new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The live state.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static MatchState Over(MatchState state, ConsultWorkspace workspace) => state with { Units = workspace.View.State.Units };

    /// <summary>Keeps the standing orders a planning step returned, and nothing else.</summary>
    /// <remarks>
    /// <para>Purpose: The units of a plan state are stale, so only the orders its step wrote go back.</para>
    /// <para>When to use: After a step that changed standing orders on a plan state.</para>
    /// <para>Expected outcome: True when the workspace took the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="planned">The state the step returned.</param>
    public static bool KeepOrders(ConsultWorkspace workspace, MatchState planned) =>
        workspace.TryApply(state => state with { StandingOrders = planned.StandingOrders });
}
