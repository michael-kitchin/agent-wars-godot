using System.Collections.Immutable;
using AgentWars.Core.Briefings.Map;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Tools;

/// <summary>The ASCII map of a battle, whole or in a window.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical half of <c>briefingMapSection.ts</c> and <c>tacticalAsciiGridProjection.ts</c>: which cells the briefing shows, the state of each cell, and the fenced grid.</para>
/// <para>When to use: By the battle briefing and by get_map in a battle.</para>
/// <para>Expected outcome: The same glyphs as the strategic map, with the battle's own codes, and fortified cells drawn F or f.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleMapWindow
{
    /// <summary>The radius of the window around each sub-unit, and the default of get_map.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the briefing map small.</para>
    /// <para>When to use: When selecting the window and when get_map has no radius.</para>
    /// <para>Expected outcome: Two cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Radius = 2;

    /// <summary>Selects the cells the briefing map shows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>selectTacticalMapWindowCells</c>: every footprint cell within two of an occupied cell, plus the listed targets.</para>
    /// <para>When to use: Before drawing the briefing map.</para>
    /// <para>Expected outcome: The cells in the order the reference builds them, or the whole footprint when none were chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="area">The battle's cells</param>
    /// <param name="occupied">The cells that hold sub-units</param>
    /// <param name="targets">The target cells of the options table</param>
    public static ImmutableArray<HexCell> Select(BattleArea area, IEnumerable<HexCell> occupied, IEnumerable<HexCell> targets)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(occupied);
        ArgumentNullException.ThrowIfNull(targets);
        GameLog.Trace("Selecting the window of battle map {0}", area.Cells.Length);
        List<HexCell> selected = [];
        HashSet<HexCell> seen = [];
        foreach (HexCell cell in occupied.Where(area.Contains))
        {
            foreach (HexCell near in HexGrid.Disk(cell, Radius).Where(area.Contains).Where(seen.Add))
            {
                selected.Add(near);
            }
        }

        foreach (HexCell target in targets.Where(area.Contains).Where(seen.Add))
        {
            selected.Add(target);
        }

        return selected.Count == 0 ? area.Cells : [.. selected];
    }

    /// <summary>Draws cells of the battle as a fenced grid.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>renderTacticalWindowGridMarkdown</c>: no legend, no Shown line and no options table.</para>
    /// <para>When to use: By get_map in a battle.</para>
    /// <para>Expected outcome: The grid between two fences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view of the asking seat</param>
    /// <param name="window">The cells to draw</param>
    public static string Fenced(BattleView view, IReadOnlyList<HexCell> window)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(window);
        GameLog.Debug("Drawing {0} cells of battle {1}", window.Count, view.Battle.Id);
        return $"```\n{Draw(view, window).Text}\n```";
    }

    /// <summary>Draws cells of the battle and lists the glyphs that units hid.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing needs the displaced features for its footnote, and get_map only the text.</para>
    /// <para>When to use: By the briefing and by <see cref="Fenced"/>.</para>
    /// <para>Expected outcome: The rendered grid. A window that holds every cell of the footprint is drawn from the footprint's own projection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view of the asking seat</param>
    /// <param name="window">The cells to draw</param>
    public static RenderedMap Draw(BattleView view, IReadOnlyList<HexCell> window)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(window);
        GameLog.Debug("Rendering {0} cells of battle {1}", window.Count, view.Battle.Id);
        Func<HexCell, string> code = cell => view.Area.TryCode(cell) ?? throw new InvalidOperationException($"The battle map has no code for {cell}.");
        MapGrid grid = window.Count < view.Area.Cells.Length
            ? MapProjection.Window(view.Area.Cells, window, code)
            : MapProjection.Footprint(view.Area.Cells, code);
        return MapRenderer.Render(grid, States(view, window.Count < view.Area.Cells.Length ? window : view.Area.Cells));
    }

    /// <summary>Reads the state of each cell to draw.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalHexGameStateMap</c>. Each cell paints its own terrain, its urban, seaport and airport letters unless it is rubble, its fortification, and who stands on it. Fog is off in a battle, so every cell is seen. The letters are upper case when the asking seat controls the enclosing hex.</para>
    /// <para>When to use: By <see cref="Draw"/>.</para>
    /// <para>Expected outcome: One state for each cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view of the asking seat</param>
    /// <param name="cells">The cells to read</param>
    private static Dictionary<HexCell, MapCellState> States(BattleView view, IEnumerable<HexCell> cells)
    {
        Battle battle = view.Battle;
        Dictionary<HexCell, int> own = [];
        Dictionary<HexCell, int> other = [];
        foreach (BattleViewUnit unit in view.Units)
        {
            Dictionary<HexCell, int> counts = unit.Unit.Owner.Seat == view.Seat ? own : other;
            counts[unit.Cell] = counts.GetValueOrDefault(unit.Cell) + 1;
        }

        bool controlled = view.Context.State.Control.TryGetValue(battle.Hex, out Owner controller) && controller.Seat == view.Seat;
        Dictionary<HexCell, MapCellState> states = [];
        foreach (HexCell cell in cells)
        {
            bool rubble = battle.Rubble.Contains(cell);
            bool? fortified = battle.FortificationOwners.TryGetValue(cell, out Owner owner) ? owner.Seat == view.Seat : null;
            states[cell] = new MapCellState
            {
                IsWater = view.Context.Terrain.KindAt(cell) == TerrainKind.Water,
                IsDiscovered = true,
                HasAirport = !rubble && battle.Airports.Contains(cell),
                HasSeaport = !rubble && battle.Seaports.Contains(cell),
                UrbanCount = !rubble && battle.Urban.Contains(cell) ? 1 : 0,
                ControlledByOwn = controlled,
                OwnUnits = own.GetValueOrDefault(cell),
                EnemyUnits = other.GetValueOrDefault(cell),
                FortifiedByOwn = fortified,
            };
        }

        return states;
    }
}
