using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Battles;

/// <summary>The playable cells of one battle, with the code of each cell.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/tacticalBattleFootprint.ts</c>. A battle is fought on the tactical children of one strategic hex (the core) and the tactical cells within three rings of them (the margin). Placement and destruction stay on the core, while movement, drawing and the two-character codes of a briefing use every cell.</para>
/// <para>When to use: Through <see cref="For"/>, whenever a battle, a briefing or a tooltip needs the cells of the hex that a battle is fought on.</para>
/// <para>Expected outcome: A normal hexagon has 343 core cells and 607 cells when all six neighboring strategic hexes are on the map. On a regional map's edge, margin cells whose strategic hex is not on the map are left out, and the codes stay contiguous.</para>
/// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> from <see cref="For"/> when the hex is not a strategic cell of the map's resolutions.</para>
/// </remarks>
public sealed class BattleArea
{
    /// <summary>The number of tactical rings that the margin adds around the core.</summary>
    /// <remarks>
    /// <para>Purpose: One battle size for every map. The count is in tactical steps, so every resolution gives the same shape.</para>
    /// <para>When to use: When building the area. Placement does not use it.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MarginRings = 3;

    /// <summary>The areas that have been built, for each map.</summary>
    /// <remarks>
    /// <para>Purpose: Builds each area once and lets the areas go with their map, so that no match's data outlives it and a map that is changed by a copy never shares a cache.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: One table for each map that was asked for and still lives, with one area for each hex that was asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ConditionalWeakTable<GameMap, ConcurrentDictionary<HexCell, BattleArea>> Built = [];

    /// <summary>The code of each cell.</summary>
    /// <remarks>
    /// <para>Purpose: The outward direction.</para>
    /// <para>When to use: By <see cref="TryCode"/>.</para>
    /// <para>Expected outcome: Every cell of the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<HexCell, string> _codes;

    /// <summary>The cell of each code.</summary>
    /// <remarks>
    /// <para>Purpose: The inward direction.</para>
    /// <para>When to use: By <see cref="TryCell"/>.</para>
    /// <para>Expected outcome: Every code that <see cref="_codes"/> holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<string, HexCell> _cells;

    /// <summary>The core cells, for a fast test.</summary>
    /// <remarks>
    /// <para>Purpose: Placement, airport, seaport and rubble rules ask whether a cell is in the core.</para>
    /// <para>When to use: By <see cref="IsCore"/>.</para>
    /// <para>Expected outcome: The same cells as <see cref="Core"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenSet<HexCell> _coreSet;

    private readonly FrozenSet<HexCell> _cellSet;

    /// <summary>Makes the area from its cells.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the lookups in step with the lists.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: An area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex that the battle is fought on.</param>
    /// <param name="core">The tactical children of the hex.</param>
    /// <param name="cells">The playable cells in code order.</param>
    private BattleArea(HexCell hex, ImmutableArray<HexCell> core, ImmutableArray<HexCell> cells)
    {
        Hex = hex;
        Core = core;
        Cells = cells;
        _coreSet = core.ToFrozenSet();
        _cellSet = cells.ToFrozenSet();
        _codes = cells.Select((cell, index) => KeyValuePair.Create(cell, HexCodes.IndexToCode(index))).ToFrozenDictionary();
        _cells = _codes.ToFrozenDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);
    }

    /// <summary>The strategic hex that the battle is fought on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's enclosing strategic hex.</para>
    /// <para>When to use: When a note or a view names the battle's place.</para>
    /// <para>Expected outcome: The hex given to <see cref="For"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Hex { get; }

    /// <summary>The tactical children of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Deployment and the writes to airports, seaports and rubble stay on the hex that opened the battle.</para>
    /// <para>When to use: Placement and the facility rules.</para>
    /// <para>Expected outcome: Every child once, in the order the grid library gives them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Core { get; }

    /// <summary>The core cells and every margin cell on the map, in code order.</summary>
    /// <remarks>
    /// <para>Purpose: Briefing codes, march planning and the map share one sequence.</para>
    /// <para>When to use: Wherever the playable list is needed.</para>
    /// <para>Expected outcome: North to south, then west to east.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Cells { get; }

    /// <summary>Gives the area of a battle on one hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalBattleFootprint</c>. Every core cell is kept. A margin cell is kept only when its strategic parent is on the map. Codes are given after that filter.</para>
    /// <para>When to use: When a battle starts, and when a briefing, tooltip or view needs the battle's cells.</para>
    /// <para>Expected outcome: The same instance on the next call for the same map and hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, and <see cref="ArgumentOutOfRangeException"/> when the hex is not at the map's strategic resolution.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="hex">The strategic hex.</param>
    public static BattleArea For(GameMap map, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Trace("Reading the battle area of {0} on {1}", hex, map.Profile.Id);
        ConcurrentDictionary<HexCell, BattleArea> areas = Built.GetOrCreateValue(map);
        return areas.GetOrAdd(hex, key => Build(map, key));
    }

    /// <summary>Gives the code of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalBattleHexCode</c>.</para>
    /// <para>When to use: When a prompt, a tool answer or a tooltip names a cell of the battle.</para>
    /// <para>Expected outcome: Two characters, or null for a cell that is not in the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The tactical cell.</param>
    public string? TryCode(HexCell cell) => _codes.GetValueOrDefault(cell);

    /// <summary>Finds the cell of a code.</summary>
    /// <remarks>
    /// <para>Purpose: The inward direction, for a model's reply and a tool's argument.</para>
    /// <para>When to use: When text may hold a wrong code.</para>
    /// <para>Expected outcome: The cell, or null for text that is not an assigned code, lower case included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The text.</param>
    public HexCell? TryCell(string? code) => code is not null && MapCodes.HasCodeShape(code) && _cells.TryGetValue(code, out HexCell cell) ? cell : null;

    /// <summary>Every cell of the area, for fast membership tests.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a rule that tests many cells against the footprint avoid a scan of the ordered array.</para>
    /// <para>When to use: In range and target checks of ranged fire.</para>
    /// <para>Expected outcome: The same cells as <see cref="Cells"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> CellSet => _cellSet;

    /// <summary>Tells whether a cell is in the area.</summary>
    /// <remarks>
    /// <para>Purpose: Gates every move and target.</para>
    /// <para>When to use: Before a cell from an order is used.</para>
    /// <para>Expected outcome: True for a core cell and for a margin cell on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The tactical cell.</param>
    public bool Contains(HexCell cell) => _codes.ContainsKey(cell);

    /// <summary>Tells whether a cell is one of the hex's own children.</summary>
    /// <remarks>
    /// <para>Purpose: Placement and facility rules apply to the core only.</para>
    /// <para>When to use: By placement and by the airport, seaport and rubble rules.</para>
    /// <para>Expected outcome: True for a core cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The tactical cell.</param>
    public bool IsCore(HexCell cell) => _coreSet.Contains(cell);

    /// <summary>Builds the area of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildTacticalBattleFootprint</c>.</para>
    /// <para>When to use: By <see cref="For"/> on the first call for a hex.</para>
    /// <para>Expected outcome: An area.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when the hex is not a strategic cell.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="hex">The strategic hex.</param>
    private static BattleArea Build(GameMap map, HexCell hex)
    {
        GameLog.Debug("Building the battle area of {0} on {1}", hex, map.Profile.Id);
        MapResolutions resolutions = map.Profile.Resolutions;
        ImmutableArray<HexCell> core = resolutions.TacticalChildrenOf(hex);
        HashSet<HexCell> coreSet = [.. core];
        HashSet<HexCell> cells = [.. core];
        foreach (HexCell cell in core)
        {
            foreach (HexCell near in HexGrid.DiskCells(cell, MarginRings))
            {
                if (coreSet.Contains(near) || map.Hexes.ContainsKey(resolutions.StrategicParentCell(near)))
                {
                    cells.Add(near);
                }
            }
        }

        return new BattleArea(hex, core, HexCodes.StableOrder(cells));
    }
}
