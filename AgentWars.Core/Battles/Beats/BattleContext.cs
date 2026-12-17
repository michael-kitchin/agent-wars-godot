using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Beats;

/// <summary>A battle with the map and the match it is part of, and the facts derived from them.</summary>
/// <remarks>
/// <para>Purpose: The reference's checks read a snapshot, a database and the units' rows. The port reads one value that holds the battle, its match, its map, its cells and its terrain.</para>
/// <para>When to use: When an order of a beat is checked or played.</para>
/// <para>Expected outcome: A value built once for a beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The loaded map.</param>
/// <param name="State">The match state, which holds the units, the seats and the infrastructure.</param>
/// <param name="Battle">The battle.</param>
/// <param name="Area">The battle area: its core and its cells in order.</param>
/// <param name="Terrain">The terrain of those cells.</param>
public sealed record BattleContext(GameMap Map, MatchState State, Battle Battle, BattleArea Area, TacticalTerrain Terrain)
{
    /// <summary>Gets the cells of the battle area, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the reads of the footprint.</para>
    /// <para>When to use: Wherever the cells of the battle are needed.</para>
    /// <para>Expected outcome: The area's cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Cells => Area.Cells;

    /// <summary>Builds the context of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Derives the cells and the terrain from the map.</para>
    /// <para>When to use: At the start of a beat.</para>
    /// <para>Expected outcome: A context whose area is the battle's.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the battle's hex is not on the map.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="battle">The battle.</param>
    public static BattleContext Of(GameMap map, MatchState state, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        return new BattleContext(map, state, battle, BattleArea.For(map, battle.Hex), TacticalTerrain.Of(map, battle));
    }

    /// <summary>Gets the weather and birth ground of a sub-unit, read from its parent unit.</summary>
    /// <remarks>
    /// <para>Purpose: The port's sub-unit holds neither, so the march rules read them from the unit's origin.</para>
    /// <para>When to use: Before a march plan or a budget.</para>
    /// <para>Expected outcome: The tags of the origin's strategic hex, and its birth kind. Empty tags when the parent is not in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    public MoverFacts FactsOf(SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return OriginOf(unit) is not { } origin ? new MoverFacts([], null) : new MoverFacts(WeatherRules.TagsFor(Map, origin.StrategicCell), origin.Terrain);
    }

    /// <summary>Gives the origin that a sub-unit's bonuses read.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads the origin stored in the sub-unit's snapshot, and the strategic row of its parent may be gone by then.</para>
    /// <para>When to use: For every origin, terrain, weather or tech bonus of a sub-unit.</para>
    /// <para>Expected outcome: The sub-unit's own origin, else its parent's, else null.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null sub-unit.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    public UnitOrigin? OriginOf(SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.Origin ?? State.Units.FirstOrDefault(candidate => candidate.Id == unit.Id.Parent)?.Origin;
    }

    /// <summary>Finds a sub-unit of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The order checks look a unit up by id.</para>
    /// <para>When to use: At the start of every check.</para>
    /// <para>Expected outcome: The sub-unit, or null when the battle has none with that id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The sub-unit's id.</param>
    public SubUnit? Find(SubUnitId id) => Battle.SubUnits.FirstOrDefault(unit => unit.Id == id);
}
