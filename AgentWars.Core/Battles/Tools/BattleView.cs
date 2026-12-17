using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Tools;

/// <summary>A sub-unit as a commander's tools see it, with the cell it is measured from.</summary>
/// <remarks>
/// <para>Purpose: Cargo shares its carrier's cell, so a tool measures a land sub-unit aboard a ship from the ship's cell.</para>
/// <para>When to use: Read from <see cref="BattleView.Units"/>.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The sub-unit</param>
/// <param name="Cell">The cell the sub-unit fights and is measured from</param>
public sealed record BattleViewUnit(SubUnit Unit, HexCell Cell);

/// <summary>What the commander of one party is shown of a battle.</summary>
/// <remarks>
/// <para>Purpose: The battle form of the commander's view, ported from <c>buildTacticalAiPlanState</c>: the cells are the battle's footprint, the units are its sub-units with cargo placed on its carrier, and fog is off. A party sees the whole battle, so nothing is hidden.</para>
/// <para>When to use: Once for each battle consultation, from the state as it stood when the consultation began.</para>
/// <para>Expected outcome: A value whose members read the battle and never change it. The march plan memory is the one thing it keeps.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> from <see cref="For"/> when the state holds no battle.</para>
/// </remarks>
/// <param name="Context">The battle with its match, area and terrain</param>
/// <param name="Seat">The party that is consulted</param>
public sealed record BattleView(BattleContext Context, SeatId Seat)
{
    /// <summary>The memory of march plans that the tools of one consultation share.</summary>
    /// <remarks>
    /// <para>Purpose: A route, a distance and an assessment ask the planner the same questions, and the reference answers them from one memory.</para>
    /// <para>When to use: Passed to the planner by every tool that marches.</para>
    /// <para>Expected outcome: A cache that starts over when the battle's beat or terrain changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MarchPlanCache Cache { get; } = new();

    /// <summary>The battle.</summary>
    /// <remarks>
    /// <para>Purpose: Short for the context's battle.</para>
    /// <para>When to use: Wherever the battle is read.</para>
    /// <para>Expected outcome: The battle the view was made for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Battle Battle => Context.Battle;

    /// <summary>The cells of the battle and their codes.</summary>
    /// <remarks>
    /// <para>Purpose: Short for the context's area.</para>
    /// <para>When to use: For every code and every cell test.</para>
    /// <para>Expected outcome: The area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleArea Area => Context.Area;

    /// <summary>The owner of the consulted party.</summary>
    /// <remarks>
    /// <para>Purpose: Sub-units are compared with it to tell friend from enemy.</para>
    /// <para>When to use: For every own-or-enemy split.</para>
    /// <para>Expected outcome: The owner of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Owner Own => Owner.Of(Seat);

    /// <summary>The sub-units with the cells they are measured from.</summary>
    /// <remarks>
    /// <para>Purpose: The units of the reference's plan state: cargo of a ship is at the ship's cell.</para>
    /// <para>When to use: For every list of units in a tool answer.</para>
    /// <para>Expected outcome: In the order of the battle's sub-units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleViewUnit> Units => [.. Battle.SubUnits.Select(unit => new BattleViewUnit(unit, Anchor(unit)))];

    /// <summary>Makes the view of a party.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the battle of the state once, in one place.</para>
    /// <para>When to use: When a battle consultation begins.</para>
    /// <para>Expected outcome: The party's view.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the state holds no battle.</para>
    /// </remarks>
    /// <param name="map">The loaded map</param>
    /// <param name="state">The match state</param>
    /// <param name="seat">The party that is consulted</param>
    public static BattleView For(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Making the battle view of {0}", seat);
        Battle battle = state.Battle ?? throw new InvalidOperationException("The match holds no battle.");
        return new BattleView(BattleContext.Of(map, state, battle), seat);
    }

    /// <summary>Gives the cell a sub-unit is measured from.</summary>
    /// <remarks>
    /// <para>Purpose: Cargo shares its carrier's cell.</para>
    /// <para>When to use: For every distance, range and march check.</para>
    /// <para>Expected outcome: The carrier's cell for land cargo aboard a ship, otherwise the sub-unit's own cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit</param>
    public HexCell Anchor(SubUnit unit) => MarchBudgets.Anchor(unit, Battle.SubUnits);

    /// <summary>Tells whether a cell counts as water on the battle's map.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalBriefingLandWater</c>: the cell's own kind decides, and coastal and wetland cells are land.</para>
    /// <para>When to use: For the land or water glyph of a cell.</para>
    /// <para>Expected outcome: True for water cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell</param>
    public bool IsWater(HexCell cell) => Context.Terrain.KindAt(cell) == TerrainKind.Water || Context.Terrain.CategoryAt(cell) == TacticalMovementCategory.Water;

    /// <summary>Finds a sub-unit by its text.</summary>
    /// <remarks>
    /// <para>Purpose: Tool arguments name sub-units by their ids.</para>
    /// <para>When to use: For every <c>unitId</c> argument.</para>
    /// <para>Expected outcome: The sub-unit, or null for an id that the battle does not hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sub-unit's id as text</param>
    public SubUnit? Find(string text) => Battle.SubUnits.FirstOrDefault(unit => string.Equals(unit.Id.ToString(), text, StringComparison.Ordinal));
}
