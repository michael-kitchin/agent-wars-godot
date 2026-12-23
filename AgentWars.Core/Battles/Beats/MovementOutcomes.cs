using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Why a march order of a battle cannot be carried out.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMovementBlockReason</c>. The non-human and non-opponent reasons are one here, because the side's kind and not its name decides the path.</para>
/// <para>When to use: Read from <see cref="MovementOutcome"/>.</para>
/// <para>Expected outcome: Set for a refused order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MovementBlock
{
    /// <summary>The battle has no sub-unit with that id.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>unknown_unit</c>.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    UnknownUnit,

    /// <summary>The unit belongs to another side.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>non_human</c> for a human side and <c>non_opponent</c> for any other.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotOwned,

    /// <summary>The goal is outside the battle's cells.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>outside_footprint</c>.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OutsideFootprint,

    /// <summary>The goal is out of reach this beat, or no step of the path makes progress.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>out_of_range</c>.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OutOfRange,

    /// <summary>Air units do not march.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>air_no_march</c>.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirNoMarch,

    /// <summary>Missiles do not march.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>missile_no_march</c>.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MissileNoMarch,

    /// <summary>A human's land unit aboard a carrier cannot march on its own.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>embarked_cargo</c>. An AI's cargo debarks and marches instead.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    EmbarkedCargo,

    /// <summary>The goal is fortified by another side.</summary>
    /// <remarks>
    /// <para>Purpose: Printed as <c>fortified_cell</c>.</para>
    /// <para>When to use: Read from an outcome.</para>
    /// <para>Expected outcome: The order is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    FortifiedCell,
}

/// <summary>The result of checking one march order of a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalMovementOrderOutcome</c>.</para>
/// <para>When to use: Returned by <see cref="MovementOutcomes"/>.</para>
/// <para>Expected outcome: Either the cell where the unit ends the beat, or the reason for the refusal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Block">The reason for a refusal, or null when the order is carried out.</param>
/// <param name="Applied">The cell the unit stops on this beat.</param>
/// <param name="PlannerReason">The planner's failure text, <c>no_progress</c> or null, for an out-of-range refusal.</param>
public sealed record MovementOutcome(MovementBlock? Block, HexCell Applied, string? PlannerReason = null)
{
    /// <summary>Gets a value saying whether the order is carried out.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the outcome as the reference's <c>ok</c> field.</para>
    /// <para>When to use: When a caller branches on the answer.</para>
    /// <para>Expected outcome: True when there is no block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Ok => Block is null;

    /// <summary>Gives the reference's text of a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the golden comparison and the logs use the reference's words.</para>
    /// <para>When to use: When an outcome is compared or logged.</para>
    /// <para>Expected outcome: The snake case reason, or null for an order carried out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="humanSide">Whether the side that gave the order is a human.</param>
    public string? Code(bool humanSide) => Block switch
    {
        null => null,
        MovementBlock.UnknownUnit => "unknown_unit",
        MovementBlock.NotOwned => humanSide ? "non_human" : "non_opponent",
        MovementBlock.OutsideFootprint => "outside_footprint",
        MovementBlock.OutOfRange => "out_of_range",
        MovementBlock.AirNoMarch => "air_no_march",
        MovementBlock.MissileNoMarch => "missile_no_march",
        MovementBlock.EmbarkedCargo => "embarked_cargo",
        _ => "fortified_cell",
    };
}

/// <summary>The checks of a march order, in the reference's order.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalComputeMovementOrderOutcomeForPlayer</c> in <c>tacticalSnapshotGuards.ts</c>, with the best effort step toward a goal that has no path. A human's and an AI's order take different paths, chosen by the side's kind, in one place only: a human's land unit aboard a carrier may not march, while an AI's debarks and marches.</para>
/// <para>When to use: When a march is checked before play, previewed, or played.</para>
/// <para>Expected outcome: Pure functions of the battle and the cache.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MovementOutcomes
{
    /// <summary>Checks one march order of a side.</summary>
    /// <remarks>
    /// <para>Purpose: Applies, in order: unknown unit, other side's unit, goal outside the battle, fortified goal, cargo or missile or air, the planner, the best effort step, and the no-progress rule.</para>
    /// <para>When to use: For every march order of every side.</para>
    /// <para>Expected outcome: The outcome, with the cell where the unit stops this beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="side">The side that gave the order.</param>
    /// <param name="order">The order.</param>
    public static MovementOutcome ForSide(BattleContext context, MarchPlanCache cache, Owner side, BeatMove order)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(cache);
        Battle battle = context.Battle;
        if (context.Find(order.Unit) is not { } unit)
        {
            return Refused(MovementBlock.UnknownUnit, order);
        }

        if (unit.Owner != side)
        {
            return Refused(MovementBlock.NotOwned, order, unit.Cell);
        }

        if (!context.Cells.Contains(order.To))
        {
            return Refused(MovementBlock.OutsideFootprint, order, unit.Cell);
        }

        if (MarchSet.BlockedByFortification(battle, order.To, side))
        {
            return Refused(MovementBlock.FortifiedCell, order, unit.Cell);
        }

        MarchSet set = MarchSet.ForMover(battle, context.Cells, side, unit.Cell);
        bool landAboard = EnterCosts.IsLand(unit.Type) && unit.EmbarkedOn is not null && order.To != unit.Cell;
        SubUnit mover = unit;
        if (context.State.IsHuman(side))
        {
            if (landAboard)
            {
                return Refused(MovementBlock.EmbarkedCargo, order, unit.Cell);
            }
        }
        else if (landAboard)
        {
            mover = unit with { EmbarkedOn = null };
        }

        if (unit.Type == UnitType.Missile)
        {
            return Refused(MovementBlock.MissileNoMarch, order, unit.Cell);
        }

        UnitType moveType = EnterCosts.MovesAs(mover);
        if (moveType == UnitType.Air)
        {
            return Refused(MovementBlock.AirNoMarch, order, unit.Cell);
        }

        MarchQuery query = QueryOf(context, mover, moveType, set, order.To);
        MarchPlan plan = cache.Plan(battle, context.Terrain, query);
        if (!plan.Reachable)
        {
            MarchPlan? effort = plan.Failure == MarchFailure.NoPath ? BestEffort(battle, context.Terrain, cache, query) : null;
            if (effort is null)
            {
                GameLog.Debug("A march of {0} to {1} is out of range", order.Unit, order.To);
                return new MovementOutcome(MovementBlock.OutOfRange, unit.Cell, PlannerText(plan.Failure));
            }

            plan = effort;
        }

        if (plan.StopCell == unit.Cell && order.To != unit.Cell)
        {
            GameLog.Debug("A march of {0} to {1} makes no progress", order.Unit, order.To);
            return new MovementOutcome(MovementBlock.OutOfRange, unit.Cell, "no_progress");
        }

        return new MovementOutcome(null, plan.StopCell);
    }

    /// <summary>Builds the march query of a mover for one beat.</summary>
    /// <remarks>
    /// <para>Purpose: The budget, weather and terrain bonus of a march, shared by the check of an order and the planning of its first stop.</para>
    /// <para>When to use: After the order passed the checks of <see cref="ForSide"/>.</para>
    /// <para>Expected outcome: A query whose budget is never negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="mover">The sub-unit as it moves.</param>
    /// <param name="moveType">The unit type it moves as.</param>
    /// <param name="set">The cells it may enter.</param>
    /// <param name="to">The destination.</param>
    internal static MarchQuery QueryOf(BattleContext context, SubUnit mover, UnitType moveType, MarchSet set, HexCell to)
    {
        MoverFacts facts = context.FactsOf(mover);
        int budget = MarchBudgets.Effective(context.Battle, context.Terrain, mover, context.Battle.SubUnits, moveType, facts.Tags);
        TacticalMovementCategory? bonus = MarchBudgets.TerrainBonusCategory(context.Battle, mover, moveType, facts.Birth);
        return new MarchQuery { From = mover.Cell, To = to, MoveType = moveType, Budget = Math.Max(0, budget), Set = set, Weather = MarchWeather.Of(context.Battle, facts.Tags), Bonus = bonus };
    }

    /// <summary>Checks one march order of the side opposing the battle's lead.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalComputeMovementOrderOutcome</c>: the order of the battle's opposing party, refused when that party is Neutral.</para>
    /// <para>When to use: For the orders of the opposing party in a battle with a human.</para>
    /// <para>Expected outcome: The outcome of <see cref="ForSide"/> for that party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="order">The order.</param>
    public static MovementOutcome ForOpposing(BattleContext context, MarchPlanCache cache, BeatMove order)
    {
        ArgumentNullException.ThrowIfNull(context);
        Owner party = context.Battle.Parties.Opposing;
        return party == Owner.Neutral ? Refused(MovementBlock.NotOwned, order) : ForSide(context, cache, party, order);
    }

    /// <summary>Finds the neighbor step that brings a land unit closest to a goal it has no path to.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalLandMarchBestEffortPlanTowardOrderedHex</c>: when the goal cannot be reached at all, a land unit steps to the reachable neighbor in the battle that leaves it nearest to the goal, with the cheapest path breaking ties. A neighbor that does not get closer is never used.</para>
    /// <para>When to use: When the planner finds no path to a goal that lies farther than one cell away.</para>
    /// <para>Expected outcome: The plan to that neighbor, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cache">The battle's memory of march plans.</param>
    /// <param name="query">The march that has no path.</param>
    public static MarchPlan? BestEffort(Battle battle, TacticalTerrain terrain, MarchPlanCache cache, MarchQuery query)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(query);
        if (query.Budget < 1 || !EnterCosts.IsLand(query.MoveType) || HexRange.Distance(query.From, query.To) is not { } before || before <= 1)
        {
            return null;
        }

        MarchPlan? best = null;
        double bestRank = double.PositiveInfinity;
        foreach (HexCell near in RoadRailLinks.Neighbors(query.From).Where(query.Set.Contains))
        {
            MarchPlan plan = cache.Plan(battle, terrain, query with { To = near, Budget = Math.Max(0, query.Budget) });
            if (!plan.Reachable || plan.StopCell == query.From || HexRange.Distance(plan.StopCell, query.To) is not { } after || after >= before)
            {
                continue;
            }

            double cost = double.IsFinite(plan.TotalCost) ? plan.TotalCost : double.PositiveInfinity;
            double rank = (after * 1e9) + cost;
            if (rank < bestRank)
            {
                bestRank = rank;
                best = plan;
            }
        }

        return best;
    }

    /// <summary>Gives the outcome of a refused order.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every refusal on one line.</para>
    /// <para>When to use: By <see cref="ForSide"/> only.</para>
    /// <para>Expected outcome: An outcome that stops on the unit's cell, or on the goal when the unit is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The reason.</param>
    /// <param name="order">The order.</param>
    /// <param name="stop">The cell the unit stays on, or null to use the order's goal.</param>
    private static MovementOutcome Refused(MovementBlock block, BeatMove order, HexCell? stop = null) => new(block, stop ?? order.To);

    /// <summary>Gives the reference's text for a planner failure.</summary>
    /// <remarks>
    /// <para>Purpose: Names the planner's reason in an out-of-range outcome.</para>
    /// <para>When to use: By <see cref="ForSide"/> only.</para>
    /// <para>Expected outcome: The snake case failure, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="failure">The planner's failure.</param>
    private static string? PlannerText(MarchFailure? failure) => failure switch
    {
        null => null,
        MarchFailure.SameCell => "same_cell",
        MarchFailure.OutsideFootprint => "outside_footprint",
        MarchFailure.NoPath => "no_path",
        _ => "air_no_march",
    };
}
