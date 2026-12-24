using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>Why a land step costs what it does.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>LandInfantryArmorEnterAppliedReason</c>, which the order checks print.</para>
/// <para>When to use: Read from a <see cref="LandEnterStep"/>.</para>
/// <para>Expected outcome: One reason for each step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LandEnterReason
{
    /// <summary>The destination is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble costs 2, or the plains price on a line, or blocks.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: Printed as <c>rubble</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Rubble,

    /// <summary>The destination is urban and no line leads onto it.</summary>
    /// <remarks>
    /// <para>Purpose: An urban cell costs 1.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: Printed as <c>urban</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Urban,

    /// <summary>A line leads onto open ground.</summary>
    /// <remarks>
    /// <para>Purpose: A step along a road or railway.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: Printed as <c>transport_plains</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TransportPlains,

    /// <summary>A line leads onto ground the unit could not enter alone.</summary>
    /// <remarks>
    /// <para>Purpose: A step along a road or railway through mountains or wetlands.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: Printed as <c>transport_blocking</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TransportBlocking,

    /// <summary>The raw terrain price applies.</summary>
    /// <remarks>
    /// <para>Purpose: A step with no line, no urban cell and no rubble.</para>
    /// <para>When to use: Read from a step.</para>
    /// <para>Expected outcome: Printed as <c>base</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Base,
}

/// <summary>One classified land step.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>LandInfantryArmorEnterStepClassification</c>.</para>
/// <para>When to use: By the step cost and the legality summaries.</para>
/// <para>Expected outcome: The price with the facts that led to it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LandEnterStep
{
    /// <summary>The price of the land step in movement points.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the step fits in a march's budget, and is the cost that the land searches add up.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/>; read by <see cref="LandMarchCosts.Cost"/> and the land march searches.</para>
    /// <para>Expected outcome: A positive number of movement points, below 1 on a road or railway; positive infinity when the unit cannot make the step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AppliedCost { get; init; }

    /// <summary>Why the land step costs what it does.</summary>
    /// <remarks>
    /// <para>Purpose: Names the rule that set the price, which the legality summary of a refused march prints.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/>; read by <see cref="LandMarchPlan.SummarizeLegality"/> through <see cref="LandMarchPlan.ReasonName"/>.</para>
    /// <para>Expected outcome: Rubble, urban, a line onto open or blocking ground, or the raw terrain price.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LandEnterReason Reason { get; init; }

    /// <summary>The movement category of the cell the step enters.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the ground that the raw price came from, which the legality summary prints beside the reason.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/> from the battle's terrain; read by <see cref="LandMarchPlan.SummarizeLegality"/>.</para>
    /// <para>Expected outcome: The destination's category, such as forests or coastal, whatever rule set the price.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TacticalMovementCategory Category { get; init; }

    /// <summary>The raw terrain price of the destination for the moving unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the price the unit would pay without rubble, urban or line rules, for the detail of a refused march.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/>; read by <see cref="LandMarchPlan.LegalityDetail"/> callers and tests.</para>
    /// <para>Expected outcome: Movement points; positive infinity when the unit cannot enter that ground at all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double BaseCost { get; init; }

    /// <summary>Whether a road or railway joins the two cells of the step and the step is allowed along it.</summary>
    /// <remarks>
    /// <para>Purpose: Records whether the step follows a line from cell to cell, for the detail of a refused march.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/>; read by <see cref="LandMarchPlan.LegalityDetail"/> callers and tests.</para>
    /// <para>Expected outcome: True when the battle has lines and the pair of cells is linked with no rubble in the way; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool TransportEdgeActive { get; init; }

    /// <summary>Whether the step enters an intact line cell.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the line price and multiplier apply in place of the raw or weather price.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/> from <see cref="LandMarchCosts.IntactLine"/>; read by <see cref="LandMarchPlan.LegalityDetail"/> callers and tests.</para>
    /// <para>Expected outcome: True when the destination is not rubble and holds a road or railway; always false on rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool TransportContinuityAllowed { get; init; }

    /// <summary>Whether the destination's ground blocks the unit without a line.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a step that only a line makes possible, which picks the blocking reason and its price.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/>; read by <see cref="LandMarchPlan.LegalityDetail"/> callers and tests.</para>
    /// <para>Expected outcome: True for ground such as mountains or wetlands that the unit cannot enter alone, and for rubble the unit cannot cross; false for urban cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool BlockingTerrain { get; init; }

    /// <summary>The road or railway multiplier that applies to the step.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how much a line stretched the march budget on this step, for the detail of a refused march.</para>
    /// <para>When to use: Set by <see cref="LandMarchCosts.Classify"/> from <see cref="LandMarchCosts.LineMultiplier"/>; read by <see cref="LandMarchPlan.LegalityDetail"/> callers and tests.</para>
    /// <para>Expected outcome: 3 on a railway, 2 on a road, and 1 for a step that does not follow an intact line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double BudgetMultiplier { get; init; }
}

/// <summary>A cell with the cell the march came from, the state of the land search.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>landStateKey</c>: the price of a step can depend on the cell before it.</para>
/// <para>When to use: As the key of the land march searches.</para>
/// <para>Expected outcome: A value that compares by both cells.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The cell.</param>
/// <param name="Previous">The cell before it, or null at the start.</param>
public readonly record struct LandState(HexCell Cell, HexCell? Previous);

/// <summary>The price of a land step, with the road and railway rules.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalLandMarchContinuity.ts</c> (price part): the step classification, the relaxation of blocked cells and the line multipliers.</para>
/// <para>When to use: By the march planner, the reachability search and the order checks.</para>
/// <para>Expected outcome: Pure functions of the terrain and weather.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LandMarchCosts
{
    /// <summary>Gives the multiplier of the line on a destination cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>destinationLineBudgetMultiplier</c>: 3 for a cell with a railway side, 2 for a road, 1 for none.</para>
    /// <para>When to use: By the step classification.</para>
    /// <para>Expected outcome: 1, 2 or 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="to">The destination.</param>
    /// <param name="terrain">The battle's terrain.</param>
    public static double LineMultiplier(HexCell to, TacticalTerrain terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        if (!terrain.Lines.TryGetValue(to, out TransportMasks? masks) || !RoadRailLinks.HasAny(masks, RoadRailLinks.Neighbors(to).Length))
        {
            return 1;
        }

        return masks.Rail.Contains(true) ? RoadRailLinks.RailMultiplier : RoadRailLinks.RoadMultiplier;
    }

    /// <summary>Tells whether a step into a cell is the leg of an intact line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>destinationIsIntactLineCell</c>.</para>
    /// <para>When to use: By the relaxation rule and the step classification.</para>
    /// <para>Expected outcome: True when the destination is not rubble and has a line multiplier above 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="to">The destination.</param>
    /// <param name="terrain">The battle's terrain.</param>
    public static bool IntactLine(HexCell to, TacticalTerrain terrain) =>
        !terrain.Flags.Rubble.Contains(to) && LineMultiplier(to, terrain) > 1;

    /// <summary>Tells whether a march may pass through a blocked cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>blockedHexLandTransitAllowsRelaxation</c>. A land unit may not cross ground it could not stand on unless the step leaves along an intact line, or the cell is the start or the goal.</para>
    /// <para>When to use: Before each step of a land march search.</para>
    /// <para>Expected outcome: True for a unit that is not infantry or armor, at the start, and when either cell is open to the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type that moves.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="state">The cell the march is in and the cell before it.</param>
    /// <param name="next">The cell the march would enter.</param>
    /// <param name="ends">The march's start and goal.</param>
    public static bool Relaxes(UnitType type, TacticalTerrain terrain, LandState state, HexCell next, MarchEnds ends)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        if (!EnterCosts.IsLand(type) || state.Previous is null || state.Cell == ends.Start || state.Cell == ends.Goal)
        {
            return true;
        }

        if (!EnterCosts.BlocksWithoutTransport(type, terrain, state.Cell) || !EnterCosts.BlocksWithoutTransport(type, terrain, next))
        {
            return true;
        }

        return terrain.HasLines && IntactLine(next, terrain);
    }

    /// <summary>Classifies one land step.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>classifyLandInfantryArmorEnterStep</c>: rubble, urban and line steps override the raw price, and open ground may cost more in snow or rain.</para>
    /// <para>When to use: By <see cref="Cost"/> and by the legality summaries.</para>
    /// <para>Expected outcome: The price and the facts behind it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type that moves.</param>
    /// <param name="from">The cell the step leaves.</param>
    /// <param name="to">The cell the step enters.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="weather">The weather that applies to the mover.</param>
    public static LandEnterStep Classify(UnitType type, HexCell from, HexCell to, TacticalTerrain terrain, MarchWeather weather)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(weather);
        TacticalMovementCategory category = terrain.CategoryAt(to);
        double baseCost = EnterCosts.Of(type, category);
        bool rubble = terrain.Flags.Rubble.Contains(to);
        bool urban = terrain.Flags.Urban.Contains(to);
        bool blocking = !rubble && !urban && EnterCosts.BlocksWithoutTransport(type, terrain, to);
        bool edgeActive = terrain.HasLines && RoadRailLinks.PairAllowsStep(from, to, terrain.Lines, terrain.Flags.Rubble);
        bool continuity = terrain.HasLines && IntactLine(to, terrain);
        if (rubble)
        {
            bool rubbleBlocks = !double.IsFinite(baseCost);
            double cost = rubbleBlocks ? double.PositiveInfinity : terrain.HasLines && LineMultiplier(to, terrain) > 1 ? EnterCosts.Of(type, TacticalMovementCategory.Plains) : 2;
            return new LandEnterStep { AppliedCost = cost, Reason = LandEnterReason.Rubble, Category = category, BaseCost = baseCost, TransportEdgeActive = edgeActive, TransportContinuityAllowed = false, BlockingTerrain = rubbleBlocks, BudgetMultiplier = 1 };
        }

        if (urban && !continuity)
        {
            return new LandEnterStep { AppliedCost = 1, Reason = LandEnterReason.Urban, Category = category, BaseCost = baseCost, TransportEdgeActive = edgeActive, TransportContinuityAllowed = continuity, BlockingTerrain = false, BudgetMultiplier = 1 };
        }

        double multiplier = terrain.HasLines ? LineMultiplier(to, terrain) : 1;
        double applied = continuity
            ? LineStepPoints(type, to, blocking, terrain, (category, urban))
            : weather.OpenGroundCost(type, category, baseCost);
        LandEnterReason reason = !continuity ? LandEnterReason.Base : blocking ? LandEnterReason.TransportBlocking : LandEnterReason.TransportPlains;
        return new LandEnterStep { AppliedCost = applied, Reason = reason, Category = category, BaseCost = baseCost, TransportEdgeActive = edgeActive, TransportContinuityAllowed = continuity, BlockingTerrain = blocking, BudgetMultiplier = continuity && multiplier > 1 ? multiplier : 1 };
    }

    /// <summary>Gives the price of a land step.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>landInfantryArmorEnterCost</c>.</para>
    /// <para>When to use: In the searches, once for each step.</para>
    /// <para>Expected outcome: The applied cost of <see cref="Classify"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type that moves.</param>
    /// <param name="from">The cell the step leaves.</param>
    /// <param name="to">The cell the step enters.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="weather">The weather that applies to the mover.</param>
    public static double Cost(UnitType type, HexCell from, HexCell to, TacticalTerrain terrain, MarchWeather weather) =>
        Classify(type, from, to, terrain, weather).AppliedCost;

    /// <summary>Gives the points of a step that a line has authorized.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>landTransportStepMovementPointsAfterAuthorization</c>: one over the line multiplier when the destination is on a line, else the blocking price or the raw price.</para>
    /// <para>When to use: By <see cref="Classify"/> only.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type that moves.</param>
    /// <param name="to">The cell the step enters.</param>
    /// <param name="blocking">Whether the ground blocks the unit without a line.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="destination">The destination's category and whether it is urban.</param>
    private static double LineStepPoints(UnitType type, HexCell to, bool blocking, TacticalTerrain terrain, (TacticalMovementCategory Category, bool Urban) destination)
    {
        if (terrain.HasLines)
        {
            double multiplier = LineMultiplier(to, terrain);
            if (multiplier > 1)
            {
                return 1 / multiplier;
            }
        }

        if (blocking)
        {
            return type == UnitType.Armor ? 2 : 1;
        }

        return destination.Urban ? EnterCosts.Of(type, TacticalMovementCategory.Plains) : EnterCosts.Of(type, destination.Category);
    }
}

/// <summary>The first and last cell of a march.</summary>
/// <remarks>
/// <para>Purpose: Holds the reference's <c>marchStartH3</c> and <c>marchGoalH3</c>, which exempt a cell from the blocked-cell rule. A search that has no goal passes null, as the reference passes an empty text.</para>
/// <para>When to use: With the land march rules.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Start">The cell the march starts in.</param>
/// <param name="Goal">The goal, or null for a search of every reachable cell.</param>
public readonly record struct MarchEnds(HexCell Start, HexCell? Goal);
