using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>What the march rules need to know about the unit that moves, beyond its cell and type.</summary>
/// <remarks>
/// <para>Purpose: The reference reads the weather tags and the birth terrain from the sub-unit snapshot. The port's sub-unit has neither, so the caller reads them from the parent unit's origin.</para>
/// <para>When to use: Pass one to the legal destinations and the order checks.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Tags">The weather the unit is used to.</param>
/// <param name="Birth">The kind of ground the unit was born on, or null.</param>
public sealed record MoverFacts(ImmutableArray<WeatherState> Tags, TerrainKind? Birth);

/// <summary>The cells a sub-unit may move to in one beat.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>collectTacticalLegalMoveDestinationHexes</c>: a land unit's cells by the land search and a ship's by the simple search, in the reference's order.</para>
/// <para>When to use: By the human's move targets and the tools that list where a unit may go.</para>
/// <para>Expected outcome: Distinct cells, empty for air, missiles, embarked units, a unit outside the footprint or a budget under 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LegalDestinations
{
    /// <summary>Lists the cells a sub-unit can reach this beat.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the march set, the adjacency of the whole footprint and the weather and terrain bonus of the mover, then runs the search for its type.</para>
    /// <para>When to use: When a human or a tool needs the legal destinations.</para>
    /// <para>Expected outcome: The cells in the search's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="footprint">The cells of the battle area, in order.</param>
    /// <param name="mover">The sub-unit.</param>
    /// <param name="facts">The mover's weather tags and birth ground.</param>
    public static List<HexCell> For(Battle battle, TacticalTerrain terrain, ImmutableArray<HexCell> footprint, SubUnit mover, MoverFacts facts)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(mover);
        ArgumentNullException.ThrowIfNull(facts);
        GameLog.Trace("Listing the legal destinations of {0}", mover.Id);
        if (mover.Type is UnitType.Air or UnitType.Missile || mover.EmbarkedOn is not null)
        {
            return [];
        }

        int budget = MarchBudgets.Effective(battle, terrain, mover, battle.SubUnits, mover.Type, facts.Tags);
        if (budget < 1 || !footprint.Contains(mover.Cell))
        {
            return [];
        }

        MarchStepContext context = ContextFor(battle, terrain, footprint, mover, facts);
        return EnterCosts.IsLand(mover.Type) ? LandReach.Within(context, budget) : MarchPlanner.SimpleReach(context, budget);
    }

    /// <summary>Builds the march context of a sub-unit for its own type.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the march set of the mover's side, the footprint's adjacency, the weather and the terrain bonus category.</para>
    /// <para>When to use: By <see cref="For"/> and by the tests that compare with the planner.</para>
    /// <para>Expected outcome: A context whose start is the mover's cell and which has no goal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="footprint">The cells of the battle area, in order.</param>
    /// <param name="mover">The sub-unit.</param>
    /// <param name="facts">The mover's weather tags and birth ground.</param>
    public static MarchStepContext ContextFor(Battle battle, TacticalTerrain terrain, ImmutableArray<HexCell> footprint, SubUnit mover, MoverFacts facts)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(mover);
        ArgumentNullException.ThrowIfNull(facts);
        MarchSet set = MarchSet.ForMover(battle, footprint, mover.Owner, mover.Cell);
        return new MarchStepContext(terrain, mover.Type, set, new MarchEnds(mover.Cell, null), MarchWeather.Of(battle, facts.Tags), MarchBudgets.TerrainBonusCategory(battle, mover, mover.Type, facts.Birth))
        {
            Adjacency = RoadRailLinks.Adjacency(footprint),
        };
    }
}
