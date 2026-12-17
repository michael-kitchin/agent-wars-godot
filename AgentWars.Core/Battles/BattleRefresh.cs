using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>Reads the terrain and fortifications of a battle again from the match state.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>refreshTacticalBattleTerrainFromGameDb</c> and <c>withFortificationOwnersFromGameDb</c>. A battle holds a copy of its flags, and a strike, a shot or a soaked hit changes the rows that they came from.</para>
/// <para>When to use: After a phase that can rubble a cell, strip a fortification or destroy an airport.</para>
/// <para>Expected outcome: The battle with its urban, rubble, seaport, airport and fortification sets as the state has them now. Nothing else changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRefresh
{
    /// <summary>Reads the urban, rubble, seaport and airport sets again.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain half of the refresh.</para>
    /// <para>When to use: After a rubbling.</para>
    /// <para>Expected outcome: Seaports and airports of the core, and urban and rubble cells of the footprint.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="battle">The battle.</param>
    public static Battle Terrain(GameMap map, MatchState state, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Debug("Refreshing the terrain of battle {0}", battle.Id);
        BattleArea area = BattleArea.For(map, battle.Hex);
        TacticalFeatures[] features = [.. area.Core.Select(cell => CellFeatures.Now(map, state, cell))];
        return battle with
        {
            Seaports = [.. area.Core.Where((cell, index) => features[index].IsSeaport)],
            Airports = [.. area.Core.Where((cell, index) => features[index].IsAirport)],
            Urban = PlacementGround.UrbanOf(map, state, area.Cells),
            Rubble = PlacementGround.RubbleOf(state, area.Cells),
        };
    }

    /// <summary>Reads the owner of each fortified cell again.</summary>
    /// <remarks>
    /// <para>Purpose: The fortification half of the refresh.</para>
    /// <para>When to use: After a hit was soaked or a fortification was stripped.</para>
    /// <para>Expected outcome: One owner for each fortified cell of the footprint whose hex someone controls.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="battle">The battle.</param>
    public static Battle Fortifications(GameMap map, MatchState state, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        return battle with { FortificationOwners = FortificationPlacement.Owners(map, state, BattleArea.For(map, battle.Hex).Cells) };
    }
}
