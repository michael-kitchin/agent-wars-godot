using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Map;

/// <summary>Chooses which hexes of the map the briefing draws, and draws them.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>strategicMapWindow.ts</c>. The map is cropped around the seat's units, the enemies it sees, its cities and the listed targets.</para>
/// <para>When to use: By the operational map section and the <c>get_map</c> tool.</para>
/// <para>Expected outcome: The reference's window, patches, drawing and Shown line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicMapWindow
{
    /// <summary>The radius, in steps, drawn around each unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>STRATEGIC_MAP_WINDOW_RADIUS</c>, which is also the default radius of <c>get_map</c>.</para>
    /// <para>When to use: By <see cref="Select"/> and the map tool.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Radius = 2;

    /// <summary>Selects the hexes of the window.</summary>
    /// <remarks>
    /// <para>Purpose: Takes a disk around each own unit and each visible enemy, and then adds the cities and targets that are on the map.</para>
    /// <para>When to use: Once for each briefing.</para>
    /// <para>Expected outcome: The selected hexes in discovery order, or every map hex when there is nothing to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapCells">Every hex of the map.</param>
    /// <param name="seeds">The hexes of own units and visible enemies.</param>
    /// <param name="extras">The hexes of controlled cities and of targets.</param>
    public static ImmutableArray<HexCell> Select(IReadOnlyList<HexCell> mapCells, IEnumerable<HexCell> seeds, IEnumerable<HexCell> extras)
    {
        ArgumentNullException.ThrowIfNull(mapCells);
        ArgumentNullException.ThrowIfNull(seeds);
        ArgumentNullException.ThrowIfNull(extras);
        GameLog.Debug("Selecting the hexes of the map window");
        HashSet<HexCell> map = [.. mapCells];
        HashSet<HexCell> seen = [];
        List<HexCell> selected = [];
        foreach (HexCell seed in seeds)
        {
            foreach (HexCell cell in HexGrid.Disk(seed, Radius))
            {
                if (map.Contains(cell) && seen.Add(cell))
                {
                    selected.Add(cell);
                }
            }
        }

        foreach (HexCell cell in extras)
        {
            if (map.Contains(cell) && seen.Add(cell))
            {
                selected.Add(cell);
            }
        }

        return selected.Count == 0 ? [.. mapCells] : [.. selected];
    }

    /// <summary>Groups hexes into patches of adjacent hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>groupConnectedMapPatches</c>. Each patch is drawn as its own grid.</para>
    /// <para>When to use: After the window is selected.</para>
    /// <para>Expected outcome: Patches that are each sorted, ordered by their first hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes of the window.</param>
    public static ImmutableArray<ImmutableArray<HexCell>> Patches(IReadOnlyCollection<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        GameLog.Trace("Grouping {0} hexes into patches", cells.Count);
        HashSet<HexCell> remaining = [.. cells];
        List<ImmutableArray<HexCell>> patches = [];
        foreach (HexCell start in cells.Order())
        {
            if (!remaining.Remove(start))
            {
                continue;
            }

            List<HexCell> patch = [];
            Queue<HexCell> queue = new([start]);
            while (queue.Count > 0)
            {
                HexCell cell = queue.Dequeue();
                patch.Add(cell);
                foreach (HexCell neighbor in HexGrid.Disk(cell, 1))
                {
                    if (remaining.Remove(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            patches.Add([.. patch.Order()]);
        }

        return [.. patches.OrderBy(patch => patch[0])];
    }

    /// <summary>Lists the hexes of other units the seat may see.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>visibleEnemyH3ForStrategicMap</c>. Under fog a unit counts only on a hex the seat has seen or explored.</para>
    /// <para>When to use: To seed the window.</para>
    /// <para>Expected outcome: The hexes in unit order, with repeats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    public static IEnumerable<HexCell> VisibleEnemyCells(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Trace("Listing the hexes of visible enemies");
        bool fog = view.State.Settings.FogOfWar;
        return view.Units.Where(unit => unit.Owner.Seat != view.Seat && (!fog || MapHexStates.IsDiscovered(view, unit.Cell))).Select(unit => unit.Cell);
    }

    /// <summary>Lists the hexes the seat controls that hold a city, airport or seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>controlledCityH3ForStrategicMap</c>.</para>
    /// <para>When to use: To add to the window.</para>
    /// <para>Expected outcome: The hexes in map order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    public static IEnumerable<HexCell> ControlledCityCells(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Trace("Listing the hexes of controlled cities");
        return view.Map.Hexes.Keys.Where(cell =>
            view.KnownController(cell) == Owner.Of(view.Seat)
            && view.KnownInfrastructure(cell) is { } infrastructure
            && (infrastructure.UrbanCells > 0 || infrastructure.Airports > 0 || infrastructure.Seaports > 0));
    }

    /// <summary>Draws the patches of a set of hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>renderStrategicWindowPatchesMarkdown</c>. One fenced block for each patch, and a line that names the features a unit marker covers.</para>
    /// <para>When to use: By the section and the tool.</para>
    /// <para>Expected outcome: The fenced blocks joined by a blank line, and the displaced features line, which is empty when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="cells">The hexes to draw.</param>
    public static (string Blocks, string DisplacedLine) Render(CommanderView view, IReadOnlyCollection<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(cells);
        GameLog.Debug("Drawing the patches of {0} hexes", cells.Count);
        Dictionary<HexCell, MapCellState> states = MapHexStates.Build(view, cells);
        List<string> blocks = [];
        List<(string Code, string Feature)> displaced = [];
        foreach (ImmutableArray<HexCell> patch in Patches(cells))
        {
            RenderedMap rendered = MapRenderer.Render(MapProjection.Project(patch, view.Codes), states);
            blocks.Add($"```\n{rendered.Text}\n```");
            displaced.AddRange(rendered.Displaced);
        }

        string line = displaced.Count == 0 ? string.Empty : $"Units at featured hexes: {string.Join(", ", displaced.Select(item => $"{item.Code}({item.Feature})"))}";
        return (string.Join("\n\n", blocks), line);
    }

    /// <summary>Writes the Shown line of a cropped map.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>strategicWindowShownLine</c>. The model needs the count and, when the tool is on, the way to ask for the rest.</para>
    /// <para>When to use: When the window is smaller than the map.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowCount">The number of hexes in the window.</param>
    /// <param name="mapCount">The number of hexes on the map.</param>
    /// <param name="patchCount">The number of patches.</param>
    /// <param name="mentionGetMap">True when the get_map tool is offered.</param>
    public static string ShownLine(int windowCount, int mapCount, int patchCount, bool mentionGetMap)
    {
        GameLog.Trace("Writing the shown line");
        string areas = Counted.Word(patchCount, "area", "areas");
        string call = mentionGetMap ? " Call get_map(center, radius) for cells outside this window." : string.Empty;
        return $"Shown: {windowCount} of {mapCount} cells in {patchCount} {areas} around your units, visible enemies, your cities, and the listed targets.{call}";
    }
}
