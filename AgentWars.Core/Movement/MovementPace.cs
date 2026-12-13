using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Movement;

/// <summary>Answers how many hexes a unit may move this turn, with the weather bonus applied.</summary>
/// <remarks>
/// <para>Purpose: The reference computes the range once from the weather at the unit's hex on the current turn, and every move check, destination list and route budget uses that number.</para>
/// <para>When to use: Make one for a match state, then ask it for each unit.</para>
/// <para>Expected outcome: The printed range, or 1 when the weather slows the unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map.</param>
/// <param name="Bonuses">The match's bonuses.</param>
/// <param name="Turn">The current turn number.</param>
public sealed record MovementPace(GameMap Map, MatchBonuses Bonuses, int Turn)
{
    /// <summary>Makes the pace of a match state.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the bonuses and the turn from the state.</para>
    /// <para>When to use: Once for each state that checks or plans moves.</para>
    /// <para>Expected outcome: A pace for that turn.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    public static MovementPace Of(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        return new MovementPace(map, state.Settings.Bonuses, state.TurnNumber);
    }

    /// <summary>Finds how many hexes a unit may move.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="WeatherRules.Slows"/> to the weather at the cell on this turn, with the tags of the birth hex.</para>
    /// <para>When to use: For a move check, a list of destinations or a route.</para>
    /// <para>Expected outcome: <see cref="OneTurnMoves.RangeOf"/>, or 1 when slowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">The hex where the unit stands.</param>
    /// <param name="birthCell">The unit's birth hex, or null.</param>
    public int RangeOf(UnitType type, HexCell cell, HexCell? birthCell)
    {
        int printed = OneTurnMoves.RangeOf(type);
        if (Bonuses.Weather == BonusLevel.Off || type is not (UnitType.Armor or UnitType.Naval))
        {
            return printed;
        }

        WeatherState weather = WeatherRules.StateAt(Map, cell, Turn, Bonuses.StartMonth);
        return WeatherRules.Slows(type, weather, WeatherRules.TagsFor(Map, birthCell), Bonuses.Weather) ? 1 : printed;
    }

    /// <summary>Finds how many hexes a unit of the match may move.</summary>
    /// <remarks>
    /// <para>Purpose: A shorter call for a unit that is in the match state.</para>
    /// <para>When to use: For a move check or a route of a unit.</para>
    /// <para>Expected outcome: The same as <see cref="RangeOf(UnitType, HexCell, HexCell?)"/> for the unit's hex and birth hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null unit.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public int RangeOf(MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return RangeOf(unit.Type, unit.Cell, unit.Origin.StrategicCell);
    }
}
