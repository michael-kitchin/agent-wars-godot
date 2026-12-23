using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Briefings.Map;

/// <summary>Reads what the map shows about each hex from a commander's view.</summary>
/// <remarks>
/// <para>Purpose: Ported from <c>buildStrategicHexGameStateMap</c> and its helpers. Fog and the question mark stay the same whether the hex is drawn in the briefing window or in a <c>get_map</c> disk.</para>
/// <para>When to use: After the hexes to draw are known.</para>
/// <para>Expected outcome: One state for each requested hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapHexStates
{
    /// <summary>Builds the state of each hex to draw.</summary>
    /// <remarks>
    /// <para>Purpose: Enemy counts are zero on an undiscovered hex when fog is on.</para>
    /// <para>When to use: Before rendering.</para>
    /// <para>Expected outcome: A dictionary with one entry for each hex of <paramref name="cells"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="cells">The hexes that will be drawn.</param>
    public static Dictionary<HexCell, MapCellState> Build(CommanderView view, IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(cells);
        GameLog.Debug("Reading the state of the hexes to draw");
        bool fog = view.State.Settings.FogOfWar;
        Dictionary<HexCell, int> own = [];
        Dictionary<HexCell, int> other = [];
        foreach (MatchUnit unit in view.Units)
        {
            Dictionary<HexCell, int> counts = unit.Owner.Seat == view.Seat ? own : other;
            counts[unit.Cell] = counts.GetValueOrDefault(unit.Cell) + 1;
        }

        Dictionary<HexCell, MapCellState> states = [];
        foreach (HexCell cell in cells)
        {
            bool discovered = !fog || IsDiscovered(view, cell);
            HexInfrastructure infrastructure = view.KnownInfrastructure(cell);
            states[cell] = new MapCellState
            {
                IsWater = view.Map.Hexes[cell].Terrain == TerrainKind.Water,
                IsDiscovered = discovered,
                HasAirport = infrastructure.Airports > 0,
                HasSeaport = infrastructure.Seaports > 0,
                UrbanCount = infrastructure.UrbanCells,
                ControlledByOwn = view.KnownController(cell) == Owner.Of(view.Seat),
                OwnUnits = own.GetValueOrDefault(cell),
                EnemyUnits = discovered ? other.GetValueOrDefault(cell) : 0,
            };
        }

        return states;
    }

    /// <summary>Tells whether the seat sees or has explored a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>discovered</c> set is the visible hexes and the explored ones.</para>
    /// <para>When to use: By <see cref="Build"/> and the window selection under fog.</para>
    /// <para>Expected outcome: True when the hex is in either set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="cell">The hex.</param>
    public static bool IsDiscovered(CommanderView view, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Perspective.Visible.Contains(cell) || view.Perspective.Explored.Contains(cell);
    }
}
