using System.Text.RegularExpressions;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Turns a model's move that is too long for one turn into a march.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>convertOverBudgetExplicitMoveToMarch</c>. A model that names a far destination gets a march order that walks there, and its first step this turn.</para>
/// <para>When to use: By <see cref="ReplyOrders"/>, for a model's move that the move check refused for its length.</para>
/// <para>Expected outcome: The first step and a march order in the workspace, or nothing when the unit cannot march there.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ExplicitMoveMarch
{
    /// <summary>Tells whether a refusal is the one for a move longer than the unit's pace.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the reference's wording, which is the only link between the refusal and the conversion.</para>
    /// <para>When to use: On each refused move.</para>
    /// <para>Expected outcome: True for "can move at most N hex(es)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The refusal.</param>
    public static bool IsOverBudget(string reason) => OverBudget().IsMatch(reason);

    /// <summary>Tries the conversion.</summary>
    /// <remarks>
    /// <para>Purpose: The route must take two turns or more, and the first step must pass the move check.</para>
    /// <para>When to use: Once for each refused move of a model, with orders on.</para>
    /// <para>Expected outcome: The first step, or null when the move is not converted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="unitText">The unit as written.</param>
    /// <param name="to">The destination.</param>
    /// <param name="reason">Why the move was refused.</param>
    public static HexCell? TryConvert(ConsultWorkspace workspace, string unitText, HexCell to, string reason)
    {
        if (!IsOverBudget(reason))
        {
            return null;
        }

        MatchState state = PlanState.Of(workspace);
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), unitText, StringComparison.Ordinal));
        if (unit is null || unit.Owner != Owner.Of(workspace.Seat) || unit.Type is UnitType.Air or UnitType.Missile)
        {
            return null;
        }

        RouteResult planned = new OrderRoutes(workspace.Map, state, unit.Owner).Plan(unit, to, true);
        if (planned.Route is not { Turns: >= 2 } route || route.TurnEnds.IsEmpty)
        {
            return null;
        }

        HexCell first = route.NextMove;
        if (AiOrderChecks.Move(workspace.Map, workspace.View.State, workspace.Seat, unitText, first) is not null)
        {
            return null;
        }

        StateChange march = StandingOrderAssignment.Assign(workspace.Map, state, unit.Owner, new StandingOrderRequest(unit.Id, StandingOrderType.March) { Target = to });
        if (march.State is not { } assigned)
        {
            return null;
        }

        PlanState.KeepOrders(workspace, assigned);
        return first;
    }

    /// <summary>Matches the reason a move is too long for one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Detects the reference's <c>can move at most N hex(es)</c> refusal, so a model's over-budget move can be turned into a march.</para>
    /// <para>When to use: By <see cref="IsOverBudget"/>, on the refusal text of a move row.</para>
    /// <para>Expected outcome: A regular expression that matches that wording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"can move at most \d+ hex\(es\)", RegexOptions.CultureInvariant)]
    private static partial Regex OverBudget();
}
