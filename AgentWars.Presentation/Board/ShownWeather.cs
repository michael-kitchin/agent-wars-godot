using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Board;

/// <summary>Says which weather the map shows on a hex.</summary>
/// <remarks>
/// <para>Purpose: One rule for the weather icon, the battle header and the weather effects, so they can't disagree. The weather shows only while the match plays by the weather rule.</para>
/// <para>When to use: Whenever something drawn depends on a hex's weather.</para>
/// <para>Expected outcome: The weather that the rules use, or mild when the rule is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ShownWeather
{
    /// <summary>Gives a strategic hex's weather in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The one copy of the rule.</para>
    /// <para>When to use: By the methods below and by the hex icons, which read a match state.</para>
    /// <para>Expected outcome: Mild when the weather bonus is off or the cell has no record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="bonuses">The match's bonuses.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="cell">The hex.</param>
    public static WeatherState At(GameMap map, MatchBonuses bonuses, int turn, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(bonuses);
        return bonuses.Weather == BonusLevel.Off ? WeatherState.Mild : WeatherRules.StateAt(map, cell, turn, bonuses.StartMonth);
    }

    /// <summary>Gives the weather that the effects show on a hex of the world map.</summary>
    /// <remarks>
    /// <para>Purpose: The effects show on every hex, explored or not, whatever the minimap's Weather tab says.</para>
    /// <para>When to use: When a view reaches the map.</para>
    /// <para>Expected outcome: The hex's weather in the view's turn.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view on screen.</param>
    /// <param name="cell">The hex.</param>
    public static WeatherState ForHex(GameMap map, MatchView view, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(view);
        return At(map, view.Settings.Bonuses, view.TurnNumber, cell);
    }

    /// <summary>Gives the weather of each cell of a surface.</summary>
    /// <remarks>
    /// <para>Purpose: The effects are uploaded cell by cell.</para>
    /// <para>When to use: When a view reaches the map.</para>
    /// <para>Expected outcome: One state for each cell, in order. A cell that is not a strategic hex is mild.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view on screen.</param>
    /// <param name="cells">The surface's cells, in cell number order.</param>
    public static ImmutableArray<WeatherState> ForCells(GameMap map, MatchView view, ImmutableArray<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(map);
        return [.. cells.Select(cell => map.Hexes.ContainsKey(cell) ? ForHex(map, view, cell) : WeatherState.Mild)];
    }

    /// <summary>Gives the weather of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The engine fixes a battle's weather from the turn in which the battle starts, so the map and the header read that turn and not the newest world view's.</para>
    /// <para>When to use: For a battle's map and header.</para>
    /// <para>Expected outcome: The weather that the battle's rules use, or mild when the rule is off.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="world">A world view, which gives the match's settings.</param>
    /// <param name="battle">The battle.</param>
    public static WeatherState ForBattle(GameMap map, MatchView world, BattleView battle)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(battle);
        return At(map, world.Settings.Bonuses, battle.StrategicTurn, battle.Hex);
    }
}
