using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Tools;

/// <summary>The result of one battle march estimate.</summary>
/// <remarks>
/// <para>Purpose: One shape for "how far, and how many beats" answers, so every battle tool reports reach the same way.</para>
/// <para>When to use: Returned by <see cref="BattleMarch.Estimate"/>.</para>
/// <para>Expected outcome: An unreachable result carries zero steps and zero beats, so callers check <c>Reachable</c> first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reachable">Whether a finite march path exists under battle terrain rules</param>
/// <param name="ReachableThisBeat">Whether the destination lies within this beat's movement budget</param>
/// <param name="PathStepCount">The number of cell-to-cell steps along the planned path</param>
/// <param name="EstimatedBeats">The beats needed to arrive, from total movement cost over the per-beat budget</param>
/// <param name="Budget">The movement points the mover has for this beat's march leg</param>
public sealed record MarchEstimate(bool Reachable, bool ReachableThisBeat, int PathStepCount, int EstimatedBeats, int Budget);

/// <summary>Estimates marches for the battle tools.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalMarchEstimate.ts</c>. It uses the planner, the budget rule and the memory of a Ready march, so a tool never disagrees with what a move order would do.</para>
/// <para>When to use: By the battle forms of plan_route, check_distance and assess_unit.</para>
/// <para>Expected outcome: Pure functions of the battle and the cache.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleMarch
{
    /// <summary>Gives the beats a march needs from its cost and the beat's budget.</summary>
    /// <remarks>
    /// <para>Purpose: Shared beats arithmetic for battle routes, distances and assessments.</para>
    /// <para>When to use: After a reachable plan.</para>
    /// <para>Expected outcome: Zero when the path has one cell, otherwise at least one. The step count when the budget or cost is not usable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="totalCost">The march's total cost</param>
    /// <param name="budget">The beat's budget</param>
    /// <param name="pathLength">The number of cells on the path</param>
    public static int TurnsRequired(double totalCost, int budget, int pathLength)
    {
        GameLog.Trace("Counting the beats of a march of {0} cells", pathLength);
        if (pathLength <= 1)
        {
            return 0;
        }

        if (budget <= 0 || !double.IsFinite(totalCost))
        {
            return pathLength - 1;
        }

        return Math.Max(1, (int)Math.Ceiling(totalCost / budget));
    }

    /// <summary>Plans one battle march and summarizes its reach.</summary>
    /// <remarks>
    /// <para>Purpose: The single entry point for "can this mover get there, and how soon" inside a battle. Pass a set only to restrict the cells the march may use, such as an enemy-avoiding route.</para>
    /// <para>When to use: By the battle tools that report distance or beats.</para>
    /// <para>Expected outcome: An estimate. Air and missiles never march, so they are unreachable.</para>
    /// <para>Exceptions: None. Planner failures are unreachable results.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="mover">The sub-unit that marches</param>
    /// <param name="to">The destination</param>
    /// <param name="set">The cells the march may use, or null for the mover's own set</param>
    public static MarchEstimate Estimate(BattleView view, SubUnit mover, HexCell to, MarchSet? set = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(mover);
        GameLog.Trace("Estimating the march of {0} in battle {1}", mover.Id, view.Battle.Id);
        BattleContext context = view.Context;
        if (mover.Type is UnitType.Air or UnitType.Missile)
        {
            return new MarchEstimate(false, false, 0, 0, 0);
        }

        int budget = Math.Max(0, MarchBudgets.Effective(context.Battle, context.Terrain, mover, context.Battle.SubUnits, mover.Type, context.FactsOf(mover).Tags));
        if (mover.Cell == to)
        {
            return new MarchEstimate(true, true, 0, 0, budget);
        }

        MarchQuery query = MovementOutcomes.QueryOf(context, mover, mover.Type, set ?? MarchSet.ForMover(context.Battle, context.Cells, mover.Owner, mover.Cell), to);
        MarchPlan plan = view.Cache.Plan(context.Battle, context.Terrain, query);
        if (!plan.Reachable || plan.Path is not { } path)
        {
            return new MarchEstimate(false, false, 0, 0, budget);
        }

        return new MarchEstimate(true, plan.ReachableThisTurn, Math.Max(0, path.Length - 1), TurnsRequired(plan.TotalCost, budget, path.Length), budget);
    }
}
